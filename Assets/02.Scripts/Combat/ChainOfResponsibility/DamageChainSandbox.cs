using UnityEngine;

public class DamageChainSandbox : MonoBehaviour
{
    [SerializeField] private float _maxHp = 100f;
    [SerializeField] private float _defensePercent = 15f;
    [SerializeField] private float _damage = 20f;

    private DamageReceiver _target;
    private int _total;
    private int _passed;

    private void Start()
    {
        _target = new DamageReceiver(_maxHp, () => _defensePercent);

        if (_maxHp != 100f || _defensePercent != 15f || _damage != 20f)
        {
            Debug.Log("Inspector 값이 기본값과 달라 자동 검사를 건너뜁니다.");
            return;
        }

        TestDefense();
        TestNoDefense();
        TestFullDefense();
        TestDeathAndAfter();

        Debug.Log($"{_total}개 중 {_passed}개 통과");
    }

    private void TestDefense()
    {
        DamageReceiver receiver = new DamageReceiver(_maxHp, () => _defensePercent);
        int changed = 0;
        receiver.OnHealthChanged += (hp, maxHp) => changed++;

        receiver.TakeDamage(_damage);

        Check("피해 20, 방어 15% → HP 83", 83f, receiver.Hp);
        Check("피해 20, 방어 15% → OnHealthChanged 1회", 1f, changed);
    }

    private void TestNoDefense()
    {
        DamageReceiver receiver = new DamageReceiver(_maxHp, () => 0f);

        receiver.TakeDamage(_damage);

        Check("방어 0인 대상에 피해 20 → HP 80", 80f, receiver.Hp);
    }

    private void TestFullDefense()
    {
        DamageReceiver receiver = new DamageReceiver(_maxHp, () => 100f);
        int changed = 0;
        receiver.OnHealthChanged += (hp, maxHp) => changed++;

        receiver.TakeDamage(_damage);

        Check("방어 100인 대상에 피해 20 → 방어 단계에서 멈춰 HP 100", 100f, receiver.Hp);
        Check("방어 100인 대상에 피해 20 → OnHealthChanged 0회", 0f, changed);
    }

    private void TestDeathAndAfter()
    {
        DamageReceiver receiver = new DamageReceiver(_maxHp, () => _defensePercent);
        int changed = 0;
        int died = 0;
        receiver.OnHealthChanged += (hp, maxHp) => changed++;
        receiver.OnDied += () => died++;

        receiver.TakeDamage(1000f);

        Check("큰 피해로 사망 → IsDead true", true, receiver.IsDead);
        Check("큰 피해로 사망 → OnDied 1회", 1f, died);

        receiver.TakeDamage(_damage);

        Check("사망 후 피해 → HP 변화 없음", 0f, receiver.Hp);
        Check("사망 후 피해 → OnHealthChanged 추가 호출 없음", 1f, changed);
        Check("사망 후 피해 → OnDied 추가 호출 없음", 1f, died);
    }

    private void Check(string description, float expected, float actual)
    {
        Report(description, Mathf.Approximately(expected, actual), expected, actual);
    }

    private void Check(string description, bool expected, bool actual)
    {
        Report(description, expected == actual, expected, actual);
    }

    private void Report(string description, bool passed, object expected, object actual)
    {
        _total++;

        if (passed)
        {
            _passed++;
            Debug.Log($"[PASS] {description}");
        }
        else
        {
            Debug.Log($"[FAIL] {description} (기대 {expected}, 실제 {actual})");
        }
    }

    [ContextMenu("피격")]
    private void Hit()
    {
        _target.TakeDamage(_damage);
        Debug.Log($"HP {_target.Hp:0.#}, IsDead {_target.IsDead}");
    }
}
