using System.Collections.Generic;
using UnityEngine;

public class PlayerStatCalculator : IStatProvider
{
    private readonly BaseStats _base;
    private readonly List<StatDecorator> _upgrades = new List<StatDecorator>();
    private readonly List<StatDecorator> _modifiers = new List<StatDecorator>();
    private readonly StatDecorator _attackSpeedBuff;
    private readonly StatDecorator _pierceBuff;
    private readonly StatDecorator _critBuff;
    private readonly Debuff _moveSlow;
    private readonly Debuff _attackSlow;
    private IStatProvider _current;

    public float Damage => _current.Damage;
    public float AttackSpeed => _current.AttackSpeed;
    public float MoveSpeed => _current.MoveSpeed;
    public float MaxHp => _current.MaxHp;
    public float DefensePercent => _current.DefensePercent;
    public int PierceCount => _current.PierceCount;
    public float CritChance => _current.CritChance;

    public PlayerStatCalculator(PlayerStat stat)
    {
        _base = new BaseStats(stat);
        _attackSpeedBuff = new AttackSpeedBuff(stat.AttackSpeedBuffRate);
        _pierceBuff = new PierceBuff(stat.PierceCount);
        _critBuff = new CritBuff(stat.CritChance);
        _moveSlow = new MoveSlow(stat.MoveSlowRate);
        _attackSlow = new AttackSlow(stat.AttackSpeedDebuffRate);
        Rebuild();
    }

    public void UpgradeDamage(float rate)
    {
        AddUpgrade(new DamageUpgrade(_base, rate));
    }

    public void UpgradeAttackSpeed(float rate)
    {
        AddUpgrade(new AttackSpeedUpgrade(rate));
    }

    public void UpgradeMoveSpeed(float rate)
    {
        AddUpgrade(new MoveSpeedUpgrade(_base, rate));
    }

    public void UpgradeMaxHp(float amount)
    {
        AddUpgrade(new MaxHpUpgrade(amount));
    }

    public void UpgradeDefense(float amount)
    {
        AddUpgrade(new DefenseUpgrade(amount));
    }

    public void SetAttackSpeedBuff(bool isOn)
    {
        SetModifier(_attackSpeedBuff, isOn);
    }

    public void SetPierceBuff(bool isOn)
    {
        SetModifier(_pierceBuff, isOn);
    }

    public void SetCritBuff(bool isOn)
    {
        SetModifier(_critBuff, isOn);
    }

    public void ApplyMoveSlow(float duration)
    {
        ApplyDebuff(_moveSlow, duration);
    }

    public void ApplyAttackSlow(float duration)
    {
        ApplyDebuff(_attackSlow, duration);
    }

    public void Tick(float deltaTime)
    {
        bool moveSlowEnded = TickDebuff(_moveSlow, deltaTime);
        bool attackSlowEnded = TickDebuff(_attackSlow, deltaTime);

        if (moveSlowEnded || attackSlowEnded)
        {
            Rebuild();
        }
    }

    public void ResetForNewRun()
    {
        _upgrades.Clear();
        _modifiers.Remove(_moveSlow);
        _modifiers.Remove(_attackSlow);
        Rebuild();
    }

    private void AddUpgrade(StatDecorator upgrade)
    {
        _upgrades.Add(upgrade);
        Rebuild();
    }

    private void SetModifier(StatDecorator modifier, bool isOn)
    {
        _modifiers.Remove(modifier);
        if (isOn)
        {
            _modifiers.Add(modifier);
        }

        Rebuild();
    }

    private void ApplyDebuff(Debuff debuff, float duration)
    {
        if (_modifiers.Contains(debuff))
        {
            debuff.Remaining = Mathf.Max(debuff.Remaining, duration);
            return;
        }

        debuff.Remaining = duration;
        _modifiers.Add(debuff);
        Rebuild();
    }

    private bool TickDebuff(Debuff debuff, float deltaTime)
    {
        if (!_modifiers.Contains(debuff))
        {
            return false;
        }

        debuff.Remaining -= deltaTime;
        if (debuff.Remaining > 0f)
        {
            return false;
        }

        _modifiers.Remove(debuff);
        return true;
    }

