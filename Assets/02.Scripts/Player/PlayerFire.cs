using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(PlayerStat))]
public class PlayerFire : MonoBehaviour
{
    // 자체 ProjectileFactory 에 등록할 투사체 ID
    private const string BulletId = "Bullet";

    [Header("투사체")]
    [FormerlySerializedAs("BulletPrefab")]
    [SerializeField] private GameObject _bulletPrefab;

    [Tooltip("게임 시작 시 미리 만들어 둘 투사체 수")]
    [Min(0)]
    [SerializeField] private int _bulletPrewarm = 30;

    [Header("공격 속도")]
    [FormerlySerializedAs("IsAttackSpeedBuff")]
    [SerializeField] private bool _isAttackSpeedBuff;
    [FormerlySerializedAs("IsAttackSpeedDebuff")]
    [SerializeField] private bool _isAttackSpeedDebuff;

    [Header("관통")]
    [FormerlySerializedAs("IsPierceBuff")]
    [SerializeField] private bool _isPierceBuff;

    [Header("치명타")]
    [FormerlySerializedAs("IsCritBuff")]
    [SerializeField] private bool _isCritBuff;

    private float _fireTimer = 0f; // 발사 쿨다운 누적 시간

    private Player _player;
    private PlayerStat _stat;
    private ProjectileFactory _projectileFactory; // 투사체 생성은 팩토리에 맡긴다. (처음 발사할 때 만든다)

    // 디버그 표시용 읽기 전용 값
    public float Damage => _stat.Damage;
    public float AttackSpeedBonus => _stat.AttackSpeedBonus;
    public bool IsAttackSpeedBuff => _isAttackSpeedBuff;
    public bool IsPierceBuff => _isPierceBuff;
    public bool IsCritBuff => _isCritBuff;

    private void Awake()
    {
        _player = GetComponent<Player>();
        _stat = PlayerStat.GetOrAdd(gameObject);
    }

    // 첫 발사 때 투사체를 몰아서 만들며 끊기지 않도록 시작할 때 미리 만든다.
    private void Start()
    {
        EnsureProjectileFactory();
    }

    private void Update()
    {
        // 기절 중에는 발사 불가
        if (_player != null && _player.IsStunned)
        {
            return;
        }

        bool attackSlowed = _isAttackSpeedDebuff || (_player != null && _player.IsAttackSlowed);
        float attackSpeed = (_isAttackSpeedBuff ? _stat.AttackSpeedBuffRate : 1) *
                            (attackSlowed ? _stat.AttackSpeedDebuffRate : 1) *
                            _stat.AttackSpeedBonus;
        _fireTimer += Time.deltaTime * attackSpeed;
        if (_fireTimer >= _stat.FireRate)
        {
            Fire();
            _fireTimer -= _stat.FireRate;
        }
    }

    private void Fire()
    {
        Vector3 direction = FindTargetDirection();
        float damage = BuildDamage();
        int remainPierce = _isPierceBuff ? _stat.PierceCount : 1;

        SpawnBullet(direction, damage, remainPierce);
    }

    // 가장 가까운 몬스터 쪽 방향(수평)을 구한다. 몬스터가 없으면 정면으로 쏜다.
    private Vector3 FindTargetDirection()
    {
        float minDistance = float.MaxValue;
        Vector3 targetPosition = Vector3.zero;

        FindClosest(FindObjectsByType<NormalMonster>(FindObjectsSortMode.None), ref minDistance, ref targetPosition);
        FindClosest(FindObjectsByType<DashMonster>(FindObjectsSortMode.None), ref minDistance, ref targetPosition);
        FindClosest(FindObjectsByType<DebuffMonster>(FindObjectsSortMode.None), ref minDistance, ref targetPosition);

        Vector3 direction = minDistance == float.MaxValue ? transform.forward : targetPosition - transform.position;
        direction.y = 0;
        direction.Normalize();
        return direction;
    }

    // monsters 중 minDistance 보다 가까운 몬스터가 있으면 거리와 위치를 갱신한다. (y축은 무시)
    private void FindClosest<T>(T[] monsters, ref float minDistance, ref Vector3 targetPosition) where T : Component
    {
        foreach (T monster in monsters)
        {
            Vector3 offset = monster.transform.position - transform.position;
            float distance = Mathf.Sqrt(offset.x * offset.x + offset.z * offset.z);
            if (distance < minDistance)
            {
                minDistance = distance;
                targetPosition = monster.transform.position;
            }
        }
    }

    // 치명타 버프가 있으면 확률에 따라 치명타 배율을 곱한다.
    private float BuildDamage()
    {
        float critTrial = Random.Range(0f, 1f);
        return _stat.Damage * (_isCritBuff ? (_stat.CritChance >= critTrial ? _stat.CritMultiplier : 1) : 1);
    }

    // 투사체를 직접 Instantiate 하지 않고 팩토리에 ID 와 값만 넘긴다.
    private void SpawnBullet(Vector3 direction, float damage, int remainPierce)
    {
        EnsureProjectileFactory();

        var info = new ProjectileSpawnInfo(transform.position, direction, _stat.BulletSpeed, _stat.BulletLifeTime,
            damage, remainPierce);
        _projectileFactory.Create(BulletId, info);
    }

    // 팩토리가 없으면 현재 투사체 프리팹으로 만든다. (미리 만들어 두는 투사체도 이때 생성된다)
    private void EnsureProjectileFactory()
    {
        if (_projectileFactory == null)
        {
            _projectileFactory = new ProjectileFactory(new[] { new PrefabEntry(BulletId, _bulletPrefab, _bulletPrewarm) });
        }
    }

    // 증강: 공격 속도 +rate
    public void UpgradeAttackSpeed(float rate)
    {
        _stat.UpgradeAttackSpeed(rate);
    }

    // 증강: 공격력 +rate (기본값 대비 누적)
    public void UpgradeDamage(float rate)
    {
        _stat.UpgradeDamage(rate);
    }

    public void ResetStats()
    {
        _stat.ResetAttackBonus();
        _fireTimer = 0f;
    }

    // 임시 버프 토글 (디버그 단축키용)
    public void SetAttackSpeedBuff(bool isOn)
    {
        _isAttackSpeedBuff = isOn;
    }

    public void SetPierceBuff(bool isOn)
    {
        _isPierceBuff = isOn;
    }

    public void SetCritBuff(bool isOn)
    {
        _isCritBuff = isOn;
    }

    // 테스트 씬 생성기에서 투사체 프리팹을 지정할 때 사용
    public void SetBulletPrefab(GameObject bulletPrefab)
    {
        _bulletPrefab = bulletPrefab;
        _projectileFactory = null; // 다음 발사 때 새 프리팹으로 팩토리를 다시 만든다.
    }
}