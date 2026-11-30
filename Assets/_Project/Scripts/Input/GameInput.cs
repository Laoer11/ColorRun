using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 全局输入统一封装：游戏逻辑只读本类，不直接碰 Input
/// 触屏：左半屏=跳(按住=长跳)、右半屏点按=变色
/// 键鼠：Space/左键=跳、F/右键=变色、Esc/P=暂停、R=重开(调试用)
/// </summary>
public static class GameInput
{
    public static bool TouchMode { get; private set; }

    public static bool JumpDown { get; private set; }      // 本帧刚按下跳跃
    public static bool JumpHeld { get; private set; }      // 跳跃正被按住
    public static bool JumpUp { get; private set; }        // 本帧刚松开跳跃
    public static bool SwitchColorDown { get; private set; } // 本帧刚按下变色
    public static bool PauseDown { get; private set; }     // 本帧刚按下暂停
    public static bool RestartDown { get; private set; }   // 本帧刚按下重开（触屏端第6章用UI按钮）

    static bool touchJumpHeld;
    static int jumpFingerId = -1;
#if UNITY_EDITOR
    static bool forceTouch;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        var go = new GameObject("~GameInputDriver");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<Driver>();
    }

    class Driver : MonoBehaviour
    {
        void Update() => GameInput.Refresh();
    }

    // 编辑器里一旦检测到触摸输入（Device Simulator 会产生触摸事件但 isMobilePlatform 仍为 false），
    // 就自动锁定触屏模式直到运行结束，避免需要手动按 F1
#if UNITY_EDITOR
    static bool autoTouchLocked;
#endif

    static void Refresh()
    {
#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.F1))
        {
            forceTouch = !forceTouch;
            autoTouchLocked = false;   // 手动切换时重置自动锁
            Debug.Log($"[GameInput] 强制触屏模式 = {forceTouch}");
        }
        // 智能检测：有触摸输入就自动进触屏模式
        if (Input.touchCount > 0 && !autoTouchLocked)
        {
            autoTouchLocked = true;
            Debug.Log("[GameInput] 检测到触摸输入，自动切换为触屏模式");
        }
        TouchMode = forceTouch || autoTouchLocked || Application.isMobilePlatform;
#else
        TouchMode = Application.isMobilePlatform;
#endif
        if (TouchMode) RefreshTouch();
        else RefreshKeyboardMouse();
    }

    static void RefreshTouch()
    {
        JumpDown = JumpUp = SwitchColorDown = PauseDown = RestartDown = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);

            // 命中 UI 的手指不算游戏输入
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(t.fingerId))
                continue;

            if (t.phase == TouchPhase.Began)
            {
                if (t.position.x < Screen.width * 0.5f)   // 左半屏
                {
                    jumpFingerId = t.fingerId;
                    touchJumpHeld = true;
                    JumpDown = true;
                }
                else                                       // 右半屏
                {
                    SwitchColorDown = true;
                }
            }
            else if (t.fingerId == jumpFingerId && t.phase == TouchPhase.Ended)
            {
                jumpFingerId = -1;
                touchJumpHeld = false;
                JumpUp = true;
            }
        }
        JumpHeld = touchJumpHeld;
    }

    static void RefreshKeyboardMouse()
    {
        bool mouseOverUI = EventSystem.current != null
                           && EventSystem.current.IsPointerOverGameObject();

        bool mouseDown = Input.GetMouseButtonDown(0) && !mouseOverUI;
        bool mouseUp = Input.GetMouseButtonUp(0) && !mouseOverUI;
        bool mouseHeld = Input.GetMouseButton(0) && !mouseOverUI;

        JumpDown = Input.GetKeyDown(KeyCode.Space) || mouseDown;
        JumpUp = Input.GetKeyUp(KeyCode.Space) || mouseUp;
        JumpHeld = Input.GetKey(KeyCode.Space) || mouseHeld;
        SwitchColorDown = Input.GetKeyDown(KeyCode.F)
                          || (Input.GetMouseButtonDown(1) && !mouseOverUI);
        PauseDown = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        RestartDown = Input.GetKeyDown(KeyCode.R);
    }
}