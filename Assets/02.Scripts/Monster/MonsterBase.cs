using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 몬스터 공통 부모 클래스 (Template Method + State 패턴)
/// Update / OnCollisionStay 의 처리 순서는 부모가 고정하고,
/// 몬스터마다 달라지는 시작 상태(GetInitialState)와 Attack 단계만 자식 클래스에서 구현한다.
/// 이동/행동은 각 자식이 정의한 IMonsterState 가 Tick 에서 수행한다.
///
/// 생성 경로가 두 가지라서 출현 초기화(ResetForSpawn)를 한곳에 모았다.
/// - 풀(EnemyFactory): Instantiate 후 비활성 대기 -> 꺼낼 때마다 OnRent -> 처음 한 번은 Start 도 불린다.
/// - 직접 Instantiate(GameManager): Start 한 번.
/// Start 는 재사용 시 다시 불리지 않으므로, 체력/시작 상태 초기화를 Start 에만 두면 안 된다.
/// </summary>
public abstract class MonsterBase : MonoBehaviour, IDamageable, IPoolable
{
    private const int MinExpDropCount = 1;
    private const int MaxExpDropCount = 4;

    [Header("수치 원본 (연결하면 아래 수치를 이 에셋 값으로 덮어쓴다)")]
    [Tooltip("적 종류별 수치(Type Object). 비워 두면 아래 인스펙터 값을 그대로 쓴다.")]
    [SerializeField] private EnemyDefinition _definition;

    [Header("기본 수치 (Definition 이 없을 때만 사용)")]
    // 자식 클래스에서 사용하는 필드
    [SerializeField] protected float _attackDamage = 20f;
    protected Vector3 _direction;

    [SerializeField] private float _moveSpeed = 1.5f;
    [SerializeField] private float _maxHealth = 100f;
    [SerializeField] private float _attackInterval = 0.5f;
    [SerializeField] private GameObject _expPrefab;
    [Min(0f)]
    [SerializeField] private float _scoreValue = 10f; // 처치 시 EnemyKilledEvent 로 전달하는 점수

    private string _enemyId; // 처치 이벤트에 실어 보내는 적 종류 ID (Definition 의 Id, 없으면 클래스 이름)
    private float _health;
    private Transform _target;
    private Player _targetPlayer; // 타깃의 Player 컴포넌트 (타깃을 찾을 때 함께 캐싱)
    private Slider _healthBar;
    private float _lastAttackTime = float.NegativeInfinity;
    private bool _isDead;
    private bool _isSpawned; // 이번 출현에 대해 ResetForSpawn 을 이미 했는지 (풀 첫 대여 시 OnRent 와 Start 중복 방지)
    private Rigidbody _rigidbody;

    // 풀용 IExpDropper 가 등록되지 않은 씬에서 쓰는 기본 드랍 (처음 필요할 때 한 번 만든다)
    private IExpDropper _fallbackExpDropper;

    // 이번 출현에서 등록한 적 목록. 해제할 때 같은 목록에서 빼도록 참조를 들고 있는다.
    // (GameBootstrap 파괴로 ServiceLocator 가 비워진 뒤에도 해제할 수 있도록)
    private IEnemyRegistry _registry;

    private IMonsterState _currentState;
    private bool _isChangingState;

    // 기본 추적 이동 계산 (Awake 에서 한 번 만들고 재사용). 다른 이동 전략은 각 자식 몬스터가 가진다.
    private IMovementStrategy _movementStrategy;

    protected virtual void Awake()
    {
        // 수치는 다른 초기화보다 먼저 정한다. (체력바 초기값, 자식 Awake 가 MoveSpeed 등을 읽을 수 있도록)
        _enemyId = GetType().Name;
        if (_definition != null)
        {
            ApplySpec(_definition.ToSpec());
        }

        _movementStrategy = CreateMovementStrategy();
        _rigidbody = GetComponent<Rigidbody>();

        _health = _maxHealth;
        _healthBar = GetComponentInChildren<Slider>();

        // 체력바 위치 조정 (자식 오브젝트라 이후에는 몬스터와 함께 움직인다)
        if (_healthBar != null)
        {
            _healthBar.transform.position = transform.position + Vector3.up * 1.5f;
            _healthBar.value = _health / _maxHealth;
        }
    }

