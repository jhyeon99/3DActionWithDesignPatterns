using System.Collections.Generic;
using UnityEngine;

// IEnemyRegistry 기본 구현. 적이 스스로 등록/해제한 목록을 들고 있어 검색 비용이 없다.
// 등록/해제는 O(1) (해제 시 마지막 원소와 자리를 바꾸므로 순서는 보장하지 않는다).
public sealed class EnemyRegistry : IEnemyRegistry
{
    private readonly List<Transform> _enemies = new List<Transform>();
    private readonly Dictionary<Transform, int> _indices = new Dictionary<Transform, int>();

    public int Count
    {
        get
        {
            RemoveDestroyed();
            return _enemies.Count;
        }
    }

    public IReadOnlyList<Transform> Enemies
    {
        get
        {
            RemoveDestroyed();
            return _enemies;
        }
    }

    public void Register(Transform enemy)
    {
        if (enemy == null || _indices.ContainsKey(enemy))
        {
            return;
        }

        _indices[enemy] = _enemies.Count;
        _enemies.Add(enemy);
    }

    public void Unregister(Transform enemy)
    {
        // 파괴된 오브젝트도 키로는 찾을 수 있으므로 null 비교 전에 사전에서 찾는다.
        if (ReferenceEquals(enemy, null) || !_indices.TryGetValue(enemy, out int index))
        {
            return;
        }

        RemoveAt(index);
    }

    private void RemoveAt(int index)
    {
        int lastIndex = _enemies.Count - 1;
        Transform removed = _enemies[index];
        Transform last = _enemies[lastIndex];

        _enemies[index] = last;
        _indices[last] = index;

        _enemies.RemoveAt(lastIndex);
        _indices.Remove(removed);
    }

    // 해제하지 못하고 파괴된 적(씬 전환 등)이 목록에 남지 않도록 정리한다.
    private void RemoveDestroyed()
    {
        for (int i = _enemies.Count - 1; i >= 0; i--)
        {
            if (_enemies[i] == null)
            {
                RemoveAt(i);
            }
        }
    }
}
