using System;
using UnityEngine;

/// <summary>
/// 关卡配置（ScriptableObject）：一张"跑道表"，Inspector 里编辑
/// </summary>
[CreateAssetMenu(menuName = "ColorRun/LevelConfig")]
public class LevelConfig : ScriptableObject
{
    [Serializable]
    public class StripData
    {
        public float gapBefore;   // 与上一条之间的缝隙宽（首条填 0）
        public float length;      // 本条 Z 向长度
        public int colorIndex;    // 0=橙 1=品红（末条自动视为终点，此字段被忽略）
    }

    public StripData[] strips;    // 跑道表，最后一条自动成为终点
    public Vector3 spawnPoint;    // 出生点
    public int startColorIndex = 0;   // 出生颜色（第2关用橙色出生考验入场变色）

    /// <summary>终点线 z 坐标 = 全部长条+缝隙总长 - 0.5</summary>
    public float FinishZ
    {
        get
        {
            float z = 0f;
            foreach (var s in strips) z += s.gapBefore + s.length;
            return z - 0.5f;
        }
    }
}