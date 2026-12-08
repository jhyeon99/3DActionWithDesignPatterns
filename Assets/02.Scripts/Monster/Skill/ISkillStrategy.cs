/// <summary>
/// 몬스터 스킬 효과 전략.
/// 전달받은 대상에게 효과만 실행한다. 타깃 검색, 시전 타이머, 쿨다운, 상태 전환은 호출하는 쪽(State)이 맡는다.
/// </summary>
public interface ISkillStrategy
{
    void Execute(Player target);
}
