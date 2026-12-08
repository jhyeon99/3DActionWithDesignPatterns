using System.Collections.Generic;
using UnityEngine;

// IEnemyRegistry 의 Legacy 구현. 등록 목록 없이 읽을 때마다 FindObjectsByType<MonsterBase> 로 찾는다.
// 서비스가 등록되지 않은 씬(GameBootstrap/GameManager 없음)에서 쓰는 쪽이 대신 사용하는 용도다.
// 기존 코드와 같은 방식이라 느리므로, 서비스가 있으면 EnemyRegistry 를 쓴다.
public sealed class LegacyEnemyRegistry : IEnemyRegistry
{
    private readonly List<Transform> _buffer = new List<Transform>();

    public int Count => Enemies.Count;

    // 읽을 때마다 다시 찾는다. 돌려준 목록은 다음 호출 때 덮어쓰인다.
    public IReadOnlyList<Transform> Enemies
    {
        get
        {
            _buffer.Clear();
            foreach (MonsterBase monster in Object.FindObjectsByType<MonsterBase>(FindObjectsSortMode.None))
            {
                if (monster.IsAlive)
                {
                    _buffer.Add(monster.transform);
                }
            }

            return _buffer;
        }
    }

    // 매번 검색하므로 등록/해제는 할 일이 없다.
    public void Register(Transform enemy)
    {
    }

    public void Unregister(Transform enemy)
    {
    }
}
