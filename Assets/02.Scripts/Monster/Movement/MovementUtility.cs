using UnityEngine;

/// <summary>
/// 이동 전략들이 공통으로 쓰는 수평 방향 계산.
/// </summary>
public static class MovementUtility
{
    private const float MinSqrMagnitude = 0.0001f;

    // y 성분을 제거한 정규화 방향. 수평 성분이 0 에 가까우면(타깃 바로 위/아래 등) false.
    public static bool TryGetHorizontalDirection(Vector3 direction, out Vector3 horizontal)
    {
        horizontal = direction;
        horizontal.y = 0f;

        if (horizontal.sqrMagnitude < MinSqrMagnitude)
        {
            horizontal = Vector3.zero;
            return false;
        }

        horizontal.Normalize();
        return true;
    }

    // 수평 방향을 바라본다. 방향이 0 에 가까우면 회전하지 않는다.
    public static void Face(Transform mover, Vector3 direction)
    {
        if (TryGetHorizontalDirection(direction, out Vector3 horizontal))
        {
            mover.rotation = Quaternion.LookRotation(horizontal);
        }
    }
}
