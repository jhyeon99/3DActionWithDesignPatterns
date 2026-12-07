using System.Collections.Generic;
using UnityEngine;

// ID 로 적 종류를 골라 풀에서 꺼낸다.
// 호출하는 쪽은 NormalMonster 같은 구체 클래스를 몰라도 ID 만 넘기면 된다.
public class EnemyFactory
{
    private readonly PoolRegistry<Transform> _pools;

    public EnemyFactory(IEnumerable<PrefabEntry> entries)
    {
        _pools = new PoolRegistry<Transform>(entries);
    }

    public int CountAll => _pools.CountAll;
    public int CountActive => _pools.CountActive;

    // 스폰 위치 계산처럼 생성 전에 프리팹 정보(콜라이더 크기 등)가 필요할 때 사용한다.
    public bool TryGetPrefab(string enemyId, out GameObject prefab)
    {
        if (_pools.TryGetPrefab(enemyId, out Transform prefabTransform))
        {
            prefab = prefabTransform.gameObject;
            return true;
        }

        prefab = null;
        return false;
    }

    // 등록되지 않은 ID 면 null 을 돌려준다.
    public GameObject Create(string enemyId, Vector3 position, Quaternion rotation)
    {
        if (!_pools.TryRent(enemyId, position, rotation, out Transform enemy))
        {
            return null;
        }

        return enemy.gameObject;
    }

    // 살아 있는 적을 모두 풀로 돌려받는다.
    public void ReleaseAll()
    {
        _pools.ReturnAll();
    }
}
