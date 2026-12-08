using UnityEngine;

// 상태 흐름: Chase -> Charge -> Dash -> Chase
public class DashMonster : MonsterBase
{
    private const float ArriveDistance = 0.2f;
    private const float MaxDashTimeMultiplier = 1.5f; // 막혀서 도착하지 못해도 끝나도록 여유 1.5배

    [SerializeField] private float _dashSpeed = 5f;
    [SerializeField] private float _dashRange = 10f;
    [SerializeField] private float _dashChargeTime = 2f; // 돌진 전 대기 시간

    // Charge 진입 시 확정되어 Dash 로 전달되는 돌진 정보 (몬스터마다 독립)
    private Vector3 _dashEndPosition;
    private float _maxDashTime;

    // 돌진 이동 계산 (도착 위치 확정과 종료 판단은 Charge / Dash 상태가 맡는다)
    private IMovementStrategy _dashStrategy;

    private IMonsterState _chaseState;
    private IMonsterState _chargeState;
    private IMonsterState _dashState;

    protected override void Awake()
    {
        base.Awake();
        _dashStrategy = new DashMovementStrategy();
        _chaseState = new ChaseState(this);
        _chargeState = new ChargeState(this);
        _dashState = new DashState(this);
    }

    protected override IMonsterState GetInitialState()
    {
        return _chaseState;
    }

    // 추적 중이 아닐 때(Charge / Dash)는 타깃이 사라져도 저장한 목표로 끝까지 진행한다.
    protected override bool CanTickWithoutTarget => CurrentState != _chaseState;

    protected override void Attack(Player player)
    {
        Debug.Log("플레이어 공격!");
        player.TakeDamage(_attackDamage);
    }

    // 플레이어 방향으로 이동, 돌진 범위 안이면 Charge 로 전환
    private class ChaseState : IMonsterState
    {
        private readonly DashMonster _owner;

        public ChaseState(DashMonster owner)
        {
            _owner = owner;
        }

        public void Enter() { }

        public void Tick()
        {
            if (_owner._direction.magnitude < _owner._dashRange)
            {
                _owner.ChangeState(_owner._chargeState);
                return;
            }

            _owner.MoveTowardTarget();
        }

        public void Exit() { }
    }

    // 돌진 방향/도착 위치를 확정하고 제자리에서 준비한다 (이동 없음)
    private class ChargeState : IMonsterState
    {
        private readonly DashMonster _owner;
        private float _elapsed;

        public ChargeState(DashMonster owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            Debug.Log("저돌맹진!!");
            _elapsed = 0f;

            Vector3 direction = _owner._direction;
            float distance = direction.magnitude;

            Vector3 moveDirection = direction.normalized;
            moveDirection.y = 0f;
            if (moveDirection.sqrMagnitude < 0.0001f)
            {
                moveDirection = _owner.transform.forward;
            }

            _owner._dashEndPosition = _owner.transform.position + moveDirection * distance;

            // 돌진 속도가 0 이하이면 이동할 수 없으므로 최대 시간을 0 으로 두어 Dash 가 즉시 끝나게 한다.
            _owner._maxDashTime = _owner._dashSpeed > 0f
                ? distance / _owner._dashSpeed * MaxDashTimeMultiplier
                : 0f;
        }

        public void Tick()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= _owner._dashChargeTime)
            {
                _owner.ChangeState(_owner._dashState);
            }
        }

        public void Exit() { }
    }

    // 확정한 위치로 돌진 전략으로 이동, 도착하거나 최대 돌진 시간이 지나면 Chase 로 복귀
    private class DashState : IMonsterState
    {
        private readonly DashMonster _owner;
        private float _elapsed;

        public DashState(DashMonster owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _elapsed = 0f;
        }

        public void Tick()
        {
            bool arrived = Vector3.Distance(_owner.transform.position, _owner._dashEndPosition) <= ArriveDistance;
            if (arrived || _elapsed >= _owner._maxDashTime)
            {
                Debug.Log("저돌맹진 종료!!");
                _owner.ChangeState(_owner._chaseState);
                return;
            }

            _elapsed += Time.deltaTime;
            Vector3 toDashEnd = _owner._dashEndPosition - _owner.transform.position;
            _owner.Move(_owner._dashStrategy, toDashEnd, _owner._dashSpeed);
        }

        public void Exit() { }
    }
}
