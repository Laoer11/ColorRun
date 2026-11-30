using UnityEngine;

/// <summary>
/// 音频管理：BGM 循环 + 暂停降音量 + SFX 五连
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Header("BGM")]
    public AudioClip bgm;
    [Range(0f, 1f)] public float bgmVolume = 0.5f;
    [Range(0f, 1f)] public float pausedVolume = 0.2f;

    [Header("SFX 音效")]
    public AudioClip jumpSfx;
    public AudioClip landSfx;
    public AudioClip switchSfx;
    public AudioClip dieSfx;
    public AudioClip winSfx;
    [Range(0f, 1f)] public float sfxVolume = 0.7f;

    [Header("引用")]
    public PlayerController player;

    AudioSource bgmSource;
    AudioSource sfxSource;

    void Awake()
    {
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;
        bgmSource.spatialBlend = 0f;   // 2D 音频：全屏均匀响
        bgmSource.clip = bgm;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;
        sfxSource.spatialBlend = 0f;
    }

    void Start()
    {
        if (bgm != null) bgmSource.Play();

        if (player != null)
        {
            player.OnJump += () => PlaySfx(jumpSfx);
            player.OnLand += () => PlaySfx(landSfx);
            player.OnSwitchColor += _ => PlaySfx(switchSfx);
            player.OnDeath += _ => PlaySfx(dieSfx);
            player.OnFinished += _ => PlaySfx(winSfx);
        }
    }

    void Update()
    {
        // 跟随游戏状态调 BGM：暂停=降音量继续播，其余=正常音量
        // 死亡/过关不属于 Paused → BGM 不中断不重启
        var gm = GameManager.Instance;
        if (gm == null) return;

        float target = gm.State == GameManager.GameState.Paused ? pausedVolume : bgmVolume;
        // 用 unscaledDeltaTime：暂停时 deltaTime=0，普通插值会卡住不动
        bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, target,
                                             Time.unscaledDeltaTime * 2f);
    }

    void PlaySfx(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip);
    }
}