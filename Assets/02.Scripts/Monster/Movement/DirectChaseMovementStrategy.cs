using UnityEngine;

/// <summary>
/// 타깃 방향으로 곧장 다가가는 기본 추적 이동 (기존 MonsterBase.MoveTowardTarget 의 계산을 그대로 옮김).
/// 정규화 후 y 성분 제거 -> 수평 방향을 바라봄 -> 로컬 정면으로 speed * deltaTime 만큼 이동.
/// 실행 상태를 저장하지 않으므로 같은 인스턴스를 매 프레임 재사용한다.
/// </summary>
public sealed class DirectChaseMovementStrategy : IMovementStrategy
{
    public void Move(Transform mover, Vector3 direction, float speed, float deltaTime)
    {
        Vector3 moveDirection = direction.normalized;
        moveDirection.y = 0f;

        // 수평 방향이 0 에 가까우면(타깃 바로 위/아래 등) 잘못된 회전을 막기 위해 이동하지 않는다
        if (moveDirection.sqrMagnitude < 0.0001f) return;

        mover.rotation = Quaternion.LookRotation(moveDirection);
        mover.Translate(
            Vector3.forward * speed * deltaTime,
            Space.Self
        );
    }
}
