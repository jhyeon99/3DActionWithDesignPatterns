using UnityEngine;

// 플레이어 투사체. ProjectileFactory 가 풀에서 꺼내 Init 으로 값을 넣고,
// 수명이 다하거나 관통 횟수를 모두 쓰면 풀로 돌아간다. (풀 밖에서 만든 경우에는 파괴된다)
public class PlayerBullet : MonoBehaviour, IPoolable
{
    private float _moveSpeed = 0f;
    private Vector3 _direction = Vector3.zero;
    private float _lifeTime = 0f;

    private float _damage = 0f;
    private int _remainPierce = 0;

    // 발사하는 쪽이 꺼낸 직후 한 번 호출해서 값을 넣는다.
    public void Init(float moveSpeed, Vector3 direction, float lifeTime, float damage, int remainPierce)
    {
        _moveSpeed = moveSpeed;
        _direction = direction;
        _lifeTime = lifeTime;
        _damage = damage;
        _remainPierce = remainPierce;
    }

    // 사용할 값은 꺼낸 직후 Init 으로 모두 다시 넣으므로 따로 할 일이 없다.
    public void OnRent()
    {
    }

    // 반환된 투사체가 이전 값으로 움직이거나 맞지 않도록 비운다.
    public void OnReturn()
    {
        _moveSpeed = 0f;
        _direction = Vector3.zero;
        _lifeTime = 0f;
        _damage = 0f;
        _remainPierce = 0;
    }

    // 실제로 Instantiate / Destroy 된 횟수를 센다. 풀링이 되면 사용량이 늘어도 이 값은 늘지 않는다.
    private void Awake()
    {
        DebugStats.OnCreated(StatKind.Bullet);

        // 충돌 시 OnTriggerEnter로 처리하므로 트리거여야 한다. (몬스터의 Rigidbody와 짝을 이룬다)
        if (TryGetComponent(out Collider bulletCollider))
        {
            bulletCollider.isTrigger = true;
        }
    }

    private void OnDestroy()
    {
        DebugStats.OnDestroyed(StatKind.Bullet);
    }

    private void FixedUpdate()
    {
        transform.Translate(_direction * _moveSpeed * Time.deltaTime);
    }

    // 수명이 다하면 돌려보낸다. (맞추지 못한 투사체가 영원히 남지 않도록)
    private void Update()
    {
        _lifeTime -= Time.deltaTime;
        if (_lifeTime <= 0f)
        {
            Release();
        }
    }

    private void OnTriggerEnter(Collider collider)
    {
        // 같은 물리 단계에서 이미 돌려보낸 투사체가 한 번 더 맞히지 않도록 막는다.
        if (_remainPierce <= 0)
        {
            return;
        }

        if (!TryDamage(collider, _damage))
        {
            return;
        }

        _remainPierce--;
        if (_remainPierce <= 0)
        {
            Release();
        }
    }

    // 맞은 대상에 피해를 주고, 피해를 줄 수 있는 대상이었으면 true 를 돌려준다.
    // 피해는 공통 계약(IDamageable) 하나로 전달한다.
    private static bool TryDamage(Collider collider, float damage)
    {
        // 플레이어도 IDamageable 을 구현하게 되므로, 자기 투사체에 맞지 않도록 제외한다.
        if (collider.CompareTag("Player"))
        {
            return false;
        }

        if (collider.TryGetComponent(out IDamageable damageable))
        {
            damageable.TakeDamage(damage);
            return true;
        }

        // 임시: 몬스터(MonsterBase)가 아직 IDamageable 을 구현하지 않아서 직접 호출한다.
        // MonsterBase 가 IDamageable 을 구현하면 이 분기는 지운다.
        if (collider.TryGetComponent(out MonsterBase monster))
        {
            monster.TakeDamage(damage);
            return true;
        }

        return false;
    }

    private void Release()
    {
        PooledObject.ReleaseOrDestroy(gameObject);
    }
}
