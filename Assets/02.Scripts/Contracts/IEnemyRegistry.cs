using System.Collections.Generic;
using UnityEngine;

// 살아 있는 적 목록 계약. 장준혁(Monster)이 만들었다.
// 적은 출현할 때 Register, 사라질 때(처치/풀 반환/파괴) Unregister 한다.
// 쓰는 쪽(플레이어 조준, 일괄 정리 등)은 FindObjectsByType<NormalMonster/DashMonster/...> 대신 이 목록만 읽는다.
// 구현: EnemyRegistry(등록 목록, GameBootstrap 이 등록), LegacyEnemyRegistry(FindObjectsByType 로 매번 검색)
public interface IEnemyRegistry
{
    // 지금 살아 있는 적 수
    int Count { get; }

    // 지금 살아 있는 적의 Transform 목록 (읽기 전용).
    // 순회 중에 적이 죽거나 풀로 돌아가면 목록이 바뀌므로, 순회하면서 적을 제거할 때는 복사본을 돌아야 한다.
    IReadOnlyList<Transform> Enemies { get; }

    // 적이 출현할 때 호출한다. 이미 등록된 적이면 무시한다.
    void Register(Transform enemy);

    // 적이 사라질 때 호출한다. 등록되지 않은 적이면 무시한다.
    void Unregister(Transform enemy);
}

public static class EnemyRegistryExtensions
{
    // position 에서 수평 거리(y 무시)로 가장 가까운 적을 찾는다. 적이 없으면 false.
    public static bool TryGetNearest(this IEnemyRegistry registry, Vector3 position, out Transform nearest)
    {
        nearest = null;
        if (registry == null)
        {
            return false;
        }

        float minSqrDistance = float.MaxValue;
        IReadOnlyList<Transform> enemies = registry.Enemies;
        for (int i = 0; i < enemies.Count; i++)
        {
            Transform enemy = enemies[i];
            if (enemy == null)
            {
                continue;
            }

            Vector3 offset = enemy.position - position;
            float sqrDistance = offset.x * offset.x + offset.z * offset.z;
            if (sqrDistance < minSqrDistance)
            {
                minSqrDistance = sqrDistance;
                nearest = enemy;
            }
        }

        return nearest != null;
    }
}
