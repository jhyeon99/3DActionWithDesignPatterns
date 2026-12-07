using UnityEngine;

[RequireComponent(typeof(PlayerStat))]
public class StatDecoratorSandbox : MonoBehaviour
{
    private PlayerStat _stat;
    private int _total;
    private int _passed;

    private void Start()
    {
        _stat = GetComponent<PlayerStat>();

        if (!HasDefaultValues())
        {
            Debug.Log("PlayerStat 값이 기본값과 달라 자동 검사를 건너뜁니다.");
            return;
        }

        TestNoEffect();
        TestAttackSpeedBuffAndUpgrade();
        TestAttackSlow();
        TestMoveSlowRefresh();
        TestPierceAndCritBuff();
        TestReset();

        Debug.Log($"{_total}개 중 {_passed}개 통과");
    }

    private bool HasDefaultValues()
    {
        IPlayerStats stats = _stat.Base;

        return stats.Damage == 10f
               && stats.AttackSpeedBonus == 1f
               && stats.MoveSpeed == 5f
               && stats.MaxHp == 100f
               && stats.DefensePercent == 15f
               && stats.MoveSlowRate == 0.6f
               && stats.AttackSpeedBuffRate == 1.5f
               && stats.AttackSpeedDebuffRate == 0.7f
               && stats.PierceCount == 3
               && stats.CritChance == 0.2f;
    }

    private void TestNoEffect()
    {
        new PlayerStatCalculator(_stat);
        IPlayerStats stats = _stat.Base;

        Check("효과 없음 → 공격력", stats.Damage, _stat.Damage);
        Check("효과 없음 → 공격 속도", stats.AttackSpeedBonus, _stat.AttackSpeedBonus);
        Check("효과 없음 → 이동 속도", stats.MoveSpeed, _stat.MoveSpeed);
        Check("효과 없음 → 최대 HP", stats.MaxHp, _stat.MaxHp);
        Check("효과 없음 → 방어율", stats.DefensePercent, _stat.DefensePercent);
        Check("효과 없음 → 관통 1", 1f, _stat.PierceCount);
        Check("효과 없음 → 치명타 0", 0f, _stat.CritChance);
    }

    private void TestAttackSpeedBuffAndUpgrade()
    {
        PlayerStatCalculator calculator = new PlayerStatCalculator(_stat);

        calculator.SetAttackSpeedBuff(true);
        Check("공속 버프 → AttackSpeedBonus × 1.5", 1.5f, _stat.AttackSpeedBonus);

        _stat.UpgradeAttackSpeed(0.15f);
        Check("공속 버프 중 공속 증강 → 1.15 × 1.5", 1.15f * 1.5f, _stat.AttackSpeedBonus);

        _stat.ResetAttackBonus();
    }

    private void TestAttackSlow()
    {
        PlayerStatCalculator calculator = new PlayerStatCalculator(_stat);

        calculator.ApplyAttackSlow(3f);
        Check("공격 둔화 3초 → × 0.7", 0.7f, _stat.AttackSpeedBonus);

        calculator.Tick(3f);
        Check("Tick 3초 후 → 공격 둔화 해제", 1f, _stat.AttackSpeedBonus);
    }

    private void TestMoveSlowRefresh()
    {
        PlayerStatCalculator calculator = new PlayerStatCalculator(_stat);
        float moveSpeed = _stat.Base.MoveSpeed;

        calculator.ApplyMoveSlow(2f);
        Check("이동 둔화 2초 → × 0.6", moveSpeed * 0.6f, _stat.MoveSpeed);

        calculator.Tick(1f);
        calculator.ApplyMoveSlow(0.5f);
        calculator.Tick(0.5f);
        Check("1초 후 0.5초 둔화 재적용, 0.5초 뒤 → 남은 1초 유지로 둔화 중", moveSpeed * 0.6f, _stat.MoveSpeed);

        calculator.Tick(0.5f);
        Check("재적용 후 1초 → 이동 둔화 해제", moveSpeed, _stat.MoveSpeed);
    }

    private void TestPierceAndCritBuff()
    {
        PlayerStatCalculator calculator = new PlayerStatCalculator(_stat);

        calculator.SetPierceBuff(true);
        calculator.SetCritBuff(true);
        Check("관통 버프 켜기 → Base PierceCount", _stat.Base.PierceCount, _stat.PierceCount);
        Check("치명타 버프 켜기 → Base CritChance", _stat.Base.CritChance, _stat.CritChance);

        calculator.SetPierceBuff(false);
        calculator.SetCritBuff(false);
        Check("관통 버프 끄기 → 1", 1f, _stat.PierceCount);
        Check("치명타 버프 끄기 → 0", 0f, _stat.CritChance);
    }

    private void TestReset()
    {
        PlayerStatCalculator calculator = new PlayerStatCalculator(_stat);

        calculator.SetAttackSpeedBuff(true);
        calculator.SetPierceBuff(true);
        calculator.SetCritBuff(true);
        calculator.ApplyMoveSlow(2f);
        calculator.ApplyAttackSlow(2f);

        calculator.ResetForNewRun();

        Check("새 런 초기화 → 공격 둔화만 사라지고 공속 버프 유지", 1.5f, _stat.AttackSpeedBonus);
        Check("새 런 초기화 → 이동 둔화 해제", _stat.Base.MoveSpeed, _stat.MoveSpeed);
        Check("새 런 초기화 → 관통 버프 유지", _stat.Base.PierceCount, _stat.PierceCount);
        Check("새 런 초기화 → 치명타 버프 유지", _stat.Base.CritChance, _stat.CritChance);
    }

    private void Check(string description, float expected, float actual)
    {
        _total++;

        if (Mathf.Abs(expected - actual) < 0.0001f)
        {
            _passed++;
            Debug.Log($"[PASS] {description}");
        }
        else
        {
            Debug.Log($"[FAIL] {description} (기대 {expected}, 실제 {actual})");
        }
    }
}
