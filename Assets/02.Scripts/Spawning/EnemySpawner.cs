using UnityEngine;

// IEnemySpawner 구현. 스폰 포인트와 위치 계산은 여기서 하고, 적을 만드는 일은 EnemyFactory 에 맡긴다.
// 서비스 등록은 GameBootstrap 에서 한다. (ServiceLocator 규칙)
public class EnemySpawner : MonoBehaviour, IEnemySpawner
{
    [Header("적 종류 (monsterIndex 는 이 목록의 순서)")]
    [SerializeField] private PrefabEntry[] _enemies;

    [Header("스폰 포인트")]
    [SerializeField] private Transform[] _spawnPoints;

    [Header("스폰 위치 보정")]
    [SerializeField] private SpawnPositionFinder _positionFinder = new SpawnPositionFinder();

    private EnemyFactory _factory;

    public int EnemyKindCount => _enemies == null ? 0 : _enemies.Length;
    public int SpawnPointCount => _spawnPoints == null ? 0 : _spawnPoints.Length;
    public int CountAll => _factory.CountAll;
    public int CountActive => _factory.CountActive;

    private void Awake()
    {
        _factory = new EnemyFactory(_enemies);
    }

    // monsterIndex 번째로 등록된 적을 pointIndex 스폰 포인트 주변에 만든다. 만들지 못하면 null 을 돌려준다.
    public GameObject Spawn(int monsterIndex, int pointIndex)
    {
        if (monsterIndex < 0 || monsterIndex >= EnemyKindCount || _enemies[monsterIndex] == null)
        {
            return null;
        }

        return Spawn(_enemies[monsterIndex].Id, pointIndex);
    }

    // enemyId 로 등록된 적을 pointIndex 스폰 포인트 주변에 만든다. 만들지 못하면 null 을 돌려준다.
    public GameObject Spawn(string enemyId, int pointIndex)
    {
        if (pointIndex < 0 || pointIndex >= SpawnPointCount || _spawnPoints[pointIndex] == null)
        {
            return null;
        }

        if (!_factory.TryGetPrefab(enemyId, out GameObject prefab))
        {
            Debug.LogError($"[EnemySpawner] 등록되지 않은 적 ID입니다: {enemyId}");
            return null;
        }

        Vector3 position = _positionFinder.Find(prefab, _spawnPoints, pointIndex);
        return _factory.Create(enemyId, position, _spawnPoints[pointIndex].rotation);
    }

    public void ClearAll()
    {
        _factory.ReleaseAll();
    }
}
