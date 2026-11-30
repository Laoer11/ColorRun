using UnityEngine;

/// <summary>
/// 跑道长条：声明自己的颜色与是否终点
/// </summary>
public class Strip : MonoBehaviour
{
    [Tooltip("0=橙 1=品红；终点条会强制跳过颜色判定")]
    public int colorIndex = 0;

    [Tooltip("勾选=终点跑道，踩上即过关（不判色）")]
    public bool isFinish = false;
}