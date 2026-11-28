using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 직선으로 날아가는 탄환(미사일).
/// 관통, 확률 폭발, 명중 시 보조탄환 분열을 지원한다.
/// 프리팹에 Collider2D(Is Trigger) + Rigidbody2D(Kinematic) 필요.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    public struct Info
    {
        public Vector2 direction;
        public float damage;
        public float speed;
        public int pierce;              // 0 이면 첫 적에 맞고 사라짐
        public float explosionChance;   // 0~1
        public float explosionRadius;
        public int splitCount;          // 명중 시 분열할 보조탄환 수 (0 이면 분열 없음)
        public float splitDamageRatio;
        public float scale;
        public Enemy ignore;            // 이 적은 맞히지 않음 (분열 직후 같은 적에 맞는 것 방지)
    }

    [SerializeField] private float lifeTime = 3f;
    [Tooltip("폭발 이펙트 (선택, 풀에서 생성 후 자동 반환은 이펙트 쪽에서 처리)")]
    [SerializeField] private GameObject explosionEffectPrefab;

    private Info info;
    private int remainingHits;
    private float lifeTimer;
    private Vector3 originalScale;
    private bool scaleCached;
    private readonly HashSet<Enemy> hitEnemies = new();

    private static readonly List<Enemy> tempEnemies = new();

    public void Init(Info bulletInfo)
    {
        if (!scaleCached)
        {
            originalScale = transform.localScale;
            scaleCached = true;
        }

        info = bulletInfo;
        remainingHits = info.pierce + 1;
        lifeTimer = lifeTime;
        hitEnemies.Clear();
        if (info.ignore != null)
            hitEnemies.Add(info.ignore);

        transform.up = info.direction.normalized;
        transform.localScale = originalScale * (info.scale > 0f ? info.scale : 1f);
    }

    private void Update()
    {
        transform.position += transform.up * (info.speed * Time.deltaTime);

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
            SimplePool.Despawn(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (remainingHits <= 0)
            return;

        if (!other.TryGetComponent(out Enemy enemy) || !enemy.IsAlive || !hitEnemies.Add(enemy))
            return;

        Vector3 hitPos = transform.position;
        enemy.TakeDamage(info.damage);
        remainingHits--;

        if (info.explosionChance > 0f && Random.value < info.explosionChance)
            Explode(hitPos);

        if (info.splitCount > 0)
            Split(hitPos, enemy);

        if (remainingHits <= 0)
            SimplePool.Despawn(gameObject);
    }

    private void Explode(Vector3 center)
    {
        float sqrRadius = info.explosionRadius * info.explosionRadius;

        // 피해 처리 중 적이 죽으면 Enemy.Active 가 바뀌므로 복사본으로 순회
        tempEnemies.Clear();
        tempEnemies.AddRange(Enemy.Active);
        foreach (Enemy e in tempEnemies)
        {
            if (e.IsAlive && (e.transform.position - center).sqrMagnitude <= sqrRadius)
                e.TakeDamage(info.damage);
        }

        if (explosionEffectPrefab != null)
        {
            GameObject fx = SimplePool.Spawn(explosionEffectPrefab, center, Quaternion.identity);
            fx.transform.localScale = Vector3.one * info.explosionRadius * 2f;
        }
    }

    private void Split(Vector3 center, Enemy hitEnemy)
    {
        PooledObject pooled = GetComponent<PooledObject>();
        if (pooled == null || pooled.Prefab == null)
            return;

        var sub = new Info
        {
            damage = info.damage * info.splitDamageRatio,
            speed = info.speed,
            pierce = 0,
            explosionChance = 0f,
            splitCount = 0, // 보조탄환은 다시 분열하지 않음
            scale = 0.6f,
            ignore = hitEnemy,
        };

        // 진행 방향 기준으로 부채꼴(±60도)로 퍼짐
        float spread = 120f;
        float step = info.splitCount > 1 ? spread / (info.splitCount - 1) : 0f;
        float start = info.splitCount > 1 ? -spread * 0.5f : 0f;
        for (int i = 0; i < info.splitCount; i++)
        {
            sub.direction = PlayerWeapon.Rotate(transform.up, start + step * i);
            GameObject obj = SimplePool.Spawn(pooled.Prefab, center, Quaternion.identity);
            obj.GetComponent<Bullet>().Init(sub);
        }
    }
}
