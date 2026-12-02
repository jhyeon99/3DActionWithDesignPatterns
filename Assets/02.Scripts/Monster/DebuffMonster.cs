using UnityEngine;

// 상태 흐름: Chase -> Cast -> Chase
public class DebuffMonster : MonsterBase
{
    [SerializeField] private float _castTime = 2f;
    [SerializeField] private float _castCoolTime = 6f;

    // 시전 쿨다운 누적 시간 (몬스터별로 유지, Chase 에서만 진행하고 시전 종료 시 초기화)
    private float _castCooldownElapsed = 0f;

    private IMonsterState _chaseState;
    private IMonsterState _castState;

    protected override void Awake()
    {
        base.Awake();
        _chaseState = new ChaseState(this);
        _castState = new CastState(this);
    }

    protected override IMonsterState GetInitialState()
    {
        return _chaseState;
    }

    // 시전 중에는 타깃이 사라져도 시전 시간과 종료 처리는 진행한다.
    protected override bool CanTickWithoutTarget => CurrentState == _castState;

    protected override void Attack(Player player)
    {
        Debug.Log(player.name);
        player.TakeDamage(_attackDamage);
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

    // 쿨다운을 진행하며 플레이어 방향으로 이동, 쿨다운이 끝나면 Cast 로 전환
    // 쿨다운은 몬스터가 들고 있으므로 Chase 재진입으로는 초기화되지 않는다.
    private class ChaseState : IMonsterState
    {
        private readonly DebuffMonster _owner;

        public ChaseState(DebuffMonster owner)
        {
            _owner = owner;
        }

        public void Enter() { }

        public void Tick()
        {
            _owner.LookAtTarget();

            if (_owner._castCooldownElapsed >= _owner._castCoolTime)
            {
                _owner.ChangeState(_owner._castState);
                return;
            }

            _owner._castCooldownElapsed += Time.deltaTime;
            _owner.MoveTowardTarget();
        }

        public void Exit() { }
    }

    // 제자리에서 시전 (이동/쿨다운 진행 없음), 시전 시간이 끝나면 디버프 로그 출력 후 Chase 로 복귀
    private class CastState : IMonsterState
    {
        private readonly DebuffMonster _owner;
        private float _elapsed;
        private PlayerDebuff _debuff;

        public CastState(DebuffMonster owner)
        {
            _owner = owner;
        }

        public void Enter()
        {
            _elapsed = 0f;
            _debuff = (PlayerDebuff)Random.Range(0, 3);
        }

        public void Tick()
        {
            _owner.LookAtTarget();

            _elapsed += Time.deltaTime;
            if (_elapsed < _owner._castTime) return;

            switch (_debuff)
            {
                case PlayerDebuff.MoveSlow: // 이속 감소
                    Debug.Log("이감!");
                    break;
                case PlayerDebuff.AttackSlow: // 공속 감소
                    Debug.Log("공감!");
                    break;
                case PlayerDebuff.Stun: // 기절
                    Debug.Log("기절!");
                    break;
            }

            _owner._castCooldownElapsed = 0f;
            _owner.ChangeState(_owner._chaseState);
        }

        public void Exit() { }
    }
}