    // 직접 Instantiate 된 경우의 출현 초기화. 풀에서 꺼낸 경우는 OnRent 에서 이미 했으므로 건너뛴다.
    private void Start()
    {
        if (!_isSpawned)
        {
            ResetForSpawn();
        }
    }

    // ===== IPoolable =====
    // 풀에서 꺼내져 활성화된 직후 (위치/회전은 이미 정해진 상태)
    public void OnRent()
    {
        ResetForSpawn();
    }

    // 풀로 돌아가 비활성화되기 직전. 진행 중인 상태를 끝내고 물리 속도를 비운다.
    public void OnReturn()
    {
        ExitCurrentState();
        ClearVelocity();

        _target = null;
        _targetPlayer = null;
        HasTarget = false;
        _isSpawned = false;
    }

    // 풀 반환(SetActive(false)), Destroy, 씬 전환 모두 여기를 지나므로 적 목록 해제는 여기서 한다.
    private void OnDisable()
    {
        UnregisterFromRegistry();
    }

    private void Update()
    {
        if (_isDead) return;

        if (_health <= 0)
        {
            Die();
            return;
        }

        UpdateHealthBar();

        // 플레이어가 없으면 기본적으로 이동하지 않는다.
        // 단, 이미 시작한 동작을 저장된 목표로 끝내야 하는 상태는 타깃 없이도 Tick 한다.
        HasTarget = _target != null || FindTarget();
        if (HasTarget)
        {
            _direction = _target.position - transform.position;
        }
        else if (!CanTickWithoutTarget)
        {
            return;
        }

        _currentState?.Tick();
    }

    private void OnCollisionStay(Collision collision)
    {
        if (_isDead) return;
        if (!collision.gameObject.CompareTag("Player")) return;
        if (Time.time - _lastAttackTime < _attackInterval) return;

        if (collision.gameObject.TryGetComponent(out Player player))
        {
            Attack(player);
            _lastAttackTime = Time.time;
        }
    }

    // ===== 자식 클래스가 구현해야 하는 단계 =====
    protected abstract void Attack(Player player);

    // 몬스터의 시작 상태
    protected abstract IMonsterState GetInitialState();

    // 추적 이동 전략 (기본: 직선 추적). 다른 추적 방식이 필요한 몬스터는 재정의한다.
    // Awake 시작 시 한 번 호출되므로 자식의 Awake 에서 만든 값에 의존하지 않아야 한다.
    protected virtual IMovementStrategy CreateMovementStrategy()
    {
        return new DirectChaseMovementStrategy();
    }

    // 출현할 때마다(첫 생성, 풀 재사용 모두) 시작 상태로 들어가기 직전에 호출된다.
    // 자식이 상태 밖에 들고 있는 값(도망 여부, 쿨다운 등)을 처음 값으로 되돌린다.
    protected virtual void OnSpawned() { }

    // 현재 상태 / 타깃 소실 시에도 Tick 해야 하는지 (기본: 타깃이 없으면 Tick 하지 않음)
    protected IMonsterState CurrentState => _currentState;
    protected virtual bool CanTickWithoutTarget => false;

    // 이번 프레임에 유효한 타깃이 있는지 (없으면 _direction 은 마지막 값이므로 신뢰하지 않는다)
    protected bool HasTarget { get; private set; }

    // 출현해서 아직 죽지 않은 상태인지 (LegacyEnemyRegistry 처럼 목록 없이 살아 있는 적을 고를 때 사용)
    public bool IsAlive => _isSpawned && !_isDead;

