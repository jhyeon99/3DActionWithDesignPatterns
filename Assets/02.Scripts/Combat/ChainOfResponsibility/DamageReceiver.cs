using System;
using UnityEngine;

public class DamageReceiver : IDamageable
{
    private readonly float _maxHp;
    private readonly DamageHandler _chain;
    private float _hp;
    private bool _isDead;

    public float Hp => _hp;
    public bool IsDead => _isDead;

    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    public DamageReceiver(float maxHp, Func<float> getDefense)
    {
        _maxHp = maxHp;
        _hp = maxHp;
        _chain = new DefenseHandler(getDefense);
        _chain.SetNext(new HpHandler(this));
    }

    public void TakeDamage(float damage)
    {
        if (_isDead)
        {
            return;
        }

        DamageContext context = new DamageContext { RawDamage = damage, Damage = damage };
        _chain.Handle(context);

        DebugStats.Log(
            $"Hit {context.RawDamage:0.#} -> def {context.Defense:0.#}% -> {context.Damage:0.#} (HP {_hp:0.#})");
    }

    private class DamageContext
    {
        public float RawDamage;
        public float Defense;
        public float Damage;
    }

    private abstract class DamageHandler
    {
        private DamageHandler _next;

        public void SetNext(DamageHandler next)
        {
            _next = next;
        }

        public void Handle(DamageContext context)
        {
            Process(context);
            _next?.Handle(context);
        }

        protected abstract void Process(DamageContext context);
    }

    private class DefenseHandler : DamageHandler
    {
        private readonly Func<float> _getDefense;

        public DefenseHandler(Func<float> getDefense)
        {
            _getDefense = getDefense;
        }

        protected override void Process(DamageContext context)
        {
            context.Defense = Mathf.Min(_getDefense(), 100f);
            context.Damage = Mathf.Max(0f, context.Damage * (1f - context.Defense / 100f));
        }
    }

    private class HpHandler : DamageHandler
    {
        private readonly DamageReceiver _receiver;

        public HpHandler(DamageReceiver receiver)
        {
            _receiver = receiver;
        }

        protected override void Process(DamageContext context)
        {
            if (context.Damage <= 0f)
            {
                return;
            }

            _receiver._hp = Mathf.Max(0f, _receiver._hp - context.Damage);
            _receiver.OnHealthChanged?.Invoke(_receiver._hp, _receiver._maxHp);

            if (_receiver._hp <= 0f)
            {
                _receiver._isDead = true;
                _receiver.OnDied?.Invoke();
            }
        }
    }
}
