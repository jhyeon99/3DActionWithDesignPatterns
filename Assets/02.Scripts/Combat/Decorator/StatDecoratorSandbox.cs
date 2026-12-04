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
        TestDamageUpgrade();
        TestAttackSpeedAndSlow();
        TestMoveSlowRefresh();
        TestHpAndDefenseUpgrade();
        TestPierceAndCritBuff();
        TestReset();

        Debug.Log($"{_total}개 중 {_passed}개 통과");
    }

    private bool HasDefaultValues()
    {
        return _stat.Damage == 10f
               && _stat.MoveSpeed == 5f
               && _stat.MaxHp == 100f
               && _stat.DefensePercent == 15f
               && _stat.MoveSlowRate == 0.6f
               && _stat.AttackSpeedBuffRate == 1.5f
               && _stat.AttackSpeedDebuffRate == 0.7f
               && _stat.PierceCount == 3
               && _stat.CritChance == 0.2f;
    }

    private void TestNoEffect()
    {
        CheckDefaults("효과 없음", new PlayerStatCalculator(_stat));
    }

    private void TestDamageUpgrade()
    {
        PlayerStatCalculator stats = new PlayerStatCalculator(_stat);

        stats.UpgradeDamage(0.2f);
        stats.UpgradeDamage(0.2f);

        Check("공격력 증강 두 번 → 기본 × 1.4", _stat.Damage * 1.4f, stats.Damage);
    }

    private void TestAttackSpeedAndSlow()
    {
        PlayerStatCalculator stats = new PlayerStatCalculator(_stat);

        stats.UpgradeAttackSpeed(0.15f);
        stats.SetAttackSpeedBuff(true);
        Check("공속 증강 + 공속 버프 → 1.15 × 1.5", 1.15f * 1.5f, stats.AttackSpeed);

        stats.ApplyAttackSlow(3f);
        Check("공격 둔화 3초 → × 0.7", 1.15f * 1.5f * 0.7f, stats.AttackSpeed);

        stats.Tick(3f);
        Check("Tick 3초 후 → 공격 둔화 해제", 1.15f * 1.5f, stats.AttackSpeed);
    }

    private void TestMoveSlowRefresh()
    {
        PlayerStatCalculator stats = new PlayerStatCalculator(_stat);

        stats.ApplyMoveSlow(2f);
        Check("이동 둔화 2초 → × 0.6", _stat.MoveSpeed * 0.6f, stats.MoveSpeed);

        stats.Tick(1f);
        stats.ApplyMoveSlow(0.5f);
        stats.Tick(0.5f);
        Check("1초 후 0.5초 둔화 재적용, 0.5초 뒤 → 남은 1초 유지로 둔화 중", _stat.MoveSpeed * 0.6f, stats.MoveSpeed);

        stats.Tick(0.5f);
        Check("재적용 후 1초 → 이동 둔화 해제", _stat.MoveSpeed, stats.MoveSpeed);
    }

    private void TestHpAndDefenseUpgrade()
    {
        PlayerStatCalculator stats = new PlayerStatCalculator(_stat);

        stats.UpgradeMaxHp(10f);
        stats.UpgradeDefense(10f);

        Check("최대 HP 증강 → +10", _stat.MaxHp + 10f, stats.MaxHp);
        Check("방어 증강 → +10", _stat.DefensePercent + 10f, stats.DefensePercent);
    }

    private void TestPierceAndCritBuff()
    {
        PlayerStatCalculator stats = new PlayerStatCalculator(_stat);

        stats.SetPierceBuff(true);
        stats.SetCritBuff(true);
        Check("관통 버프 켜기 → PierceCount", _stat.PierceCount, stats.PierceCount);
        Check("치명타 버프 켜기 → CritChance", _stat.CritChance, stats.CritChance);

        stats.SetPierceBuff(false);
        stats.SetCritBuff(false);
        Check("관통 버프 끄기 → 1", 1f, stats.PierceCount);
        Check("치명타 버프 끄기 → 0", 0f, stats.CritChance);
    }

    private void TestReset()
    {
        PlayerStatCalculator stats = new PlayerStatCalculator(_stat);

        stats.UpgradeDamage(0.2f);
        stats.UpgradeAttackSpeed(0.15f);
        stats.UpgradeMoveSpeed(0.15f);
        stats.UpgradeMaxHp(10f);
        stats.UpgradeDefense(10f);
        stats.ApplyMoveSlow(2f);
        stats.ApplyAttackSlow(2f);

        stats.ResetForNewRun();

        CheckDefaults("새 런 초기화", stats);

        stats.SetAttackSpeedBuff(true);
        stats.SetPierceBuff(true);
        stats.SetCritBuff(true);

        stats.ResetForNewRun();

        Check("새 런 초기화 → 공속 버프 유지", _stat.AttackSpeedBuffRate, stats.AttackSpeed);
        Check("새 런 초기화 → 관통 버프 유지", _stat.PierceCount, stats.PierceCount);
        Check("새 런 초기화 → 치명타 버프 유지", _stat.CritChance, stats.CritChance);
    }

    private void CheckDefaults(string label, PlayerStatCalculator stats)
    {
        Check($"{label} → 공격력", _stat.Damage, stats.Damage);
        Check($"{label} → 공격 속도 1", 1f, stats.AttackSpeed);
        Check($"{label} → 이동 속도", _stat.MoveSpeed, stats.MoveSpeed);
        Check($"{label} → 최대 HP", _stat.MaxHp, stats.MaxHp);
        Check($"{label} → 방어율", _stat.DefensePercent, stats.DefensePercent);
        Check($"{label} → 관통 1", 1f, stats.PierceCount);
        Check($"{label} → 치명타 0", 0f, stats.CritChance);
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
