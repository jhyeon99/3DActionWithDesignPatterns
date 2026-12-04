using System.Collections.Generic;
using UnityEngine;

// 문자열 ID 마다 Pool<T> 하나를 두고, ID 로 인스턴스를 꺼낸다. 팩토리가 내부에서 사용한다.
public class PoolRegistry<T> where T : Component
{
    private readonly Dictionary<string, Pool<T>> _pools = new Dictionary<string, Pool<T>>();
    private readonly Dictionary<string, T> _prefabs = new Dictionary<string, T>();

    public PoolRegistry(IEnumerable<PrefabEntry> entries)
    {
        if (entries == null)
        {
            return;
        }

        foreach (PrefabEntry entry in entries)
        {
            Add(entry);
        }
    }

    public IReadOnlyCollection<string> Ids => _pools.Keys;

    // 모든 풀이 지금까지 만든 인스턴스 수의 합
    public int CountAll
    {
        get
        {
            int count = 0;
            foreach (Pool<T> pool in _pools.Values)
            {
                count += pool.CountAll;
            }

            return count;
        }
    }

    // 모든 풀에서 현재 사용 중인 인스턴스 수의 합
    public int CountActive
    {
        get
        {
            int count = 0;
            foreach (Pool<T> pool in _pools.Values)
            {
                count += pool.CountActive;
            }

            return count;
        }
    }

    public bool TryGetPrefab(string id, out T prefab)
    {
        if (id == null)
        {
            prefab = null;
            return false;
        }

        return _prefabs.TryGetValue(id, out prefab);
    }

    // id 에 해당하는 풀에서 인스턴스를 꺼낸다. 등록되지 않은 id 면 false 를 돌려준다.
    public bool TryRent(string id, Vector3 position, Quaternion rotation, out T instance)
    {
        if (id != null && _pools.TryGetValue(id, out Pool<T> pool))
        {
            instance = pool.Rent(position, rotation);
            return true;
        }

        Debug.LogError($"[PoolRegistry] 등록되지 않은 ID입니다: {id}");
        instance = null;
        return false;
    }

    // 모든 풀의 사용 중인 인스턴스를 돌려받는다.
    public void ReturnAll()
    {
        foreach (Pool<T> pool in _pools.Values)
        {
            pool.ReturnAll();
        }
    }

    private void Add(PrefabEntry entry)
    {
        if (entry == null || string.IsNullOrEmpty(entry.Id) || entry.Prefab == null)
        {
            Debug.LogError("[PoolRegistry] ID 또는 프리팹이 비어 있는 항목은 등록하지 않습니다.");
            return;
        }

        if (_pools.ContainsKey(entry.Id))
        {
            Debug.LogError($"[PoolRegistry] 이미 등록된 ID입니다: {entry.Id}");
            return;
        }

        if (!entry.Prefab.TryGetComponent(out T prefab))
        {
            Debug.LogError($"[PoolRegistry] {entry.Prefab.name} 에 {typeof(T).Name} 컴포넌트가 없습니다. (ID: {entry.Id})");
            return;
        }

        _prefabs.Add(entry.Id, prefab);
        _pools.Add(entry.Id, new Pool<T>(prefab, entry.Prewarm));
    }
}
