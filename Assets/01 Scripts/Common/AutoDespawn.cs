using UnityEngine;

/// <summary>이펙트 등 풀에서 생성된 오브젝트를 일정 시간 뒤 자동으로 풀에 반환.</summary>
public class AutoDespawn : MonoBehaviour
{
    [SerializeField] private float delay = 0.3f;

    private float timer;

    private void OnEnable()
    {
        timer = delay;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
            SimplePool.Despawn(gameObject);
    }
}
