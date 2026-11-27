using UnityEngine;

/// <summary>
/// 테스트용 단순 스포너: 화면 위쪽 랜덤 X 위치에 일정 간격으로 적 생성.
/// (다음 단계에서 웨이브 데이터 기반으로 교체 예정)
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private float spawnHalfWidth = 2.5f;

    private float timer;

    private void Update()
    {
        if (enemyPrefab == null)
            return;

        timer += Time.deltaTime;
        while (timer >= spawnInterval)
        {
            timer -= spawnInterval;
            Vector3 pos = transform.position + Vector3.right * Random.Range(-spawnHalfWidth, spawnHalfWidth);
            SimplePool.Spawn(enemyPrefab, pos, Quaternion.identity);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Vector3 p = transform.position;
        Gizmos.DrawLine(p + Vector3.left * spawnHalfWidth, p + Vector3.right * spawnHalfWidth);
    }
#endif
}
