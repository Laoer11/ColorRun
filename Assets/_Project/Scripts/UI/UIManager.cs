using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI 门面：面板显隐、按钮绑定、计时刷新、操作提示
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI timerText;

    [Header("面板")]
    public GameObject pausePanel;
    public GameObject failPanel;
    public GameObject successPanel;
    public TextMeshProUGUI failCauseText;      // 死因副标题
    public TextMeshProUGUI failTimeText;       // 失败面板用时
    public TextMeshProUGUI successTitleText;   // "第 X 关完成"
    public TextMeshProUGUI successTimeText;    // 胜利面板用时

    [Header("操作提示")]
    public GameObject hintRoot;                // HintText 物体（挂 CanvasGroup）
    public TextMeshProUGUI hintText;
    public float hintDuration = 5f;

    [Header("按钮")]
    public Button pauseButton;
    public Button resumeButton;
    public Button pauseRestartButton;
    public Button retryButton;
    public Button nextButton;

    GameManager game;
    GameTimer timer;
    Coroutine hintRoutine;

    void Awake()
    {
        game = GetComponent<GameManager>();
        timer = GetComponent<GameTimer>();
    }

    void Start()
    {
        pauseButton.onClick.AddListener(() =>
        {
            if (game.State == GameManager.GameState.Playing) game.Pause();
        });
        resumeButton.onClick.AddListener(game.Resume);
        pauseRestartButton.onClick.AddListener(game.RestartLevel);
        retryButton.onClick.AddListener(game.RestartLevel);
        nextButton.onClick.AddListener(game.NextLevel);
    }

    void Update()
    {
        timerText.text = timer.Formatted;
    }

    public void ShowLevel(int index) => levelText.text = $"第 {index} 关";

    public void HideAllPanels()
    {
        pausePanel.SetActive(false);
        failPanel.SetActive(false);
        successPanel.SetActive(false);
        HideHint();
    }

    /// <summary>强制隐藏提示横幅（供面板弹出时调用，防止 FadeHint 协程被 timeScale 冻住后残留）</summary>
    void HideHint()
    {
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoot.SetActive(false);
    }

    public void ShowPause()
    {
        HideAllPanels();
        HideHint();
        pausePanel.SetActive(true);
    }

    public void ShowFail(string cause, float time)
    {
        HideAllPanels();
        HideHint();
        failCauseText.text = cause;
        failTimeText.text = $"本关用时 {timer.Format(time)}";
        failPanel.SetActive(true);
    }

    public void ShowSuccess(int levelIndex, float time)
    {
        HideAllPanels();
        HideHint();
        successTitleText.text = $"第 {levelIndex} 关完成";
        successTimeText.text = $"本关用时 {timer.Format(time)}";
        successPanel.SetActive(true);
    }

    public void ShowHint()
    {
        hintText.text = GameInput.TouchMode
            ? "点击左半边屏幕跳跃  长按跳更高更远  点击右半边屏幕变色"
            : "空格跳跃  长按远跳  F 变色";

        var cg = hintRoot.GetComponent<CanvasGroup>();
        cg.alpha = 1f;
        hintRoot.SetActive(true);

        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(FadeHint(cg));
    }

    IEnumerator FadeHint(CanvasGroup cg)
    {
        yield return new WaitForSecondsRealtime(hintDuration - 1f);   // 先显示 4 秒（不受 timeScale 影响）
        float t = 1f;                                              // 再花 1 秒淡出
        while (t > 0f)
        {
            t -= Time.unscaledDeltaTime;                            // 用 unscaled 版，暂停时也能淡出
            cg.alpha = Mathf.Clamp01(t);
            yield return null;
        }
        hintRoot.SetActive(false);
    }
}
