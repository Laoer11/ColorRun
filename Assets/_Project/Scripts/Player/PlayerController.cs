using System.Collections;
using UnityEngine;

/// <summary>
/// 玩家控制器：+ ResetTo 由 GameManager 驱动重置 + OnFinished 事件 + 出生宽限
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("奔跑")]
    public float runSpeed = 8f;

    [Header("跳跃与重力")]
    public float jumpVelocity = 6.5f;
    public float gravity = 25f;
    public float holdGravity = 12f;
    public float maxHoldTime = 0.35f;

    [Header("着地检测")]
    public LayerMask groundMask;
    public float groundExtra = 0.15f;

    [Header("手感优化")]
    public float coyoteTime = 0.08f;
    public float jumpBufferTime = 0.1f;

    [Header("颜色系统")]
    public int startColorIndex = 0;
    public Material playerOrange;
    public Material playerMagenta;

    [Header("死亡与过关")]
    public float fallDeathY = -4f;
    public float finishZ = 30f;          // 每次 ResetTo 时由关卡配置覆盖
    public float spawnGrace = 2f;        // 出生宽限：首次落地后这段时间内不判颜色死亡

    public bool IsGrounded => isGrounded;
    public int ColorIndex { get; private set; }
    public bool IsDead => isDead;
    public bool IsFinished { get; private set; }

    public event System.Action OnJump;
    public event System.Action OnLand;
    public event System.Action<int> OnSwitchColor;
    public event System.Action OnReset;
    public event System.Action<float> OnFinished;   // 参数=本关用时（秒）
    public event System.Action<string> OnDeath;     // 参数=死因（供第6章 UI 使用）

    Rigidbody rb;
    CapsuleCollider col;
    Renderer rend;
    bool isGrounded;
    bool wasGrounded;
    bool isDead;
    bool holdingJump;
    float holdTimer;
    float coyoteTimer;
    float bufferTimer;
    float graceTimer;
    bool graceStarted;        // 宽限是否已开始（首次落地后才开始倒计时）
    float stuckTimer;         // 卡住计时器
    float lastGroundedZ;      // 上次着地时的 Z 坐标
    float groundSuppressTimer;  // 强制离地期：卡住后让重力接管，自然滑落坠亡
    float deadlockTimer;      // 死锁计时器（物理死角兑底）
    Vector3 lastFramePos;     // 上一物理帧位置（用于死锁检测）
    RaycastHit groundHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<CapsuleCollider>();
        rend = GetComponentInChildren<Renderer>();
        rb.useGravity = false;
        ColorIndex = startColorIndex;
        ApplyColor();
    }

    void Update()
    {
        // 宽限期倒计时：仅在首次落地后才开始（保证落地后有完整宽限时间）
        if (graceStarted) graceTimer -= Time.deltaTime;

        if (isDead || IsFinished) return;

        if (GameInput.SwitchColorDown) SwitchColor();

        if (GameInput.JumpDown) bufferTimer = jumpBufferTime;
        else bufferTimer -= Time.deltaTime;
    }

    void FixedUpdate()
    {
        if (isDead || IsFinished) return;

        GroundCheck();
        CheckDeathAndFinish();
        if (isDead) return;
        HandleJump();
        ApplyGravityAndMove();

        // 卡住检测：着地但 Z 坐标几乎不推进 → 被长条侧面挡住 → 强制坠落
        if (isGrounded)
        {
            if (Mathf.Abs(transform.position.z - lastGroundedZ) < 0.05f)
            {
                stuckTimer += Time.fixedDeltaTime;
                if (stuckTimer > 0.3f)
                {
                    stuckTimer = 0f;
                    groundSuppressTimer = 0.6f;   // 进入强制离地期
                    Debug.Log("[PlayerController] 卡在长条边缘，强制坠落");
                }
            }
            else
            {
                stuckTimer = 0f;
            }
            lastGroundedZ = transform.position.z;
        }
        else
        {
            stuckTimer = 0f;
        }

        if (isGrounded && !wasGrounded)
        {
            OnLand?.Invoke();
            // 首次落地：启动宽限倒计时
            if (!graceStarted) graceStarted = true;
        }
        wasGrounded = isGrounded;

        // 死锁兑底：无论着地/空中，0.5 秒内几乎无位移 = 物理死角卡死（如胶囊底卡在长条棱上），
        // 直接判坠落死亡。正常游戏角色永远在动（跑 Z+0.16/帧，下坠 Y 在变），不会误判
        if ((transform.position - lastFramePos).sqrMagnitude < 0.0004f)
        {
            deadlockTimer += Time.fixedDeltaTime;
            if (deadlockTimer > 0.5f)
            {
                Debug.Log("[PlayerController] 检测到物理死角卡死，兑底判死");
                Die("坠落");
                return;
            }
        }
        else deadlockTimer = 0f;
        lastFramePos = transform.position;
    }

    void GroundCheck()
    {
        // 强制离地期内不做着地检测（否则每帧被覆写回 true，重力永远无法生效）
        if (groundSuppressTimer > 0f)
        {
            groundSuppressTimer -= Time.fixedDeltaTime;
            isGrounded = false;
            return;
        }

        float rayLength = col.bounds.extents.y + groundExtra;
        // 用 SphereCast 替代单根射线：更贴合胶囊底面，挂在长条边缘时不会误判为着地
        float sphereR = col.radius * 0.6f;
        isGrounded = Physics.SphereCast(col.bounds.center, sphereR, Vector3.down,
                                         out groundHit, rayLength, groundMask);
        Debug.DrawRay(col.bounds.center, Vector3.down * rayLength,
                      isGrounded ? Color.green : Color.red);
    }

    void CheckDeathAndFinish()
    {
        if (transform.position.y < fallDeathY)
        {
            Die("坠落");
            return;
        }

        if (transform.position.z >= finishZ)
        {
            LevelClear();
            return;
        }

        // 颜色死亡：贴地期间持续比对（出生宽限期内豁免——第2关橙出生落品红条要快速按F）
        if (isGrounded && graceTimer <= 0f)
        {
            Strip strip = groundHit.transform.GetComponent<Strip>();
            if (strip != null && !strip.isFinish && strip.colorIndex != ColorIndex)
                Die("颜色不匹配");
        }
    }

    void SwitchColor()
    {
        ColorIndex = 1 - ColorIndex;
        ApplyColor();
        OnSwitchColor?.Invoke(ColorIndex);
    }

    void ApplyColor()
    {
        rend.material = ColorIndex == 0 ? playerOrange : playerMagenta;
    }

    void Die(string reason)
    {
        if (isDead) return;
        isDead = true;
        Debug.Log($"[玩家死亡] 原因：{reason}");
        OnDeath?.Invoke(reason);

        if (reason == "颜色不匹配")
        {
            rb.isKinematic = true;
            StartCoroutine(FlashWhite());
        }
        else
        {
            rb.useGravity = true;
        }
    }

    IEnumerator FlashWhite()
    {
        rend.material.color = Color.white;
        yield return new WaitForSeconds(0.15f);
        rend.material = ColorIndex == 0 ? playerOrange : playerMagenta;
    }

    void LevelClear()
    {
        IsFinished = true;
        rb.velocity = Vector3.zero;
        OnFinished?.Invoke(Time.time);
    }

    /// <summary>由 GameManager 调用：按关卡配置重置玩家</summary>
    public void ResetTo(Vector3 pos, int colorIndex, float newFinishZ)
    {
        isDead = false;
        IsFinished = false;
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.velocity = Vector3.zero;
        // 插值刚体传送必须直接写物理姿态：只写 transform.position 会被物理步用旧位置回写，
        // 真机低帧率下表现为“复活在虚空反复去世”
        rb.interpolation = RigidbodyInterpolation.None;
        rb.position = pos;
        rb.rotation = Quaternion.identity;
        transform.position = pos;
        transform.rotation = Quaternion.identity;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        finishZ = newFinishZ;
        ColorIndex = colorIndex;
        ApplyColor();
        wasGrounded = true;
        isGrounded = true;
        holdingJump = false;
        bufferTimer = 0f;
        coyoteTimer = 0f;
        stuckTimer = 0f;
        lastGroundedZ = pos.z;
        groundSuppressTimer = 0f;
        deadlockTimer = 0f;
        lastFramePos = pos;
        graceTimer = spawnGrace;
        graceStarted = false;   // 宽限从首次落地后才开始，而非传送时立即开始
        OnReset?.Invoke();
    }

    void HandleJump()
    {
        coyoteTimer = isGrounded ? coyoteTime : coyoteTimer - Time.fixedDeltaTime;

        if (bufferTimer > 0f && coyoteTimer > 0f)
        {
            bufferTimer = 0f;
            coyoteTimer = 0f;
            holdingJump = true;
            holdTimer = 0f;
            rb.velocity = new Vector3(0f, jumpVelocity, runSpeed);
            OnJump?.Invoke();
        }
    }

    void ApplyGravityAndMove()
    {
        float vy = rb.velocity.y;

        if (isGrounded && vy < 0f)
        {
            vy = 0f;
        }
        else if (!isGrounded)
        {
            bool useLowGravity = vy > 0f && holdingJump
                                 && GameInput.JumpHeld
                                 && holdTimer < maxHoldTime;
            if (useLowGravity) holdTimer += Time.fixedDeltaTime;
            else holdingJump = false;

            vy -= (useLowGravity ? holdGravity : gravity) * Time.fixedDeltaTime;
        }

        rb.velocity = new Vector3(0f, vy, runSpeed);
    }
}