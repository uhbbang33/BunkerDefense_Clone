using UnityEngine;

/// <summary>
/// 플레이어 기본 무기: 타겟이 있고 총이 어느 정도 조준되면 일정 간격으로 탄환 발사.
/// 스탯 필드는 이후 강화 카드(피해+50%, 탄환 수+1, 관통+1 ...)가 수정할 대상.
/// </summary>
[RequireComponent(typeof(PlayerAim))]
public class PlayerWeapon : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Bullet bulletPrefab;
    [Tooltip("탄환이 나가는 위치 (gunPivot 의 자식, 총구 끝)")]
    [SerializeField] private Transform muzzle;

    [Header("Stats")]
    [SerializeField] private float damage = 5f;
    [Tooltip("초당 발사 횟수")]
    [SerializeField] private float fireRate = 4f;
    [SerializeField] private int bulletCount = 1;
    [SerializeField] private int pierce = 0;
    [SerializeField] private float bulletSpeed = 12f;
    [Tooltip("탄환이 여러 발일 때 발사 사이 각도")]
    [SerializeField] private float spreadAngle = 8f;

    [Header("Fire Condition")]
    [Tooltip("총 방향과 타겟 방향 차이가 이 각도 이내일 때만 발사")]
    [SerializeField] private float aimTolerance = 20f;

    public float Damage { get => damage; set => damage = value; }
    public float FireRate { get => fireRate; set => fireRate = Mathf.Max(0.01f, value); }
    public int BulletCount { get => bulletCount; set => bulletCount = Mathf.Max(1, value); }
    public int Pierce { get => pierce; set => pierce = Mathf.Max(0, value); }

    /// <summary>누적 발사 횟수 (스팀팩 "450회 공격 시 발동" 등에 사용 예정)</summary>
    public int ShotCount { get; private set; }

    private PlayerAim aim;
    private float cooldown;

    private void Awake()
    {
        aim = GetComponent<PlayerAim>();
    }

    private void Update()
    {
        cooldown -= Time.deltaTime;
        if (cooldown > 0f)
            return;

        if (bulletPrefab == null || !aim.IsAimedAtTarget(aimTolerance))
            return;

        Fire();
        cooldown = 1f / fireRate;
    }

    private void Fire()
    {
        Transform origin = muzzle != null ? muzzle : aim.GunPivot;
        Vector2 baseDir = aim.AimDirection;

        // 여러 발이면 가운데를 기준으로 부채꼴로 퍼짐
        float startAngle = -spreadAngle * (bulletCount - 1) * 0.5f;
        for (int i = 0; i < bulletCount; i++)
        {
            Vector2 dir = Rotate(baseDir, startAngle + spreadAngle * i);
            Bullet bullet = SimplePool.Spawn(bulletPrefab, origin.position, Quaternion.identity);
            bullet.Init(dir, damage, bulletSpeed, pierce);
        }

        ShotCount++;
    }

    private static Vector2 Rotate(Vector2 v, float degrees)
    {
        float rad = degrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
    }
}
