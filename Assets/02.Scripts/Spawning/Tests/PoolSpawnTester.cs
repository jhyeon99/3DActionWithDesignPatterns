using UnityEngine;

// Test_Pool 씬 전용. 팩토리에 ID 만 넘겨 투사체·적을 만들고, 풀이 인스턴스를 재사용하는지 숫자로 보여 준다.
// Space: 투사체 100발 / Tab: 투사체 종류 변경 / 1~3: 적 5마리 / E: 구슬 20개 / C: 모두 풀로 반환
public class PoolSpawnTester : MonoBehaviour
{
    private const int BulletsPerVolley = 100;
    private const int EnemiesPerSpawn = 5;
    private const int ExpPerDrop = 20;
    private const float ExpDropRadius = 15f;

    [SerializeField] private ProjectileSpawner _projectileSpawner;
    [SerializeField] private EnemySpawner _enemySpawner;
    [SerializeField] private ExpSpawner _expSpawner;

    [Header("팩토리에 넘길 ID")]
    [SerializeField] private string[] _projectileIds = { "Bullet" };
    [SerializeField] private string[] _enemyIds = { "Normal", "Dash", "Debuff" };

    [Header("투사체 값")]
    [SerializeField] private float _bulletSpeed = 8f;
    [Tooltip("길게 두면 C 키로 날아가는 중인 투사체를 반환해 재사용을 확인할 수 있다.")]
    [SerializeField] private float _bulletLifeTime = 6f;
    [SerializeField] private float _bulletDamage = 10f;

    private int _projectileIndex;
    private int _bulletRequests; // 지금까지 팩토리에 요청한 투사체 수
    private int _enemyRequests; // 지금까지 팩토리에 요청한 적 수
    private int _expRequests; // 지금까지 요청한 구슬 수

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            FireVolley();
        }

        if (Input.GetKeyDown(KeyCode.Tab) && _projectileIds.Length > 0)
        {
            _projectileIndex = (_projectileIndex + 1) % _projectileIds.Length;
        }

        for (int i = 0; i < _enemyIds.Length && i < 9; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SpawnEnemies(_enemyIds[i]);
            }
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            DropExp();
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            _projectileSpawner.ClearAll();
            _enemySpawner.ClearAll();
            _expSpawner.ClearAll();
        }
    }

    // 몬스터가 쓰게 될 IExpDropper 계약으로 구슬을 흩뿌린다. 가까운 구슬은 FakePlayer 에게 빨려 들어간다.
    private void DropExp()
    {
        IExpDropper dropper = _expSpawner;
        for (int i = 0; i < ExpPerDrop; i++)
        {
            Vector2 offset = Random.insideUnitCircle * ExpDropRadius;
            dropper.Drop(transform.position + new Vector3(offset.x, 0f, offset.y), 1);
            _expRequests++;
        }
    }

    // 원 모양으로 100발을 쏜다.
    private void FireVolley()
    {
        if (_projectileIds.Length == 0)
        {
            return;
        }

        string projectileId = _projectileIds[_projectileIndex];
        for (int i = 0; i < BulletsPerVolley; i++)
        {
            float angle = Mathf.PI * 2f * i / BulletsPerVolley;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var info = new ProjectileSpawnInfo(transform.position, direction, _bulletSpeed, _bulletLifeTime, _bulletDamage, 1);

            _projectileSpawner.Spawn(projectileId, info);
            _bulletRequests++;
        }
    }

    private void SpawnEnemies(string enemyId)
    {
        if (_enemySpawner.SpawnPointCount == 0)
        {
            return;
        }

        for (int i = 0; i < EnemiesPerSpawn; i++)
        {
            _enemySpawner.Spawn(enemyId, Random.Range(0, _enemySpawner.SpawnPointCount));
            _enemyRequests++;
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10f, 10f, 460f, 360f), GUI.skin.box);

        GUILayout.Label("<b>Pool / Factory 테스트</b>");
        GUILayout.Label("Space: 투사체 100발   Tab: 투사체 종류   1~3: 적 5마리");
        GUILayout.Label("E: 구슬 20개   C: 모두 반환");
        GUILayout.Space(6f);

        string projectileId = _projectileIds.Length > 0 ? _projectileIds[_projectileIndex] : "-";
        GUILayout.Label($"현재 투사체 ID: {projectileId}");
        GUILayout.Label($"[투사체] 요청 {_bulletRequests} / 풀이 만든 수 {_projectileSpawner.CountAll} / 사용 중 {_projectileSpawner.CountActive}");
        GUILayout.Label($"[투사체] DebugStats created {DebugStats.Created[(int)StatKind.Bullet]} / destroyed {DebugStats.Destroyed[(int)StatKind.Bullet]}");
        GUILayout.Space(6f);
        GUILayout.Label($"[적] 요청 {_enemyRequests} / 풀이 만든 수 {_enemySpawner.CountAll} / 사용 중 {_enemySpawner.CountActive}");
        GUILayout.Label($"[구슬] 요청 {_expRequests} / 풀이 만든 수 {_expSpawner.CountAll} / 사용 중 {_expSpawner.CountActive}");
        GUILayout.Space(6f);
        GUILayout.Label("요청이 늘어도 '풀이 만든 수'가 그대로면 재사용되고 있는 것이다.");

        GUILayout.EndArea();
    }
}
