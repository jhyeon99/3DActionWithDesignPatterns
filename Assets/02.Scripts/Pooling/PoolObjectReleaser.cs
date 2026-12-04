using UnityEngine;

// IObjectReleaser 구현. 풀에서 만든 오브젝트면 풀로 돌려보내고, 아니면 파괴한다.
// 풀 밖에서 Instantiate 된 오브젝트에도 안전하므로, 서비스가 등록되지 않은 씬의 기본값으로도 쓴다.
public class PoolObjectReleaser : IObjectReleaser
{
    public void Release(GameObject target)
    {
        PooledObject.ReleaseOrDestroy(target);
    }
}
