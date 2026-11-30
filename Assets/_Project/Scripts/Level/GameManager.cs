using System.Collections;
using UnityEngine;

/// <summary>
/// 游戏流程状态机：Playing / Paused / Failed / Success
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Playing, Paused, Failed, Success }

    public static GameManager Instance { get; private set; }

    [Header("引用")]
    public LevelConfig[] levels;
    public PlayerController player;
    public LevelBuilder builder;
    public UIManager ui;
    public GameTimer timer;

    int index;
    public GameState State { get; private set; } = GameState.Playing;

    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;   // 强制 60帧
        QualitySettings.vSyncCount = 0;     // PC 端关垂直同步，配合上面统一 60 帧
    }

    void Start()
    {
        player.OnFinished += HandleFinished;
        player.OnDeath += HandleDeath;
        LoadLevel(0);
    }

    void Update()
    {
        if (GameInput.PauseDown)
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        // R = 重开当前关（胜利面板出现后禁用，强制走"下一关"按钮）
        if (GameInput.RestartDown && State != GameState.Success)
            RestartLevel();
    }

    public void Pause()
    {
        State = GameState.Paused;
        Time.timeScale = 0f;
        ui.ShowPause();
    }

    public void Resume()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        ui.HideAllPanels();
    }

    void LoadLevel(int i)
    {
        index = i;
        State = GameState.Playing;
        Time.timeScale = 1f;

        LevelConfig cfg = levels[index];
        builder.Build(cfg);
        player.ResetTo(cfg.spawnPoint, cfg.startColorIndex, cfg.FinishZ);
        timer.ResetTimer();
        ui.HideAllPanels();
        ui.ShowLevel(index + 1);
        ui.ShowHint();
        Debug.Log($"[GameManager] 加载第 {index + 1} 关，终点 z={cfg.FinishZ}");
    }

    public void RestartLevel() => LoadLevel(index);

    public void NextLevel() => LoadLevel((index + 1) % levels.Length);

    void HandleFinished(float time)
    {
        State = GameState.Success;
        ui.ShowSuccess(index + 1, timer.Elapsed);
        Debug.Log($"[GameManager] 第 {index + 1} 关通关！用时 {timer.Elapsed:F2}s");
    }

    void HandleDeath(string reason)
    {
        if (State != GameState.Playing) return;
        State = GameState.Failed;
        StartCoroutine(ShowFailAfterDelay(0.7f, reason));
    }

    IEnumerator ShowFailAfterDelay(float t, string reason)
    {
        yield return new WaitForSeconds(t);
        ui.ShowFail(DeathCauseText(reason), timer.Elapsed);
    }

    string DeathCauseText(string reason) => reason == "坠落" ? "掉进了缝隙" : reason;
}
