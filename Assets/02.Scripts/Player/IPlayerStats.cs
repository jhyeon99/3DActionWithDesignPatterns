// 역할 : 플레이어의 최종 스탯을 읽기만 하는 계약.
// PlayerStat의 초기값(Base)과 버프·디버프 데코레이터가 함께 구현한다.
// 데코레이터는 안쪽 IPlayerStats를 감싸서 바꿀 값만 바꾸고 나머지는 그대로 넘긴다.
public interface IPlayerStats
{
    // 체력
    float MaxHp { get; }
    float DefensePercent { get; }
    float MoveSlowRate { get; } // 이동 속도 감소 디버프 중 적용되는 배율

    // 공격
    float FireRate { get; }
    float BulletSpeed { get; }
    float BulletLifeTime { get; }
    float Damage { get; }
    float AttackSpeedBuffRate { get; }
    float AttackSpeedDebuffRate { get; }
    float AttackSpeedBonus { get; } // 공격 속도 배율
    int PierceCount { get; } // 최대 몇 마리까지 관통
    float CritChance { get; }
    float CritMultiplier { get; }

    // 이동
    float MoveSpeed { get; }
    float DodgeSpeed { get; }
    float DodgeTime { get; }
}
