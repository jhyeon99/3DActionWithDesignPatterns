using UnityEngine;

public class NormalMonster : MonsterBase
{
    private IMonsterState _chaseState;

    protected override void Awake()
    {
        base.Awake();
        _chaseState = new ChaseState(this);
    }

    protected override IMonsterState GetInitialState()
    {
        return _chaseState;
    }

    protected override void Attack(Player player)
    {
        Debug.Log(player.name);
        player.TakeDamage(_attackDamage);
    }

    // 플레이어 방향으로 이동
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
            _owner.MoveTowardTarget();
        }

        public void Exit() { }
    }
}
