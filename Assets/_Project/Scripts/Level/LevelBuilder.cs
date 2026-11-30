using UnityEngine;

/// <summary>
/// 关卡生成器：按 LevelConfig 的表沿 +Z 摆放长条；Clear 清场
/// </summary>
public class LevelBuilder : MonoBehaviour
{
    [Header("引用")]
    public GameObject stripPrefab;     
    public Material stripOrange;       
    public Material stripMagenta;      
    public Material stripFinish;       
    Transform root;                    // 本关所有长条的父物体

    public void Build(LevelConfig config)
    {
        Clear();
        root = new GameObject("LevelRoot").transform;

        float z = 0f;   // 下一块长条的起始边
        for (int i = 0; i < config.strips.Length; i++)
        {
            LevelConfig.StripData s = config.strips[i];
            z += s.gapBefore;                       // 先跳过缝隙
            bool isLast = i == config.strips.Length - 1;

            // 中心 = 起始边 + 半长；y=-0.5 保证顶面在 y=0（老规矩）
            Vector3 pos = new Vector3(0f, -0.5f, z + s.length * 0.5f);
            Vector3 scale = new Vector3(3f, 1f, s.length);

            GameObject go = Instantiate(stripPrefab, pos, Quaternion.identity, root);
            go.name = isLast ? "Strip_Finish" : $"Strip_{i + 1}";
            go.transform.localScale = scale;

            Strip strip = go.GetComponent<Strip>();
            strip.isFinish = isLast;
            strip.colorIndex = isLast ? -1 : s.colorIndex;

            // sharedMaterial：长条们共享资产，批量换色零开销（角色才用 .material 实例）
            go.GetComponent<Renderer>().sharedMaterial =
                isLast ? stripFinish
                       : (s.colorIndex == 0 ? stripOrange : stripMagenta);

            z += s.length;                           // 起始边推进到本条末端
        }
    }

    public void Clear()
    {
        if (root != null) Destroy(root.gameObject);
    }
}