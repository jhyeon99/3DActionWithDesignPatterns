using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 몬스터 공통 부모 클래스 (Template Method + State 패턴)
/// Update / OnCollisionStay 의 처리 순서는 부모가 고정하고,
/// 몬스터마다 달라지는 시작 상태(GetInitialState)와 Attack 단계만 자식 클래스에서 구현한다.
/// 이동/행동은 각 자식이 정의한 IMonsterState 가 Tick 에서 수행한다.
/// </summary>
public abstract class MonsterBase : MonoBehaviour
{
    // 자식 클래스에서 사용하는 필드
    [SerializeField] protected float _attackDamage = 20f;
    protected Vector3 _direction;

    [SerializeField] private float _moveSpeed = 1.5f;
    [SerializeField] private float _maxHealth = 100f;
    [SerializeField] private float _attackInterval = 0.5f;
    [SerializeField] private GameObject _expPrefab;
    [Min(0f)]
    [SerializeField] private float _scoreValue = 10f; // 처치 시 EnemyKilledEvent 로 전달하는 점수

    private float _health;
    private Transform _target;
    private Player _targetPlayer; // 타깃의 Player 컴포넌트 (타깃을 찾을 때 함께 캐싱)
    private Slider _healthBar;
    private float _lastAttackTime = float.NegativeInfinity;

    private IMonsterState _currentState;
    private bool _isChangingState;

    // 기본 추적 이동 계산 (Awake 에서 한 번 만들고 재사용). 다른 이동 전략은 각 자식 몬스터가 가진다.
    private IMovementStrategy _movementStrategy;

    protected virtual void Awake()
    {
        _movementStrategy = CreateMovementStrategy();

        _health = _maxHealth;
        _healthBar = GetComponentInChildren<Slider>();

        // 체력바 위치 조정
        _healthBar.transform.position = transform.position + Vector3.up * 1.5f;
        _healthBar.value = _health / _maxHealth;
    }

    private void Start()
    {
        FindTarget();

        ChangeState(GetInitialState());
    }

    private void Update()
    {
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

    // 현재 상태 / 타깃 소실 시에도 Tick 해야 하는지 (기본: 타깃이 없으면 Tick 하지 않음)
    protected IMonsterState CurrentState => _currentState;
    protected virtual bool CanTickWithoutTarget => false;

    // 이번 프레임에 유효한 타깃이 있는지 (없으면 _direction 은 마지막 값이므로 신뢰하지 않는다)
    protected bool HasTarget { get; private set; }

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

    // ===== 공통 처리 =====
    public void TakeDamage(float damage)
    {
        _health -= damage;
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
        _healthBar.transform.forward = Camera.main.transform.forward;
        _healthBar.value = _health / _maxHealth;
    }

    // 체력이 0 이하가 된 Update 에서 한 번만 호출된다. (게임 재시작 정리처럼 Destroy 로 바로 지우는 경우는 처치가 아니므로 발행하지 않는다)
    private void Die()
    {
        PublishKilledEvent();

        if (_expPrefab != null)
        {
            int random = Random.Range(1, 5);

            for (int i = 0; i < random; i++)
            {
                Instantiate(_expPrefab, transform.position, transform.rotation);
            }
        }
        else
        {
            Debug.LogWarning($"{name}: Exp 프리팹이 연결되지 않았습니다.");
        }

        Destroy(gameObject);
    }

    // 처치 이벤트 발행. 이벤트 버스가 없는 씬(GameManager/GameBootstrap 없음)에서는 생략한다.
    // MonsterName 은 프리팹 복제 이름("(Clone)") 대신 몬스터 종류(클래스 이름)를 쓴다.
    private void PublishKilledEvent()
    {
        if (!ServiceLocator.TryGet(out IGameEventBus bus)) return;

        bus.Publish(new EnemyKilledEvent(GetType().Name, _scoreValue, transform.position));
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