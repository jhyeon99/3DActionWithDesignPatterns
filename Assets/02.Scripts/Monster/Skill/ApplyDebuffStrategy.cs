using UnityEngine;

/// <summary>
/// 대상 Player 에게 디버프를 거는 전략.
/// 디버프 종류와 지속 시간만 다르므로 이동 감속 / 공격 속도 감소 / 기절이 이 클래스 하나를 재사용한다.
/// 생성 후 바뀌지 않는 설정값만 보관하고, 타깃이나 타이머 같은 실행 상태는 저장하지 않는다.
/// 지속 시간 유지·재적용 규칙은 Player.ApplyDebuff 를 따른다.
/// </summary>
public sealed class ApplyDebuffStrategy : ISkillStrategy
{
    private readonly PlayerDebuff _debuff;
    private readonly float _duration;

    public ApplyDebuffStrategy(PlayerDebuff debuff, float duration)
    {
        _debuff = debuff;
        _duration = Mathf.Max(0f, duration);
    }

    public void Execute(Player target)
    {
        // 파괴된 오브젝트도 null 로 판정되도록 UnityEngine.Object 의 == 비교를 사용한다.
        if (target == null || target.IsDead) return;

        target.ApplyDebuff(_debuff, _duration);
    }
}
