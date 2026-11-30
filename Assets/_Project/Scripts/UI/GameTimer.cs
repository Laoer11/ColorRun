using UnityEngine;

/// <summary>
/// 关卡计时器：仅在 Playing 状态累加，mm:ss.ff 格式化
/// </summary>
public class GameTimer : MonoBehaviour
{
    public float Elapsed { get; private set; }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm != null && gm.State == GameManager.GameState.Playing)
            Elapsed += Time.deltaTime;
    }

    public void ResetTimer() => Elapsed = 0f;

    public string Formatted => Format(Elapsed);

    public string Format(float t)
    {
        int min = (int)t / 60;
        return $"{min:00}:{t - min * 60:00.00}";
    }
}
