using UnityEngine;

// 다 쓴 오브젝트를 치우는 계약. 김민석(Pool)이 구현한다.
// Destroy(gameObject) 대신 이 계약을 호출하면, 풀에서 만든 오브젝트는 풀로 돌아가고 아니면 파괴된다.
// 구현: PoolObjectReleaser
public interface IObjectReleaser
{
    void Release(GameObject target);
}
