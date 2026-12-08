using UnityEngine;

// IExpDropper 의 기본 구현. 풀 없이 기존 코드와 똑같이 Instantiate 한다.
// ExpSpawner 가 등록되지 않은 씬에서도 몬스터가 같은 호출로 동작하도록 대신 쓰는 용도다.
public class LegacyExpDropper : IExpDropper
{
    private readonly GameObject _expPrefab;

    public LegacyExpDropper(GameObject expPrefab)
    {
        _expPrefab = expPrefab;
    }

    public void Drop(Vector3 position, int count)
    {
        if (_expPrefab == null)
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            Object.Instantiate(_expPrefab, position, Quaternion.identity);
        }
    }
}
