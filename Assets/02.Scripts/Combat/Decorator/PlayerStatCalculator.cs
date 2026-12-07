using System.Collections.Generic;
using UnityEngine;

public class PlayerStatCalculator
{
    private readonly PlayerStat _stat;
    private readonly List<StatDecorator> _effects = new List<StatDecorator>();
    private readonly StatDecorator _attackSpeedBuff = new AttackSpeedBuff();
    private readonly StatDecorator _pierceOff = new PierceOff();
    private readonly StatDecorator _critOff = new CritOff();
    private readonly Debuff _moveSlow = new MoveSlow();
    private readonly Debuff _attackSlow = new AttackSlow();

    public PlayerStatCalculator(PlayerStat stat)
    {
        _stat = stat;
        _effects.Add(_pierceOff);
        _effects.Add(_critOff);
        Rebuild();
    }

    public void SetAttackSpeedBuff(bool isOn)
    {
        SetEffect(_attackSpeedBuff, isOn);
    }

    public void SetPierceBuff(bool isOn)
    {
        SetEffect(_pierceOff, !isOn);
    }

    public void SetCritBuff(bool isOn)
    {
        SetEffect(_critOff, !isOn);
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
        _effects.Remove(_moveSlow);
        _effects.Remove(_attackSlow);
        Rebuild();
    }

    private void SetEffect(StatDecorator effect, bool isOn)
    {
        _effects.Remove(effect);
        if (isOn)
        {
            _effects.Add(effect);
        }

        Rebuild();
    }

    private void ApplyDebuff(Debuff debuff, float duration)
    {
        if (_effects.Contains(debuff))
        {
            debuff.Remaining = Mathf.Max(debuff.Remaining, duration);
            return;
        }

        debuff.Remaining = duration;
        _effects.Add(debuff);
        Rebuild();
    }

    private bool TickDebuff(Debuff debuff, float deltaTime)
    {
        if (!_effects.Contains(debuff))
        {
            return false;
        }

        debuff.Remaining -= deltaTime;
        if (debuff.Remaining > 0f)
        {
            return false;
        }

        _effects.Remove(debuff);
        return true;
    }

    private void Rebuild()
    {
        IPlayerStats stats = _stat.Base;

        foreach (StatDecorator effect in _effects)
        {
            stats = effect.Wrap(stats);
        }

        _stat.SetCurrent(stats);
    }

    private abstract class StatDecorator : IPlayerStats
    {
        protected IPlayerStats _inner;

        public IPlayerStats Wrap(IPlayerStats inner)
        {
            _inner = inner;
            return this;
        }

        public float MaxHp => _inner.MaxHp;
        public float DefensePercent => _inner.DefensePercent;
        public float MoveSlowRate => _inner.MoveSlowRate;
        public float FireRate => _inner.FireRate;
        public float BulletSpeed => _inner.BulletSpeed;
        public float BulletLifeTime => _inner.BulletLifeTime;
        public float Damage => _inner.Damage;
        public float AttackSpeedBuffRate => _inner.AttackSpeedBuffRate;
        public float AttackSpeedDebuffRate => _inner.AttackSpeedDebuffRate;
        public virtual float AttackSpeedBonus => _inner.AttackSpeedBonus;
        public virtual int PierceCount => _inner.PierceCount;
        public virtual float CritChance => _inner.CritChance;
        public float CritMultiplier => _inner.CritMultiplier;
        public virtual float MoveSpeed => _inner.MoveSpeed;
        public float DodgeSpeed => _inner.DodgeSpeed;
        public float DodgeTime => _inner.DodgeTime;
    }

    private abstract class Debuff : StatDecorator
    {
        public float Remaining;
    }

    private class AttackSpeedBuff : StatDecorator
    {
        public override float AttackSpeedBonus => _inner.AttackSpeedBonus * _inner.AttackSpeedBuffRate;
    }

    private class PierceOff : StatDecorator
    {
        public override int PierceCount => 1;
    }

    private class CritOff : StatDecorator
    {
        public override float CritChance => 0f;
    }

    private class MoveSlow : Debuff
    {
        public override float MoveSpeed => _inner.MoveSpeed * _inner.MoveSlowRate;
    }

    private class AttackSlow : Debuff
    {
        public override float AttackSpeedBonus => _inner.AttackSpeedBonus * _inner.AttackSpeedDebuffRate;
    }
}
