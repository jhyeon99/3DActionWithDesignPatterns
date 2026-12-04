using System.Collections.Generic;
using UnityEngine;

// ID 로 투사체 종류를 골라 풀에서 꺼내고 초기값을 넣어 준다.
// 발사하는 쪽은 PlayerBullet 같은 구체 클래스를 몰라도 ID 와 ProjectileSpawnInfo 만 넘기면 된다.
public class ProjectileFactory
{
    private readonly PoolRegistry<PlayerBullet> _pools;

    public ProjectileFactory(IEnumerable<PrefabEntry> entries)
    {
        _pools = new PoolRegistry<PlayerBullet>(entries);
    }

    public int CountAll => _pools.CountAll;
    public int CountActive => _pools.CountActive;

    // 등록되지 않은 ID 면 null 을 돌려준다.
    public GameObject Create(string projectileId, in ProjectileSpawnInfo info)
    {
        // PlayerBullet 은 자기 회전 기준(Space.Self)으로 이동하므로 회전 없이 꺼내고, 방향은 Init 으로 넘긴다.
        if (!_pools.TryRent(projectileId, info.Position, Quaternion.identity, out PlayerBullet bullet))
        {
            return null;
        }

        bullet.Init(info.Speed, info.Direction, info.LifeTime, info.Damage, info.Pierce);
        return bullet.gameObject;
    }

    // 날아가는 중인 투사체를 모두 풀로 돌려받는다.
    public void ReleaseAll()
    {
        _pools.ReturnAll();
    }
}
