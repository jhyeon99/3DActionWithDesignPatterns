using UnityEngine;

// 역할 : 자동 발사의 조준 방식(Strategy 패턴). PlayerFire는 방향만 받아서 쏜다.
public interface ITargetingStrategy
{
    // shooter 위치에서 쏠 수평 방향(정규화된 벡터)을 돌려준다.
    Vector3 GetDirection(Transform shooter);
}

// 가장 가까운 몬스터를 조준한다. 몬스터가 없으면 정면으로 쏜다.
public sealed class NearestEnemyTargeting : ITargetingStrategy
{
    public Vector3 GetDirection(Transform shooter)
    {
        float minDistance = float.MaxValue;
        Vector3 targetPosition = Vector3.zero;

        FindClosest(Object.FindObjectsByType<NormalMonster>(FindObjectsSortMode.None), shooter, ref minDistance, ref targetPosition);
        FindClosest(Object.FindObjectsByType<DashMonster>(FindObjectsSortMode.None), shooter, ref minDistance, ref targetPosition);
        FindClosest(Object.FindObjectsByType<DebuffMonster>(FindObjectsSortMode.None), shooter, ref minDistance, ref targetPosition);

        Vector3 direction = minDistance == float.MaxValue ? shooter.forward : targetPosition - shooter.position;
        direction.y = 0f;
        return direction.normalized;
    }

    // monsters 중 minDistance 보다 가까운 몬스터가 있으면 거리와 위치를 갱신한다. (y축은 무시)
    private static void FindClosest<T>(T[] monsters, Transform shooter, ref float minDistance, ref Vector3 targetPosition)
        where T : Component
    {
        foreach (T monster in monsters)
        {
            Vector3 offset = monster.transform.position - shooter.position;
            float distance = Mathf.Sqrt(offset.x * offset.x + offset.z * offset.z);
            if (distance < minDistance)
            {
                minDistance = distance;
                targetPosition = monster.transform.position;
            }
        }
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
