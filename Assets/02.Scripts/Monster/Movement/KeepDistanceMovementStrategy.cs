using UnityEngine;

/// <summary>
/// 거리 유지: 타깃을 바라본 채로 [minDistance, maxDistance] 구간 안에 머문다.
/// 너무 멀면 다가가고, 너무 가까우면 뒷걸음질한다.
/// 구간 안에 있을 때의 이동은 inRangeStrategy 에 위임한다 (예: 횡이동). 없으면 제자리에서 타깃만 바라본다.
/// </summary>
public sealed class KeepDistanceMovementStrategy : IMovementStrategy
{
    private readonly float _minDistance;
    private readonly float _maxDistance;
    private readonly IMovementStrategy _inRangeStrategy;

    public KeepDistanceMovementStrategy(float minDistance, float maxDistance, IMovementStrategy inRangeStrategy = null)
    {
        _minDistance = Mathf.Max(0f, minDistance);
        _maxDistance = Mathf.Max(_minDistance, maxDistance);
        _inRangeStrategy = inRangeStrategy;
    }

    public void Move(Transform mover, Vector3 direction, float speed, float deltaTime)
    {
        if (!MovementUtility.TryGetHorizontalDirection(direction, out Vector3 toTarget)) return;

        Vector3 horizontal = direction;
        horizontal.y = 0f;
        float distance = horizontal.magnitude;

        if (distance > _maxDistance)
        {
            mover.rotation = Quaternion.LookRotation(toTarget);
            // 구간 경계를 넘어서까지 다가가지 않도록 이동량을 제한
            mover.position += toTarget * Mathf.Min(speed * deltaTime, distance - _maxDistance);
        }
        else if (distance < _minDistance)
        {
            mover.rotation = Quaternion.LookRotation(toTarget);
            mover.position -= toTarget * Mathf.Min(speed * deltaTime, _minDistance - distance);
        }
        else if (_inRangeStrategy != null)
        {
            _inRangeStrategy.Move(mover, direction, speed, deltaTime);
        }
        else
        {
            mover.rotation = Quaternion.LookRotation(toTarget);
        }
    }
}
