using UnityEngine;

/// <summary>
/// 物理事件 → 动画触发器 的桥
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    PlayerController player;
    Animator anim;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        anim = GetComponent<Animator>();
    }

    void OnEnable()
    {
        player.OnJump += HandleJump;
        player.OnLand += HandleLand;
        player.OnSwitchColor += HandleSwitchColor;
        player.OnReset += HandleReset;
    }

    void OnDisable()
    {
        player.OnJump -= HandleJump;
        player.OnLand -= HandleLand;
        player.OnSwitchColor -= HandleSwitchColor;
        player.OnReset -= HandleReset;
    }

    void Update()
    {
        // 每帧同步着地状态给动画机（ChangeColor 出口分流用）
        anim.SetBool("IsGrounded", player.IsGrounded);
    }

    void HandleJump() => anim.SetTrigger("Jump");
    void HandleLand() => anim.SetTrigger("Land");
    void HandleSwitchColor(int newIndex) => anim.SetTrigger("SwitchColor");

    void HandleReset()
    {
        // 清空所有残留触发器（比如死亡瞬间没被消费的 Jump/Land）
        anim.ResetTrigger("Jump");
        anim.ResetTrigger("Land");
        anim.ResetTrigger("SwitchColor");
        // 不管当前卡在哪个状态，直接切回 Run
        anim.Play("Run");
    }
}