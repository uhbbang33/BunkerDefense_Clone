using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 프리팹별 오브젝트 풀. Instantiate/Destroy 대신 Spawn/Despawn 을 사용한다.
/// 물량 게임이라 적/탄환은 반드시 이걸로 생성할 것.
/// </summary>
public static class SimplePool
{
    private static readonly Dictionary<GameObject, Stack<GameObject>> pools = new();
    private static Transform root;

    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!pools.TryGetValue(prefab, out Stack<GameObject> stack))
        {
            stack = new Stack<GameObject>();
            pools.Add(prefab, stack);
        }

        GameObject obj = null;
        while (stack.Count > 0 && obj == null)
            obj = stack.Pop(); // 씬 전환 등으로 파괴된 항목은 건너뜀

        if (obj == null)
        {
            obj = Object.Instantiate(prefab, position, rotation, GetRoot());
            obj.AddComponent<PooledObject>().Prefab = prefab;
        }
        else
        {
            obj.transform.SetPositionAndRotation(position, rotation);
        }

        obj.SetActive(true);
        return obj;
    }

    public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
    {
        return Spawn(prefab.gameObject, position, rotation).GetComponent<T>();
    }

    public static void Despawn(GameObject obj)
    {
        if (obj == null || !obj.activeSelf)
            return;

        PooledObject pooled = obj.GetComponent<PooledObject>();
        if (pooled == null || pooled.Prefab == null)
        {
            Object.Destroy(obj); // 풀에서 만든 게 아니면 그냥 파괴
            return;
        }

        obj.SetActive(false);
        pools[pooled.Prefab].Push(obj);
    }

    private static Transform GetRoot()
    {
        if (root == null)
            root = new GameObject("[Pool]").transform;
        return root;
    }
}

/// <summary>풀에서 생성된 오브젝트에 자동으로 붙는 표식.</summary>
public class PooledObject : MonoBehaviour
{
    public GameObject Prefab;
}
