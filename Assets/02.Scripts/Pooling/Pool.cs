using System.Collections.Generic;
using UnityEngine;

// 프리팹 인스턴스를 미리 만들어 두고 꺼내 쓰고(Rent) 돌려받아(Return) 재사용하는 풀.
// Instantiate / Destroy 는 이 클래스 안에서만 호출한다. 풀 밖에서는 Rent / Return 만 사용한다.
// 인스턴스에 IPoolable 을 구현한 컴포넌트가 있으면 꺼낼 때 OnRent, 돌려받을 때 OnReturn 을 호출한다.
public class Pool<T> where T : Component
{
    private readonly T _prefab; // 프리팹 원본
    private readonly Transform _root; // 대기 중인 인스턴스가 모여 있는 부모

    private readonly Stack<T> _inactive = new Stack<T>(); // 꺼낼 수 있는 인스턴스
    private readonly HashSet<T> _rented = new HashSet<T>(); // 현재 밖에서 사용 중인 인스턴스 (이중 반환 검사용)

    // 인스턴스마다 IPoolable 컴포넌트를 한 번만 찾아 둔다. (Rent / Return 마다 GetComponent 를 반복하지 않도록)
    private readonly Dictionary<T, IPoolable[]> _poolables = new Dictionary<T, IPoolable[]>();

    // 이 풀이 지금까지 만든 인스턴스 수. 풀링이 잘 되면 사용량이 늘어나도 이 값은 더 커지지 않는다.
    public int CountAll { get; private set; }
    public int CountActive => _rented.Count;
    public int CountInactive => _inactive.Count;

    // 원본 프리팹, 미리 만들어 둘 개수, 인스턴스를 모아 둘 부모를 받는다.
    // root 를 넘기지 않으면 "[Pool] 프리팹이름" 오브젝트를 새로 만들어 부모로 쓴다.
    public Pool(T prefab, int prewarm, Transform root = null)
    {
        if (prefab == null)
        {
            throw new System.ArgumentNullException(nameof(prefab));
        }

        _prefab = prefab;
        _root = root != null ? root : new GameObject($"[Pool] {prefab.name}").transform;

        Prewarm(prewarm);
    }

    // count 개를 미리 만들어 대기열에 넣는다. 게임 도중 Instantiate 로 인한 끊김을 줄인다.
    public void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            _inactive.Push(CreateInstance());
        }
    }

    // 대기 중인 인스턴스를 꺼낸다. 비어 있으면 새로 만든다.
    public T Rent()
    {
        return Rent(_prefab.transform.position, _prefab.transform.rotation);
    }

    // 위치와 회전을 먼저 정한 뒤 활성화한다. (OnEnable / OnRent 에서 이전 위치를 보지 않도록)
    public T Rent(Vector3 position, Quaternion rotation)
    {
        T instance = PopInactive();

        instance.transform.SetPositionAndRotation(position, rotation);
        instance.gameObject.SetActive(true);
        _rented.Add(instance);

        foreach (IPoolable poolable in _poolables[instance])
        {
            poolable.OnRent();
        }

        return instance;
    }

    // 사용이 끝난 인스턴스를 돌려받는다. 이 풀에서 빌려 간 것이 아니거나 이미 반환된 것이면 무시한다.
    public void Return(T instance)
    {
        if (instance == null)
        {
            return;
        }

        if (!_rented.Remove(instance))
        {
            Debug.LogWarning($"[Pool] {_prefab.name}: 빌려 가지 않았거나 이미 반환된 인스턴스입니다. ({instance.name})");
            return;
        }

        // 비활성화하기 전에 상태를 초기화한다. (코루틴 정지, 이벤트 구독 해제 등)
        foreach (IPoolable poolable in _poolables[instance])
        {
            poolable.OnReturn();
        }

        instance.gameObject.SetActive(false);
        instance.transform.SetParent(_root, false);
        _inactive.Push(instance);
    }

    // 사용 중인 인스턴스를 모두 돌려받는다. (웨이브 초기화, 재시작 등에 사용)
    public void ReturnAll()
    {
        // Return 이 _rented 를 수정하므로 복사본을 돌면서 반환한다.
        var rented = new List<T>(_rented);
        foreach (T instance in rented)
        {
            Return(instance);
        }
    }

    // 대기열에서 살아 있는 인스턴스를 꺼낸다. (씬 전환 등으로 파괴된 인스턴스는 건너뛴다)
    private T PopInactive()
    {
        while (_inactive.Count > 0)
        {
            T instance = _inactive.Pop();
            if (instance != null)
            {
                return instance;
            }
        }

        return CreateInstance();
    }

    // 프리팹 인스턴스를 비활성 상태로 하나 만든다.
    private T CreateInstance()
    {
        T instance = Object.Instantiate(_prefab, _root);
        instance.gameObject.SetActive(false);

        _poolables[instance] = instance.GetComponentsInChildren<IPoolable>(true);

        // 인스턴스가 스스로 풀에 돌아올 수 있도록 반환 손잡이를 붙인다.
        if (!instance.TryGetComponent(out PooledObject handle))
        {
            handle = instance.gameObject.AddComponent<PooledObject>();
        }

        handle.Bind(() => Return(instance), () => Forget(instance));
        CountAll++;

        return instance;
    }

    // 풀을 거치지 않고 파괴된 인스턴스를 목록에서 지운다. (기존 코드가 Destroy 를 직접 호출하는 경우)
    private void Forget(T instance)
    {
        _rented.Remove(instance);
        _poolables.Remove(instance);
    }
}
