using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 직선으로 날아가는 탄환(미사일). 관통 수만큼 적을 더 뚫고 지나간다.
/// 프리팹에 Collider2D(Is Trigger) + Rigidbody2D(Kinematic) 필요.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float lifeTime = 3f;

    private float damage;
    private float speed;
    private int remainingHits;
    private float lifeTimer;
    private readonly HashSet<Enemy> hitEnemies = new();

    /// <param name="pierce">관통 수. 0이면 첫 적에 맞고 사라짐</param>
    public void Init(Vector2 direction, float damage, float speed, int pierce)
    {
        this.damage = damage;
        this.speed = speed;
        remainingHits = pierce + 1;
        lifeTimer = lifeTime;
        hitEnemies.Clear();
        transform.up = direction.normalized;
    }

    private void Update()
    {
        transform.position += transform.up * (speed * Time.deltaTime);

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

        enemy.TakeDamage(damage);
        remainingHits--;

        if (remainingHits <= 0)
            SimplePool.Despawn(gameObject);
    }
}
