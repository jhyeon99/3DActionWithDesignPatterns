using UnityEngine;

/// <summary>
/// 몬스터 추적 이동 전략.
/// 이번 프레임의 이동 계산(회전, 이동량)만 맡는다.
/// 타깃 검색, 이동 여부 판단, 상태 전환은 호출하는 쪽(MonsterBase / State)이 맡는다.
/// </summary>
public interface IMovementStrategy
{
    // mover: 움직일 Transform, direction: 타깃까지의 방향 벡터(정규화 전), speed: 초당 이동 속도
    void Move(Transform mover, Vector3 direction, float speed, float deltaTime);
}
