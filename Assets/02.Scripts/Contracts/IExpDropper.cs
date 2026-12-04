using UnityEngine;

// 경험치 구슬을 떨어뜨리는 계약. 김민석(Factory/Pool)이 구현한다.
// 몬스터는 Instantiate(ExpPrefab) 대신 이 계약만 호출한다.
// 구현: ExpSpawner(풀 사용), LegacyExpDropper(기존과 같은 Instantiate)
public interface IExpDropper
{
    // position 에 경험치 구슬 count 개를 떨어뜨린다.
    void Drop(Vector3 position, int count);
}
