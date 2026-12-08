using UnityEngine;

// 상태 흐름: Wander <-> Chase -> Flee(체력이 낮아지면 1회) -> Chase
// 타깃이 없거나 감지 범위 밖이면 Wander 로 돌아간다.
public class NormalMonster : MonsterBase
{
    [Header("배회 / 감지")]
    [Min(0f)]
    [SerializeField] private float _detectRange = 35f; // 이 거리 안에 들어오면 추적 시작 (기본값은 스폰 거리보다 크게)
    [Min(0f)]
    [SerializeField] private float _loseRange = 40f; // 이 거리보다 멀어지면 배회로 복귀 (감지 범위보다 커야 경계에서 떨지 않음)
    [Min(0f)]
    [SerializeField] private float _wanderRadius = 5f;
    [Range(0f, 1f)]
    [SerializeField] private float _wanderSpeedMultiplier = 0.5f;

    [Header("도망")]
    [Range(0f, 1f)]
    [SerializeField] private float _fleeHealthRatio = 0.3f; // 체력 비율이 이 값 이하가 되면 도망
    [Min(0f)]
    [SerializeField] private float _fleeDuration = 2f;
    [Min(0f)]
    [SerializeField] private float _fleeSpeedMultiplier = 1.5f;

    private bool _hasFled; // 도망은 한 번만 (체력이 낮은 채로 계속 도망치지 않도록)

    private WanderMovementStrategy _wanderStrategy;
    private IMovementStrategy _fleeStrategy;

    private IMonsterState _wanderState;
    private IMonsterState _chaseState;
    private IMonsterState _fleeState;

    protected override void Awake()
    {
        base.Awake();

        _wanderStrategy = new WanderMovementStrategy(_wanderRadius, 1f, 3f);
        _fleeStrategy = new FleeMovementStrategy();

        _wanderState = new WanderState(this);
        _chaseState = new ChaseState(this);
        _fleeState = new FleeState(this);
    }

    protected override IMonsterState GetInitialState()
    {
        return _wanderState;
    }

    // 모든 상태가 타깃 소실을 직접 처리한다 (Chase/Flee -> Wander, Wander 는 타깃 없이 동작).
    protected override bool CanTickWithoutTarget => true;

    protected override void Attack(Player player)
    {
        Debug.Log(player.name);
        player.TakeDamage(_attackDamage);
    }

    // 풀에서 다시 꺼냈을 때 이전 출현에서 도망친 기록이 남지 않도록 한다.
    protected override void OnSpawned()
    {
        _hasFled = false;
    }

    private void OnValidate()
    {
        _loseRange = Mathf.Max(_loseRange, _detectRange);
    }

    private float TargetDistance => _direction.magnitude;

    // 현재 위치 주변을 배회, 타깃이 감지 범위에 들어오면 Chase 로 전환
    private class WanderState : IMonsterState
    {
        private readonly NormalMonster _owner;

        public WanderState(NormalMonster owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _owner._wanderStrategy.SetHome(_owner.transform.position);
        }

        public void Tick()
        {
            if (_owner.HasTarget && _owner.TargetDistance <= _owner._detectRange)
            {
                _owner.ChangeState(_owner._chaseState);
                return;
            }

            _owner.Move(_owner._wanderStrategy, _owner._direction, _owner.MoveSpeed * _owner._wanderSpeedMultiplier);
        }

        public void Exit() { }
    }

    // 플레이어 방향으로 이동. 타깃을 놓치면 Wander, 체력이 낮아지면 Flee 로 전환
    private class ChaseState : IMonsterState
    {
        private readonly NormalMonster _owner;

        public ChaseState(NormalMonster owner)
        {
            _owner = owner;
        }

        public void Enter() { }

        public void Tick()
        {
            if (!_owner.HasTarget || _owner.TargetDistance > _owner._loseRange)
            {
                _owner.ChangeState(_owner._wanderState);
                return;
            }

            if (!_owner._hasFled && _owner.HealthRatio <= _owner._fleeHealthRatio)
            {
                _owner.ChangeState(_owner._fleeState);
                return;
            }

            _owner.MoveTowardTarget();
        }

        public void Exit() { }
    }

    // 일정 시간 플레이어 반대 방향으로 도망친 뒤 Chase 로 복귀. 타깃이 사라지면 Wander
    private class FleeState : IMonsterState
    {
        private readonly NormalMonster _owner;
        private float _elapsed;

        public FleeState(NormalMonster owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _owner._hasFled = true;
            _elapsed = 0f;
        }

        public void Tick()
        {
            if (!_owner.HasTarget)
            {
                _owner.ChangeState(_owner._wanderState);
                return;
            }

            _elapsed += Time.deltaTime;
            if (_elapsed >= _owner._fleeDuration)
            {
                _owner.ChangeState(_owner._chaseState);
                return;
            }

            _owner.Move(_owner._fleeStrategy, _owner._direction, _owner.MoveSpeed * _owner._fleeSpeedMultiplier);
        }

        public void Exit() { }
    }
}
