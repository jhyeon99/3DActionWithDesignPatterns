using UnityEngine;

// 투사체 하나를 만들 때 필요한 값 묶음. 발사하는 쪽은 이 값만 채워 ProjectileFactory 에 넘긴다.
public readonly struct ProjectileSpawnInfo
{
    public readonly Vector3 Position;
    public readonly Vector3 Direction;
    public readonly float Speed;
    public readonly float LifeTime;
    public readonly float Damage;
    public readonly int Pierce;

    public ProjectileSpawnInfo(Vector3 position, Vector3 direction, float speed, float lifeTime, float damage, int pierce)
    {
        Position = position;
        Direction = direction;
        Speed = speed;
        LifeTime = lifeTime;
        Damage = damage;
        Pierce = pierce;
    }
}
