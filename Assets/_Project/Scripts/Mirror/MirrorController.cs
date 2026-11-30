using UnityEngine;

/// <summary>
/// 镜面反射：每帧把镜像相机摆到主相机关于镜面(y = mirrorY)的对称位姿，
/// 渲染结果写进 RenderTexture 供地板 Shader 采样
/// </summary>
[RequireComponent(typeof(Camera))]
public class MirrorController : MonoBehaviour
{
    public Camera mainCamera;      
    public Renderer mirrorRenderer;
    public float mirrorY = -6f;    // 镜面高度，与 MirrorPlane 的 Y 一致
    public int rtWidth = 1024;     
    public int rtHeight = 512;     

    Camera cam;
    RenderTexture rt;

    void Start()
    {
        cam = GetComponent<Camera>();
        cam.depth = -10;                       // 先于主相机渲染
        rt = new RenderTexture(rtWidth, rtHeight, 24);
        cam.targetTexture = rt;
        mirrorRenderer.material.SetTexture("_ReflectionTex", rt);
    }

    void LateUpdate()
    {
        Transform t = mainCamera.transform;

        // 位置镜像：x/z 不变，y 关于 mirrorY 对称
        Vector3 pos = t.position;
        transform.position = new Vector3(pos.x, 2f * mirrorY - pos.y, pos.z);

        // 朝向镜像：forward 和 up 的 y 分量取反，构成"倒着看"的相机
        Vector3 fwd = new Vector3(t.forward.x, -t.forward.y, t.forward.z);
        Vector3 up = new Vector3(t.up.x, -t.up.y, t.up.z);
        transform.rotation = Quaternion.LookRotation(fwd, up);

        // 投影参数同步：宽高比不一致倒影会拉伸错位
        cam.fieldOfView = mainCamera.fieldOfView;
        cam.aspect = mainCamera.aspect;
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
    }
}