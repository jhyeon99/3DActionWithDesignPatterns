using UnityEngine;

/// <summary>
/// 도망: 타깃 반대 방향을 바라보고 달아난다.
/// 실행 상태를 저장하지 않으므로 같은 인스턴스를 재사용해도 된다.
/// </summary>
public sealed class FleeMovementStrategy : IMovementStrategy
{
    public void Move(Transform mover, Vector3 direction, float speed, float deltaTime)
    {
        if (!MovementUtility.TryGetHorizontalDirection(-direction, out Vector3 awayDirection)) return;

        mover.rotation = Quaternion.LookRotation(awayDirection);
        mover.Translate(Vector3.forward * speed * deltaTime, Space.Self);
    }
}
