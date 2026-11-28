using UnityEngine;

/// <summary>
/// 플레이어 기본 무기: 타겟이 있고 총이 어느 정도 조준되면 일정 간격으로 탄환 발사.
/// 스탯은 WeaponStats 에서 읽으므로 강화 카드가 그대로 반영된다.
///
/// 플레이어 카드 대응:
///  피해 강화      Damage +50%
///  탄환 증가      ProjectileCount +1, Damage -15%
///  관통탄환       Pierce +1 / +2
///  스팀팩         Special: Steampack
///  폭발탄환       ExplosionChance +0.1
///  폭발범위+      Area +50%
///  탄환분열(진급) Special: BulletSplit, SubProjectileCount +2
///  보조탄환       SubProjectileCount +2
/// </summary>
[RequireComponent(typeof(PlayerAim))]
public class PlayerWeapon : WeaponBase
{
    [Header("References")]
    [SerializeField] private Bullet bulletPrefab;
    [Tooltip("탄환이 나가는 위치 (gunPivot 의 자식, 총구 끝)")]
    [SerializeField] private Transform muzzle;

    [Header("Bullet")]
    [SerializeField] private float bulletSpeed = 12f;
    [Tooltip("탄환이 여러 발일 때 발사 사이 각도")]
    [SerializeField] private float spreadAngle = 8f;
    [Tooltip("폭발 기본 반경 (Area 스탯이 곱해짐)")]
    [SerializeField] private float baseExplosionRadius = 1.2f;
    [Tooltip("보조탄환 피해 배율")]
    [SerializeField] private float subBulletDamageRatio = 0.5f;

    [Header("Steampack")]
    [SerializeField] private int steampackTriggerShots = 450;
    [SerializeField] private int steampackDurationShots = 70;
    [SerializeField] private float steampackDamageBonus = 1f;    // +100%
    [SerializeField] private float steampackFireRateBonus = 1f;  // 쿨타임 가속 +100%

    [Header("Fire Condition")]
    [Tooltip("총 방향과 타겟 방향 차이가 이 각도 이내일 때만 발사")]
    [SerializeField] private float aimTolerance = 20f;

    /// <summary>누적 발사 횟수</summary>
    public int ShotCount { get; private set; }

    /// <summary>스팀팩 남은 공격 횟수 (0 이면 비활성)</summary>
    public int SteampackShotsLeft { get; private set; }
    public bool IsSteampackActive => SteampackShotsLeft > 0;

    private PlayerAim aim;
    private float cooldown;
    private int shotsUntilSteampack;

    protected override void Awake()
    {
        base.Awake();
        aim = GetComponent<PlayerAim>();
        shotsUntilSteampack = steampackTriggerShots;
    }

    protected override void SetupDefaultStats()
    {
        stats.EnsureBase(StatType.Damage, 5f);
        stats.EnsureBase(StatType.FireRate, 4f);
        stats.EnsureBase(StatType.ProjectileCount, 1f);
        stats.EnsureBase(StatType.Pierce, 0f);
        stats.EnsureBase(StatType.Area, 1f);
        stats.EnsureBase(StatType.ExplosionChance, 0f);
        stats.EnsureBase(StatType.SubProjectileCount, 0f);
    }

    private void Update()
    {
        cooldown -= Time.deltaTime;
        if (cooldown > 0f)
            return;

        if (bulletPrefab == null || !aim.IsAimedAtTarget(aimTolerance))
            return;

        Fire();

        float rate = stats.Get(StatType.FireRate);
        if (IsSteampackActive)
            rate *= 1f + steampackFireRateBonus;
        cooldown = 1f / Mathf.Max(0.01f, rate);
    }

    private void Fire()
    {
        Transform origin = muzzle != null ? muzzle : aim.GunPivot;
        Vector2 baseDir = aim.AimDirection;

        float damage = stats.Get(StatType.Damage);
        if (IsSteampackActive)
            damage *= 1f + steampackDamageBonus;

        int count = Mathf.Max(1, stats.GetInt(StatType.ProjectileCount));
        int splitCount = 0;
        if (HasSpecial(SpecialEffect.BulletSplit))
        {
            splitCount = stats.GetInt(StatType.SubProjectileCount);
            if (IsSteampackActive)
                splitCount *= 2; // "스팀팩 중에는 보조탄환 2배"
        }

        var info = new Bullet.Info
        {
            damage = damage,
            speed = bulletSpeed,
            pierce = stats.GetInt(StatType.Pierce),
            explosionChance = stats.Get(StatType.ExplosionChance),
            explosionRadius = baseExplosionRadius * stats.Get(StatType.Area),
            splitCount = splitCount,
            splitDamageRatio = subBulletDamageRatio,
            scale = 1f,
        };

        // 여러 발이면 가운데를 기준으로 부채꼴로 퍼짐
        float startAngle = -spreadAngle * (count - 1) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            info.direction = Rotate(baseDir, startAngle + spreadAngle * i);
            Bullet bullet = SimplePool.Spawn(bulletPrefab, origin.position, Quaternion.identity);
            bullet.Init(info);
        }

        ShotCount++;
        UpdateSteampack();
    }

    private void UpdateSteampack()
    {
        if (IsSteampackActive)
        {
            SteampackShotsLeft--;
            return;
        }

        if (!HasSpecial(SpecialEffect.Steampack))
            return;

        shotsUntilSteampack--;
        if (shotsUntilSteampack <= 0)
        {
            shotsUntilSteampack = steampackTriggerShots;
            SteampackShotsLeft = steampackDurationShots;
        }
    }

    public static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
}
