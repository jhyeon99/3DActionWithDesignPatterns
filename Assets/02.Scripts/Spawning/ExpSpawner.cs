using UnityEngine;

// IExpDropper 구현. 씬에서 ExpFactory 를 만들어 들고 있고, 몬스터의 드랍 요청을 풀로 처리한다.
// 서비스 등록은 GameBootstrap 에서 한다. (ServiceLocator 규칙)
public class ExpSpawner : MonoBehaviour, IExpDropper
{
    [Header("경험치 구슬 종류")]
    [SerializeField] private PrefabEntry[] _expOrbs;

    [Tooltip("Drop(position, count) 로 요청했을 때 떨어뜨릴 구슬 ID")]
    [SerializeField] private string _defaultExpId = "Exp";

    private ExpFactory _factory;

    public int CountAll => _factory.CountAll;
    public int CountActive => _factory.CountActive;

    private void Awake()
    {
        _factory = new ExpFactory(_expOrbs);
    }

    public void Drop(Vector3 position, int count)
    {
        Drop(_defaultExpId, position, count);
    }

    // 기본 구슬이 아닌 다른 종류를 떨어뜨릴 때 사용한다.
    public void Drop(string expId, Vector3 position, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (_factory.Create(expId, position) == null)
            {
                return;
            }
        }
    }

    public void ClearAll()
    {
        _factory.ReleaseAll();
    }
}
