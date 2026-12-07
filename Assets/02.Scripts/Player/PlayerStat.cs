using System;
using UnityEngine;

// 역할 : 플레이어 스탯 창구. 초기값을 들고, 지금 적용 중인 최종값을 밖에 내준다.
// Inspector 값은 초기값(Base)이고, 버프·디버프 데코레이터가 붙으면 Current가 그 결과를 가리킨다.
// 데코레이터를 붙일 때는 이 컴포넌트가 아니라 Current(또는 Base)를 감싸서 SetCurrent로 넘긴다.
// (PlayerStat 자체를 감싸면 Current → 데코레이터 → PlayerStat → Current로 무한 재귀가 생긴다.)
public class PlayerStat : MonoBehaviour
{
    [Header("HP")]
    [SerializeField] private float _maxHp = 100f;
    [SerializeField] private float _defensePercent = 15f;

    [Header("Debuff")]
    [Tooltip("이동 속도 감소 디버프 중 적용되는 배율")]
    [SerializeField] private float _moveSlowRate = 0.6f;

    [Header("발사 쿨다운")]
    [SerializeField] private float _fireRate = 0.1f;

    [Header("투사체")]
    [SerializeField] private float _bulletSpeed = 10f;
    [SerializeField] private float _bulletLifeTime = 3f;

    [Header("피해량")]
    [SerializeField] private float _damage = 10f;

    [Header("공격 속도")]
    [SerializeField] private float _attackSpeedBuffRate = 1.5f;
    [SerializeField] private float _attackSpeedDebuffRate = 0.7f;

    [Header("관통")]
    [SerializeField] private int _pierceCount = 3; // 최대 몇 마리까지 관통

    [Header("치명타")]
    [Range(0, 1)]
    [SerializeField] private float _critChance = 0.2f;
    [SerializeField] private float _critMultiplier = 2f;

    [Header("이동")]
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _dodgeSpeed = 30f;
    [SerializeField] private float _dodgeTime = 0.5f;
    [SerializeField] private float _jumpSpeed = 10f; // 음 이거 왜있음?

    // 증강으로 늘어난 양
    private float _maxHpBonus = 0f;
    private float _defenseBonus = 0f;
    private float _damageBonusRate = 0f; // 기본 공격력 대비 비율
    private float _attackSpeedBonus = 1f; // 공격 속도 배율
    private float _moveSpeedBonusRate = 0f; // 기본 이동 속도 대비 비율

    private IPlayerStats _baseStats;
    private IPlayerStats _currentStats;

    // 스탯이 바뀌면(데코레이터 교체, 증강, 초기화) 알린다.
    public event Action Changed;

    // 초기값. 데코레이터 체인의 맨 안쪽.
    public IPlayerStats Base => _baseStats ??= new BaseStats(this);

    // 지금 적용 중인 최종값. 데코레이터가 없으면 Base와 같다.
    public IPlayerStats Current => _currentStats ?? Base;

    public float MaxHp => Current.MaxHp;
    public float DefensePercent => Current.DefensePercent;
    public float MoveSlowRate => Current.MoveSlowRate;

    public float FireRate => Current.FireRate;
    public float BulletSpeed => Current.BulletSpeed;
    public float BulletLifeTime => Current.BulletLifeTime;
    public float Damage => Current.Damage;
    public float AttackSpeedBuffRate => Current.AttackSpeedBuffRate;
    public float AttackSpeedDebuffRate => Current.AttackSpeedDebuffRate;
    public float AttackSpeedBonus => Current.AttackSpeedBonus;
    public int PierceCount => Current.PierceCount;
    public float CritChance => Current.CritChance;
    public float CritMultiplier => Current.CritMultiplier;

    public float MoveSpeed => Current.MoveSpeed;
    public float DodgeSpeed => Current.DodgeSpeed;
    public float DodgeTime => Current.DodgeTime;
    public float JumpSpeed => _jumpSpeed;

