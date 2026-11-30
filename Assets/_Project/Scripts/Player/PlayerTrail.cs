using UnityEngine;

/// <summary>
/// 角色特效：拖尾颜色同步 + 落地扬尘 + 颜色死亡粒子爆散
/// </summary>
public class PlayerTrail : MonoBehaviour
{
    public PlayerController player;      
    public ParticleSystem trail;         
    public ParticleSystem landDust;      
    public ParticleSystem deathBurst;    

    public Color orange = new Color(1f, 0.55f, 0f, 0.9f);
    public Color magenta = new Color(1f, 0f, 1f, 0.9f);

    ParticleSystem.EmissionModule em;

    void Awake()
    {
        em = trail.emission;
        player.OnLand += PlayLandDust;
        player.OnDeath += PlayDeathBurst;
    }

    void PlayLandDust()
    {
        if (landDust != null) landDust.Play();
    }

    void PlayDeathBurst(string reason)
    {
        if (deathBurst == null || reason != "颜色不匹配") return;
        var main = deathBurst.main;
        main.startColor = player.ColorIndex == 0 ? orange : magenta;
        deathBurst.Play();
    }

    void LateUpdate()
    {
        var main = trail.main;
        main.startColor = player.ColorIndex == 0 ? orange : magenta;

        em.enabled = !player.IsDead;   // 死亡后停止发射
    }
}