    // 캐싱된 타깃의 Player 컴포넌트 (읽기 전용). 타깃이 없거나 Player 컴포넌트가 없으면 null.
    // 타깃을 새로 찾을 때만 갱신되므로 매 프레임 GetComponent 를 하지 않는다.
    protected Player TargetPlayer => _targetPlayer;

    // 기본 이동 속도 / 현재 체력 비율(0~1). 상태가 이동 속도 배율이나 도망 조건을 정할 때 사용한다.
    protected float MoveSpeed => _moveSpeed;
    protected float HealthRatio => _maxHealth > 0f ? _health / _maxHealth : 0f;

    // ===== 상태 전환 =====
    // 순서: 기존 상태 Exit -> 현재 상태 교체 -> 새 상태 Enter
    // 호출한 상태의 Tick 은 호출 직후 return 해야 한다 (전환 후 이전 상태가 행동을 이어가지 않도록).
    protected void ChangeState(IMonsterState next)
    {
        if (next == null || next == _currentState) return;

        if (_isChangingState)
        {
            Debug.LogWarning($"{name}: Enter/Exit 중 ChangeState 호출은 무시됩니다.");
            return;
        }

        _isChangingState = true;
        try
        {
            _currentState?.Exit();
            _currentState = next;
            _currentState.Enter();
        }
        finally
        {
            _isChangingState = false;
        }
    }

    // 현재 상태를 Exit 하고 비운다. (풀 반환 시 다음 출현에서 시작 상태로 다시 Enter 하도록)
    private void ExitCurrentState()
    {
        if (_currentState == null) return;

        _isChangingState = true;
        try
        {
            _currentState.Exit();
        }
        finally
        {
            _currentState = null;
            _isChangingState = false;
        }
    }

    // ===== 공통 처리 =====
    // IDamageable. 이미 죽은(처치 처리 대기/풀 반환 전) 몬스터는 피해를 받지 않는다.
    public void TakeDamage(float damage)
    {
        if (_isDead) return;

        _health -= damage;
    }

    // 수치 묶음(EnemySpec)을 적용한다. Definition 에셋 원본이 아니라 복사본을 받으므로 원본은 바뀌지 않는다.
    // Awake 에서 Definition 으로 한 번 부르고, 생성하는 쪽(Factory 등)이 다른 Spec 을 넣고 싶을 때도 쓸 수 있다.
    // 체력은 다음 출현 초기화(ResetForSpawn) 때 새 최대 체력으로 채워진다.
    public void ApplySpec(EnemySpec spec)
    {
        if (!string.IsNullOrEmpty(spec.Id))
        {
            _enemyId = spec.Id;
        }

        _maxHealth = Mathf.Max(1f, spec.MaxHealth);
        _moveSpeed = Mathf.Max(0f, spec.MoveSpeed);
        _attackDamage = Mathf.Max(0f, spec.AttackDamage);
        _attackInterval = Mathf.Max(0.01f, spec.AttackInterval);
        _scoreValue = Mathf.Max(0f, spec.ScoreValue);
    }

    // 출현 초기화: 체력, 공격 간격, 타깃, 자식 값, 시작 상태
    private void ResetForSpawn()
    {
        _isSpawned = true;
        _isDead = false;
        _health = _maxHealth;
        _lastAttackTime = float.NegativeInfinity;
        ClearVelocity();

        if (_healthBar != null)
        {
            _healthBar.value = 1f;
        }

        HasTarget = FindTarget();
        if (HasTarget)
        {
            _direction = _target.position - transform.position;
        }

        ExitCurrentState();
        OnSpawned();
        ChangeState(GetInitialState());

        RegisterToRegistry();
    }

    // 살아 있는 적 목록에 등록한다. 서비스가 없는 씬에서는 생략한다. (그때 쓰는 쪽은 LegacyEnemyRegistry 로 찾는다)
    // Start/OnRent 에서 부르므로 GameManager.Awake 의 기본 서비스 등록이 끝난 뒤다.
    private void RegisterToRegistry()
    {
        if (_registry != null) return;
        if (!ServiceLocator.TryGet(out IEnemyRegistry registry)) return;

        _registry = registry;
        _registry.Register(transform);
    }

