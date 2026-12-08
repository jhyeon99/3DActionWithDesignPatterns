using UnityEngine;

/// <summary>
/// 몬스터 이동 전략.
/// 이번 프레임의 이동 계산(회전, 이동량)만 맡는다.
/// 타깃 검색, 이동 여부 판단, 상태 전환은 호출하는 쪽(MonsterBase / State)이 맡는다.
/// 내부 타이머 등 실행 상태를 가지는 전략(배회, 횡이동)이 있으므로 인스턴스는 몬스터마다 따로 만든다.
/// </summary>
public interface IMovementStrategy
{
    // mover: 움직일 Transform
    // direction: 기준점까지의 방향 벡터(정규화 전). 보통 타깃까지, 돌진은 도착 위치까지. 배회는 사용하지 않는다.
    // speed: 초당 이동 속도
    void Move(Transform mover, Vector3 direction, float speed, float deltaTime);
}
