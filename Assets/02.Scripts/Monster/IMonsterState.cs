/// <summary>
/// 몬스터 상태 계약.
/// Enter: 상태 진입 시 1회, Tick: 매 프레임(Update), Exit: 상태 이탈 시 1회 호출된다.
/// </summary>
public interface IMonsterState
{
    void Enter();
    void Tick();
    void Exit();
}
