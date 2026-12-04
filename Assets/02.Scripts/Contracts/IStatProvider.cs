public interface IStatProvider
{
    float Damage { get; }
    float AttackSpeed { get; }
    float MoveSpeed { get; }
    float MaxHp { get; }
    float DefensePercent { get; }
    int PierceCount { get; }
    float CritChance { get; }
}
