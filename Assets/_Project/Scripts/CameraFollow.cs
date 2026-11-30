using UnityEngine;

/// <summary>
/// 相机跟随：保持固定偏移平滑追随玩家，始终看向前方
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("目标")]
    public Transform target;

    [Header("构图")]
    public Vector3 offset = new Vector3(0f, 4.2f, -7.5f);       // 正后方机位；想要视频那种侧后方：X 改 2.5
    public Vector3 lookAhead = new Vector3(0f, 1.2f, 6f);       // 看向玩家前方这个点 → 跑道在画面中向前延伸

    [Header("平滑")]
    public float smooth = 10f;

    PlayerController playerCtrl;

    void Start()
    {
        if (target != null)
        {
            playerCtrl = target.GetComponent<PlayerController>();
            if (playerCtrl != null) playerCtrl.OnReset += Snap;
        }
    }

    void OnDestroy()
    {
        if (playerCtrl != null) playerCtrl.OnReset -= Snap;
    }

    /// <summary>玩家复活/换关时相机瞬移到位，不再从旧位置慢慢 lerp 回来</summary>
    public void Snap()
    {
        if (target == null) return;
        transform.position = target.position + offset;
        Vector3 lookPoint = target.position + lookAhead;
        transform.rotation = Quaternion.LookRotation(lookPoint - transform.position);
    }

    void LateUpdate()
    {
        if (target == null) return;

        // 目标位置 = 玩家位置 + 偏移；用帧率无关的阻尼插值（不同帧率下手感一致）
        Vector3 goal = target.position + offset;
        transform.position = Vector3.Lerp(
            transform.position, goal,
            1f - Mathf.Exp(-smooth * Time.deltaTime));

        // 始终看向玩家前上方，保证画面里能看到前方的跑道
        Vector3 lookPoint = target.position + lookAhead;
        transform.rotation = Quaternion.LookRotation(lookPoint - transform.position);
    }
}