using UnityEngine;

/// <summary>
/// 횡이동: 타깃을 바라본 채로 좌/우 옆으로 이동한다. 일정 시간마다 방향을 무작위로 바꾼다.
/// 현재 방향과 전환 타이머를 가지므로 몬스터마다 인스턴스를 따로 만든다.
/// </summary>
public sealed class StrafeMovementStrategy : IMovementStrategy
{
    private readonly float _minSwitchTime;
    private readonly float _maxSwitchTime;

    private float _side = 1f; // 1: 오른쪽, -1: 왼쪽
    private float _timer;

    public StrafeMovementStrategy(float minSwitchTime, float maxSwitchTime)
    {
        _minSwitchTime = Mathf.Max(0.1f, minSwitchTime);
        _maxSwitchTime = Mathf.Max(_minSwitchTime, maxSwitchTime);
    }

    public void Move(Transform mover, Vector3 direction, float speed, float deltaTime)
    {
        if (!MovementUtility.TryGetHorizontalDirection(direction, out Vector3 toTarget)) return;

        _timer -= deltaTime;
        if (_timer <= 0f)
        {
            _side = Random.value < 0.5f ? -1f : 1f;
            _timer = Random.Range(_minSwitchTime, _maxSwitchTime);
        }

        mover.rotation = Quaternion.LookRotation(toTarget);

        // 타깃 방향에 수직인 수평 방향 (위쪽 축과 외적)
        Vector3 sideDirection = Vector3.Cross(Vector3.up, toTarget) * _side;
        mover.position += sideDirection * speed * deltaTime;
    }
}
