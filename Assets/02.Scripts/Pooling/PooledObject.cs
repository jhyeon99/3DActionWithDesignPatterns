using System;
using UnityEngine;

// Pool<T> 가 만든 인스턴스에 자동으로 붙는 반환 손잡이.
// 인스턴스 쪽에서는 자기가 어느 풀에 속하는지 몰라도 Release() 한 번으로 풀에 돌아갈 수 있다.
[DisallowMultipleComponent]
public sealed class PooledObject : MonoBehaviour
{
    private Action _release; // 자기 풀의 Return 을 호출한다.
    private Action _forget; // 파괴될 때 풀의 사용 중 목록에서 자기를 지운다.

    // 풀이 만든 인스턴스인지 여부. 풀 밖에서 Instantiate 된 경우 false 다.
    public bool IsPooled => _release != null;

    // 풀로 돌려보낸다. 풀이 만든 인스턴스가 아니면 파괴한다.
    public void Release()
    {
        if (_release == null)
        {
            Destroy(gameObject);
            return;
        }

        _release();
    }

    // 풀에서 만든 오브젝트면 풀로 돌려보내고, 아니면 파괴한다.
    // 기존 코드의 Destroy(gameObject) 를 이 호출로 바꾸면 풀링 여부와 상관없이 안전하게 동작한다.
    public static void ReleaseOrDestroy(GameObject target)
    {
        if (target == null)
        {
            return;
        }

        if (target.TryGetComponent(out PooledObject pooled) && pooled.IsPooled)
        {
            pooled.Release();
            return;
        }

        Destroy(target);
    }

    // Pool<T> 만 호출한다.
    internal void Bind(Action release, Action forget)
    {
        _release = release;
        _forget = forget;
    }

    // 풀을 거치지 않고 Destroy 되더라도 풀이 파괴된 인스턴스를 계속 들고 있지 않도록 알린다.
    private void OnDestroy()
    {
        _forget?.Invoke();
        _release = null;
        _forget = null;
    }
}
