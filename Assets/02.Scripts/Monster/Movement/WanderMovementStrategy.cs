using UnityEngine;

/// <summary>
/// 배회: 기준 위치(Home) 주변 반경 안의 임의 지점으로 걸어가고, 도착하면 잠시 멈췄다가 다음 지점을 고른다.
/// 타깃 방향(direction)은 사용하지 않는다.
/// 목표 지점과 대기 타이머를 가지므로 몬스터마다 인스턴스를 따로 만든다.
/// </summary>
public sealed class WanderMovementStrategy : IMovementStrategy
{
    private const float ArriveDistance = 0.3f;

    private readonly float _radius;
    private readonly float _minIdleTime;
    private readonly float _maxIdleTime;
    private readonly float _maxMoveTime; // 막혀서 도착하지 못해도 다음 지점을 고르도록 하는 제한 시간

    private Vector3 _home;
    private bool _hasHome;
    private Vector3 _destination;
    private bool _isMoving;
    private float _timer; // 이동 중: 남은 이동 제한 시간, 대기 중: 남은 대기 시간

    public WanderMovementStrategy(float radius, float minIdleTime, float maxIdleTime, float maxMoveTime = 5f)
    {
        _radius = Mathf.Max(0f, radius);
        _minIdleTime = Mathf.Max(0f, minIdleTime);
        _maxIdleTime = Mathf.Max(_minIdleTime, maxIdleTime);
        _maxMoveTime = Mathf.Max(0.1f, maxMoveTime);
    }

    // 배회 기준 위치를 정하고 즉시 새 지점을 고르게 한다. 지정하지 않으면 첫 Move 의 위치를 사용한다.
    public void SetHome(Vector3 home)
    {
        _home = home;
        _hasHome = true;
        _isMoving = false;
        _timer = 0f;
    }

    public void Move(Transform mover, Vector3 direction, float speed, float deltaTime)
    {
        if (!_hasHome)
        {
            SetHome(mover.position);
        }

        _timer -= deltaTime;

        if (!_isMoving)
        {
            if (_timer > 0f) return;
            PickDestination(mover.position);
        }

        Vector3 toDestination = _destination - mover.position;
        toDestination.y = 0f;

        if (toDestination.magnitude <= ArriveDistance || _timer <= 0f)
        {
            _isMoving = false;
            _timer = Random.Range(_minIdleTime, _maxIdleTime);
            return;
        }

        if (!MovementUtility.TryGetHorizontalDirection(toDestination, out Vector3 moveDirection)) return;

        mover.rotation = Quaternion.LookRotation(moveDirection);
        // 목표 지점을 지나치지 않도록 남은 거리로 이동량을 제한한다
        float step = Mathf.Min(speed * deltaTime, toDestination.magnitude);
        mover.position += moveDirection * step;
    }

    private void PickDestination(Vector3 currentPosition)
    {
        Vector2 offset = Random.insideUnitCircle * _radius;
        _destination = new Vector3(_home.x + offset.x, currentPosition.y, _home.z + offset.y);
        _isMoving = true;
        _timer = _maxMoveTime;
    }
}
