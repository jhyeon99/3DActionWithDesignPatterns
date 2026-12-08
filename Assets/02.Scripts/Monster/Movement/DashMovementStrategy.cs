using UnityEngine;

/// <summary>
/// 돌진: 도착 위치까지 일직선으로 빠르게 이동한다 (도착 위치를 지나치지 않음).
/// direction 에는 타깃이 아니라 "도착 위치 - 현재 위치" 를 넘긴다. 도착 위치 확정과 종료 판단은 State 가 맡는다.
/// 실행 상태를 저장하지 않으므로 같은 인스턴스를 재사용해도 된다.
/// </summary>
public sealed class DashMovementStrategy : IMovementStrategy
{
    public void Move(Transform mover, Vector3 direction, float speed, float deltaTime)
    {
        MovementUtility.Face(mover, direction);

        Vector3 position = mover.position;
        mover.position = Vector3.MoveTowards(position, position + direction, speed * deltaTime);
    }
}