    private void Rebuild()
    {
        IStatProvider stats = _base;

        foreach (StatDecorator upgrade in _upgrades)
        {
            stats = upgrade.Wrap(stats);
        }

        foreach (StatDecorator modifier in _modifiers)
        {
            stats = modifier.Wrap(stats);
        }

        _current = stats;
    }

    private class BaseStats : IStatProvider
    {
        private readonly PlayerStat _stat;

        public BaseStats(PlayerStat stat)
        {
            _stat = stat;
        }

        public float Damage => _stat.Damage;
        public float AttackSpeed => 1f;
        public float MoveSpeed => _stat.MoveSpeed;
        public float MaxHp => _stat.MaxHp;
        public float DefensePercent => _stat.DefensePercent;
        public int PierceCount => 1;
        public float CritChance => 0f;
    }

    private abstract class StatDecorator : IStatProvider
    {
        protected IStatProvider _inner;

        public IStatProvider Wrap(IStatProvider inner)
        {
            _inner = inner;
            return this;
        }

        public virtual float Damage => _inner.Damage;
        public virtual float AttackSpeed => _inner.AttackSpeed;
        public virtual float MoveSpeed => _inner.MoveSpeed;
        public virtual float MaxHp => _inner.MaxHp;
        public virtual float DefensePercent => _inner.DefensePercent;
        public virtual int PierceCount => _inner.PierceCount;
        public virtual float CritChance => _inner.CritChance;
    }

    private abstract class Debuff : StatDecorator
    {
        public float Remaining;
    }

    private class DamageUpgrade : StatDecorator
    {
        private readonly IStatProvider _base;
        private readonly float _rate;

        public DamageUpgrade(IStatProvider baseStats, float rate)
        {
            _base = baseStats;
            _rate = rate;
        }

        public override float Damage => _inner.Damage + _base.Damage * _rate;
    }

    private class AttackSpeedUpgrade : StatDecorator
    {
        private readonly float _rate;

        public AttackSpeedUpgrade(float rate)
        {
            _rate = rate;
        }

        public override float AttackSpeed => _inner.AttackSpeed + _rate;
    }

    private class MoveSpeedUpgrade : StatDecorator
    {
        private readonly IStatProvider _base;
        private readonly float _rate;

        public MoveSpeedUpgrade(IStatProvider baseStats, float rate)
        {
            _base = baseStats;
            _rate = rate;
        }

        public override float MoveSpeed => _inner.MoveSpeed + _base.MoveSpeed * _rate;
    }

    private class MaxHpUpgrade : StatDecorator
    {
        private readonly float _amount;

        public MaxHpUpgrade(float amount)
        {
            _amount = amount;
        }

        public override float MaxHp => _inner.MaxHp + _amount;
    }

    private class DefenseUpgrade : StatDecorator
    {
        private readonly float _amount;

        public DefenseUpgrade(float amount)
        {
            _amount = amount;
        }

        public override float DefensePercent => _inner.DefensePercent + _amount;
    }

    private class AttackSpeedBuff : StatDecorator
    {
        private readonly float _rate;

        public AttackSpeedBuff(float rate)
        {
            _rate = rate;
        }

        public override float AttackSpeed => _inner.AttackSpeed * _rate;
    }

    private class PierceBuff : StatDecorator
    {
        private readonly int _count;

        public PierceBuff(int count)
        {
            _count = count;
        }

        public override int PierceCount => _count;
    }

    private class CritBuff : StatDecorator
    {
        private readonly float _chance;

        public CritBuff(float chance)
        {
            _chance = chance;
        }

        public override float CritChance => _chance;
    }

    private class MoveSlow : Debuff
    {
        private readonly float _rate;

        public MoveSlow(float rate)
        {
            _rate = rate;
        }

        public override float MoveSpeed => _inner.MoveSpeed * _rate;
    }

    private class AttackSlow : Debuff
    {
        private readonly float _rate;

        public AttackSlow(float rate)
        {
            _rate = rate;
        }

        public override float AttackSpeed => _inner.AttackSpeed * _rate;
    }
}
