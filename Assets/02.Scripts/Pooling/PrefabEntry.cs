using UnityEngine;

// 팩토리에 등록하는 프리팹 한 종류. 인스펙터에서 ID, 프리팹, 미리 만들어 둘 개수를 지정한다.
[System.Serializable]
public class PrefabEntry
{
    [Tooltip("팩토리에 이 프리팹을 요청할 때 쓰는 ID")]
    [SerializeField] private string _id;

    [SerializeField] private GameObject _prefab;

    [Tooltip("게임 시작 시 미리 만들어 둘 개수")]
    [Min(0)]
    [SerializeField] private int _prewarm;

    public string Id => _id;
    public GameObject Prefab => _prefab;
    public int Prewarm => _prewarm;

    public PrefabEntry()
    {
    }

    // 테스트 코드에서 인스펙터 없이 등록할 때 사용한다.
    public PrefabEntry(string id, GameObject prefab, int prewarm)
    {
        _id = id;
        _prefab = prefab;
        _prewarm = prewarm;
    }
}
