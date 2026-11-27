using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 기본 적. 아래로 걸어 내려와 stopY 에서 멈춘다 (벙커 공격은 다음 단계에서).
/// 살아있는 적 목록(Active)을 들고 있어서 Physics 검색 없이 가장 가까운 적을 찾을 수 있다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> Active = new();

    /// <summary>적이 죽었을 때 (경험치/레벨바에서 구독 예정)</summary>
    public static event Action<Enemy> OnAnyDied;

    [SerializeField] private float maxHp = 10f;
    [SerializeField] private float moveSpeed = 1.2f;
    [SerializeField] private float stopY = -2.5f;
    [SerializeField] private int expReward = 1;

    public float Hp { get; private set; }
    public bool IsAlive => Hp > 0f;
    public int ExpReward => expReward;

    private void OnEnable()
    {
        Hp = maxHp;
        Active.Add(this);
    }

    private void OnDisable()
    {
        Active.Remove(this);
    }

    private void Update()
    {
        Vector3 pos = transform.position;
        if (pos.y > stopY)
        {
            pos.y = Mathf.Max(stopY, pos.y - moveSpeed * Time.deltaTime);
            transform.position = pos;
        }
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive)
            return;

        Hp -= damage;
        if (Hp <= 0f)
            Die();
    }

    private void Die()
    {
        OnAnyDied?.Invoke(this);
        SimplePool.Despawn(gameObject);
    }

    /// <summary>from 에서 가장 가까운 살아있는 적. 없으면 null.</summary>
    public static Enemy FindNearest(Vector2 from)
    {
        Enemy nearest = null;
        float bestSqr = float.MaxValue;

        for (int i = 0; i < Active.Count; i++)
        {
            Enemy e = Active[i];
            if (!e.IsAlive)
                continue;

            float sqr = ((Vector2)e.transform.position - from).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = e;
            }
        }
        return nearest;
    }
}
