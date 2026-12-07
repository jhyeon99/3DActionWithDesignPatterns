using System.Collections.Generic;
using UnityEngine;

// ID 로 경험치 구슬 종류를 골라 풀에서 꺼낸다.
// 호출하는 쪽은 Exp 같은 구체 클래스를 몰라도 ID 만 넘기면 된다.
public class ExpFactory
{
    private readonly PoolRegistry<Exp> _pools;

    public ExpFactory(IEnumerable<PrefabEntry> entries)
    {
        _pools = new PoolRegistry<Exp>(entries);
    }

    public int CountAll => _pools.CountAll;
    public int CountActive => _pools.CountActive;

    // 등록되지 않은 ID 면 null 을 돌려준다.
    public GameObject Create(string expId, Vector3 position)
    {
        if (!_pools.TryRent(expId, position, Quaternion.identity, out Exp exp))
        {
            return null;
        }

        return exp.gameObject;
    }

    // 바닥에 남아 있는 구슬을 모두 풀로 돌려받는다.
    public void ReleaseAll()
    {
        _pools.ReturnAll();
    }
}
