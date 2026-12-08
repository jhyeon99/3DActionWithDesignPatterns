using UnityEngine;

// 상태 흐름: Reposition -> Cast -> Reposition
// Reposition: 플레이어와 거리를 유지하며(거리 유지), 적정 거리 안에서는 옆으로 움직인다(횡이동).
public class DebuffMonster : MonsterBase
{
    [SerializeField] private float _castTime = 2f;
    [SerializeField] private float _castCoolTime = 6f;

    [Header("거리 유지 / 횡이동")]
    [Min(0f)]
    [SerializeField] private float _minKeepDistance = 4f; // 이보다 가까우면 뒷걸음질
    [Min(0f)]
    [SerializeField] private float _maxKeepDistance = 7f; // 이보다 멀면 다가감
    [Range(0f, 1f)]
    [SerializeField] private float _strafeSpeedMultiplier = 0.6f;

    [Header("디버프 지속 시간 (초)")]
    [Min(0f)]
    [SerializeField] private float _moveSlowDuration = 3f;
    [Min(0f)]
    [SerializeField] private float _attackSlowDuration = 3f;
    [Min(0f)]
    [SerializeField] private float _stunDuration = 1f;

    // 시전 쿨다운 누적 시간 (몬스터별로 유지, Reposition 에서만 진행하고 시전 종료 시 초기화)
    private float _castCooldownElapsed = 0f;

    // 시전 완료 시 실행할 효과 후보 (Awake 에서 한 번 만들고 재사용)
    private ISkillStrategy[] _skills;

    // 거리 유지 이동 (적정 거리 안에서는 내부의 횡이동 전략에 위임)
    private IMovementStrategy _keepDistanceStrategy;

    private IMonsterState _repositionState;
    private IMonsterState _castState;

    protected override void Awake()
    {
        base.Awake();

        _skills = new ISkillStrategy[]
        {
            new ApplyDebuffStrategy(PlayerDebuff.MoveSlow, _moveSlowDuration), // 이동 감속
            new ApplyDebuffStrategy(PlayerDebuff.AttackSlow, _attackSlowDuration), // 공격 속도 감소
            new ApplyDebuffStrategy(PlayerDebuff.Stun, _stunDuration), // 기절
        };

        _keepDistanceStrategy = new KeepDistanceMovementStrategy(
            _minKeepDistance,
            _maxKeepDistance,
            new StrafeMovementStrategy(1f, 2.5f));

        _repositionState = new RepositionState(this);
        _castState = new CastState(this);
    }

    protected override IMonsterState GetInitialState()
    {
        return _repositionState;
    }

    // 시전 중에는 타깃이 사라져도 시전 시간과 종료 처리는 진행한다.
    protected override bool CanTickWithoutTarget => CurrentState == _castState;

    protected override void Attack(Player player)
    {
        Debug.Log(player.name);
        player.TakeDamage(_attackDamage);
    }

    // 풀에서 다시 꺼냈을 때 이전 출현의 쿨다운을 이어 가지 않도록 한다.
    protected override void OnSpawned()
    {
        _castCooldownElapsed = 0f;
    }

    // 인스펙터에서 최대 유지 거리가 최소 유지 거리보다 작아지지 않도록 보정
    private void OnValidate()
    {
        _maxKeepDistance = Mathf.Max(_maxKeepDistance, _minKeepDistance);
    }

    // 유효한 타깃이 있을 때만 수평 방향으로 바라본다 (y 성분 제거)
    private void LookAtTarget()
    {
        if (!HasTarget) return;

        Vector3 lookDirection = _direction;
        lookDirection.y = 0f;

        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            transform.forward = lookDirection.normalized;
        }
    }

    // 쿨다운을 진행하며 거리 유지 + 횡이동, 쿨다운이 끝나면 Cast 로 전환
    // 쿨다운은 몬스터가 들고 있으므로 Reposition 재진입으로는 초기화되지 않는다.
    private class RepositionState : IMonsterState
    {
        private readonly DebuffMonster _owner;

        public RepositionState(DebuffMonster owner)
        {
            _owner = owner;
        }

        public void Enter() { }

        public void Tick()
        {
            if (_owner._castCooldownElapsed >= _owner._castCoolTime)
            {
                _owner.ChangeState(_owner._castState);
                return;
            }

            _owner._castCooldownElapsed += Time.deltaTime;
            // 거리 유지/횡이동 모두 타깃을 바라보므로 따로 LookAtTarget 하지 않는다
            _owner.Move(_owner._keepDistanceStrategy, _owner._direction, _owner.MoveSpeed * _owner._strafeSpeedMultiplier);
        }

        public void Exit() { }
    }

    // 제자리에서 시전 (이동/쿨다운 진행 없음), 시전 시간이 끝나면 선택한 스킬 효과를 실행하고 Reposition 으로 복귀
    // 시전 흐름(타이머, 전환)은 이 상태가, 효과 내용은 ISkillStrategy 가 맡는다.
    private class CastState : IMonsterState
    {
        private readonly DebuffMonster _owner;
        private float _elapsed;
        private ISkillStrategy _skill; // 이번 시전에 실행할 효과
        private Player _target; // 이번 시전의 대상 (Enter 에서 고정, 재탐색되어도 바꾸지 않음)

        public CastState(DebuffMonster owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _elapsed = 0f;
            _skill = _owner._skills[Random.Range(0, _owner._skills.Length)];
            _target = _owner.TargetPlayer;
        }

        public void Tick()
        {
            _owner.LookAtTarget();

            _elapsed += Time.deltaTime;
            if (_elapsed < _owner._castTime) return;

            // 대상이 사라졌거나 죽었으면 전략이 효과 적용을 생략한다. 쿨다운 초기화와 복귀는 항상 수행한다.
            _skill.Execute(_target);

            _owner._castCooldownElapsed = 0f;
            // 상태 전환이 이 Tick 의 마지막 처리다.
            _owner.ChangeState(_owner._repositionState);
        }

        public void Exit()
        {
            _skill = null;
            _target = null;
        }
    }
}