    // [RequireComponent]는 이미 씬에 있는 오브젝트에는 PlayerStat을 자동으로 붙이지 않는다.
    // 빠져 있으면 기본값으로 붙이고 경고를 남긴다.
    public static PlayerStat GetOrAdd(GameObject owner)
    {
        if (owner.TryGetComponent(out PlayerStat stat))
        {
            return stat;
        }

        Debug.LogWarning($"{owner.name}: PlayerStat이 없어 기본값으로 추가했습니다. 씬에서 PlayerStat 컴포넌트를 붙여 주세요.", owner);
        return owner.AddComponent<PlayerStat>();
    }

    // 데코레이터를 적용한 결과로 바꾼다. null이면 초기값으로 되돌린다.
    public void SetCurrent(IPlayerStats stats)
    {
        _currentStats = stats;
        Changed?.Invoke();
    }

    // 붙어 있는 데코레이터를 모두 떼고 초기값으로 되돌린다.
    public void ResetToBase()
    {
        SetCurrent(null);
    }

    // 증강: 최대 체력 +amount
    public void UpgradeMaxHp(float amount)
    {
        _maxHpBonus += amount;
        Changed?.Invoke();
    }

    // 증강: 방어력 +amount (%)
    public void UpgradeDefense(float amount)
    {
        _defenseBonus += amount;
        Changed?.Invoke();
    }

    // 증강: 공격력 +rate (기본값 대비 누적)
    public void UpgradeDamage(float rate)
    {
        _damageBonusRate += rate;
        Changed?.Invoke();
    }

    // 증강: 공격 속도 +rate
    public void UpgradeAttackSpeed(float rate)
    {
        _attackSpeedBonus += rate;
        Changed?.Invoke();
    }

    // 증강: 이동 속도 +rate (기본값 대비 누적)
    public void UpgradeMoveSpeed(float rate)
    {
        _moveSpeedBonusRate += rate;
        Changed?.Invoke();
    }

    public void ResetHpBonus()
    {
        _maxHpBonus = 0f;
        _defenseBonus = 0f;
        Changed?.Invoke();
    }

    public void ResetAttackBonus()
    {
        _damageBonusRate = 0f;
        _attackSpeedBonus = 1f;
        Changed?.Invoke();
    }

    public void ResetMoveBonus()
    {
        _moveSpeedBonusRate = 0f;
        Changed?.Invoke();
    }

    // Inspector 초기값을 그대로 내주는 기본 스탯.
    // 지금은 증강 보너스도 여기서 더한다. 증강 데코레이터가 생기면 보너스를 데코레이터로 옮기고 초기값만 남긴다.
    private sealed class BaseStats : IPlayerStats
    {
        private readonly PlayerStat _owner;

        public BaseStats(PlayerStat owner)
        {
            _owner = owner;
        }

        public float MaxHp => _owner._maxHp + _owner._maxHpBonus;
        public float DefensePercent => _owner._defensePercent + _owner._defenseBonus;
        public float MoveSlowRate => _owner._moveSlowRate;

        public float FireRate => _owner._fireRate;
        public float BulletSpeed => _owner._bulletSpeed;
        public float BulletLifeTime => _owner._bulletLifeTime;
        public float Damage => _owner._damage * (1f + _owner._damageBonusRate);
        public float AttackSpeedBuffRate => _owner._attackSpeedBuffRate;
        public float AttackSpeedDebuffRate => _owner._attackSpeedDebuffRate;
        public float AttackSpeedBonus => _owner._attackSpeedBonus;
        public int PierceCount => _owner._pierceCount;
        public float CritChance => _owner._critChance;
        public float CritMultiplier => _owner._critMultiplier;

        public float MoveSpeed => _owner._moveSpeed * (1f + _owner._moveSpeedBonusRate);
        public float DodgeSpeed => _owner._dodgeSpeed;
        public float DodgeTime => _owner._dodgeTime;
    }
}
