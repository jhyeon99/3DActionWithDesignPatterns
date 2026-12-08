using UnityEngine;

// 역할 : 자동 발사의 조준 방식(Strategy 패턴). PlayerFire는 방향만 받아서 쏜다.
public interface ITargetingStrategy
{
    // shooter 위치에서 쏠 수평 방향(정규화된 벡터)을 돌려준다.
    Vector3 GetDirection(Transform shooter);
}

// 가장 가까운 몬스터를 조준한다. 몬스터가 없으면 정면으로 쏜다.
// 몬스터 종류를 몰라도 되도록 살아 있는 적 목록(IEnemyRegistry)에서 찾는다. (수평 거리 기준, y축 무시)
public sealed class NearestEnemyTargeting : ITargetingStrategy
{
    // 서비스가 등록되지 않은 씬에서 쓰는 대체 목록 (처음 필요할 때 한 번 만든다)
    private IEnemyRegistry _fallbackRegistry;

    public Vector3 GetDirection(Transform shooter)
    {
        Vector3 direction = GetRegistry().TryGetNearest(shooter.position, out Transform enemy)
            ? enemy.position - shooter.position
            : shooter.forward;
        direction.y = 0f;
        return direction.normalized;
    }

    private IEnemyRegistry GetRegistry()
    {
        if (ServiceLocator.TryGet(out IEnemyRegistry registry))
        {
            return registry;
        }

        return _fallbackRegistry ??= new LegacyEnemyRegistry();
    }
}

// 플레이어가 보는 정면으로만 쏜다.
public sealed class ForwardTargeting : ITargetingStrategy
{
    public Vector3 GetDirection(Transform shooter)
    {
        Vector3 direction = shooter.forward;
        direction.y = 0f;
        return direction.normalized;
    }
}
