using UnityEngine;

// 씬에서 ProjectileFactory 를 만들어 들고 있는 연결 지점. 투사체 종류는 인스펙터 목록으로 등록한다.
public class ProjectileSpawner : MonoBehaviour
{
    [Header("투사체 종류")]
    [SerializeField] private PrefabEntry[] _projectiles;

    private ProjectileFactory _factory;

    public int CountAll => _factory.CountAll;
    public int CountActive => _factory.CountActive;

    private void Awake()
    {
        _factory = new ProjectileFactory(_projectiles);
    }

    // 등록되지 않은 ID 면 null 을 돌려준다.
    public GameObject Spawn(string projectileId, in ProjectileSpawnInfo info)
    {
        return _factory.Create(projectileId, info);
    }

    public void ClearAll()
    {
        _factory.ReleaseAll();
    }
}