    private void UnregisterFromRegistry()
    {
        if (_registry == null) return;

        _registry.Unregister(transform);
        _registry = null;
    }

    private void ClearVelocity()
    {
        if (_rigidbody == null || _rigidbody.isKinematic) return;

        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
    }

    // Player 태그 오브젝트와 그 Player 컴포넌트를 찾아 캐싱, 찾으면 true
    private bool FindTarget()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        _target = player != null ? player.transform : null;
        _targetPlayer = player != null ? player.GetComponent<Player>() : null;
        return _target != null;
    }

    private void UpdateHealthBar()
    {
        if (_healthBar == null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            _healthBar.transform.forward = mainCamera.transform.forward;
        }

        _healthBar.value = _health / _maxHealth;
    }

    // 체력이 0 이하가 된 Update 에서 한 번만 호출된다. (게임 재시작 정리처럼 Destroy / 풀 일괄 반환으로 치우는 경우는 처치가 아니므로 발행하지 않는다)
    // 순서: 사망 표시 -> 처치 이벤트 -> 경험치 드랍 -> 풀 반환(풀 밖에서 만든 경우 파괴)
    private void Die()
    {
        _isDead = true;
        // 풀 밖에서 만든 적은 Destroy 가 프레임 끝에 처리되므로, 그 사이 조준 대상이 되지 않도록 바로 뺀다.
        UnregisterFromRegistry();

        PublishKilledEvent();
        DropExp();

        PooledObject.ReleaseOrDestroy(gameObject);
    }

    // 경험치 구슬 생성은 IExpDropper 에 맡긴다. (ExpSpawner 가 등록돼 있으면 풀 사용, 없으면 기존처럼 Instantiate)
    private void DropExp()
    {
        int count = Random.Range(MinExpDropCount, MaxExpDropCount + 1);
        GetExpDropper()?.Drop(transform.position, count);
    }

    private IExpDropper GetExpDropper()
    {
        if (ServiceLocator.TryGet(out IExpDropper dropper))
        {
            return dropper;
        }

        if (_expPrefab == null)
        {
            Debug.LogWarning($"{name}: IExpDropper 가 등록되지 않았고 Exp 프리팹도 연결되지 않았습니다.");
            return null;
        }

        return _fallbackExpDropper ??= new LegacyExpDropper(_expPrefab);
    }

    // 처치 이벤트 발행. 이벤트 버스가 없는 씬(GameManager/GameBootstrap 없음)에서는 생략한다.
    // MonsterName 에는 적 종류 ID(EnemySpec.Id, 예: "Normal")를 넣는다. Definition 이 없으면 클래스 이름.
    // (EnemyKilledEvent 필드 이름 변경은 Contracts 담당과 맞춘 뒤 한다)
    private void PublishKilledEvent()
    {
        if (!ServiceLocator.TryGet(out IGameEventBus bus)) return;

        bus.Publish(new EnemyKilledEvent(_enemyId, _scoreValue, transform.position));
    }

    // 자식 클래스에서 공용으로 사용하는 플레이어 추적 이동. 계산은 기본 추적 전략에 위임한다.
    protected void MoveTowardTarget()
    {
        Move(_movementStrategy);
    }

    // 타깃 방향(_direction)과 기본 이동 속도로 전략을 실행한다 (배회/도망/거리 유지/횡이동 등).
    protected void Move(IMovementStrategy strategy)
    {
        Move(strategy, _direction, _moveSpeed);
    }

    // 기준 방향과 속도를 직접 지정해 전략을 실행한다 (돌진: 도착 위치까지의 방향 + 돌진 속도).
    protected void Move(IMovementStrategy strategy, Vector3 direction, float speed)
    {
        strategy.Move(transform, direction, speed, Time.deltaTime);
    }

    [ContextMenu("TakeDamage")]
    private void TestTakeDamage()
    {
        TakeDamage(10);
    }
}