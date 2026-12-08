using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 오브젝트 풀과 팩토리(ProjectileFactory / EnemyFactory)만 따로 확인하는 테스트 씬을 만든다.
// 메뉴: Tools > Build Pool Test Scene
public static class PoolTestSceneBuilder
{
    private const string ScenePath = "Assets/01.Scenes/Test_Pool.unity";
    private const string BulletPrefabPath = "Assets/03.Prefabs/PF_PlayerBullet.prefab";
    private const string GroundMaterialPath = "Assets/09.Materials/GroundMaterial.mat";
    private const string ExpPrefabPath = "Assets/03.Prefabs/Exp.prefab";
    private const string ExpId = "Exp";

    // 팩토리에 등록할 적 ID 와 프리팹
    private static readonly string[] EnemyIds = { "Normal", "Dash", "Debuff" };
    private static readonly string[] EnemyPrefabPaths =
    {
        "Assets/03.Prefabs/NormalMonster.prefab",
        "Assets/03.Prefabs/DashMonster.prefab",
        "Assets/03.Prefabs/DebuffMonster.prefab",
    };

    private const string BulletId = "Bullet";
    private const string BigBulletId = "BigBullet";

    private const float ArenaHalfSize = 30f;
    private const float SpawnRadius = 20f;
    private const int SpawnPointCount = 8;

    [MenuItem("Tools/Build Pool Test Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        BuildScene();
    }

    // 배치 모드(-executeMethod)에서도 쓸 수 있도록 저장 확인 창 없이 만든다.
    public static void BuildScene()
    {
        GameObject bulletPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BulletPrefabPath);
        if (bulletPrefab == null)
        {
            Debug.LogError($"[PoolTestSceneBuilder] 투사체 프리팹이 없습니다: {BulletPrefabPath}");
            return;
        }

        GameObject expPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExpPrefabPath);
        if (expPrefab == null)
        {
            Debug.LogError($"[PoolTestSceneBuilder] 경험치 구슬 프리팹이 없습니다: {ExpPrefabPath}");
            return;
        }

        GameObject[] enemyPrefabs = new GameObject[EnemyPrefabPaths.Length];
        for (int i = 0; i < enemyPrefabs.Length; i++)
        {
            enemyPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPaths[i]);
            if (enemyPrefabs[i] == null)
            {
                Debug.LogError($"[PoolTestSceneBuilder] 적 프리팹이 없습니다: {EnemyPrefabPaths[i]}");
                return;
            }
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateLight();
        CreateArena();
        CreateCamera();
        CreateFakePlayer();
        GameObject bigBulletTemplate = CreateBigBulletTemplate();
        Transform[] spawnPoints = CreateSpawnPoints();

        ProjectileSpawner projectileSpawner = CreateProjectileSpawner(bulletPrefab, bigBulletTemplate);
        EnemySpawner enemySpawner = CreateEnemySpawner(enemyPrefabs, spawnPoints);
        ExpSpawner expSpawner = CreateExpSpawner(expPrefab);
        CreateTester(projectileSpawner, enemySpawner, expSpawner);

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log($"[PoolTestSceneBuilder] {ScenePath} 를 만들었습니다.");
    }

    private static void CreateLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    // SpawnPositionFinder 가 지면을 레이로 찾으므로 콜라이더가 있는 바닥이 필요하다.
    private static void CreateArena()
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Floor";
        floor.transform.localScale = new Vector3(ArenaHalfSize * 2f / 10f, 1f, ArenaHalfSize * 2f / 10f);

        Material ground = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (ground != null)
        {
            floor.GetComponent<MeshRenderer>().sharedMaterial = ground;
        }
    }

    // 아레나 전체가 보이도록 위에서 내려다본다. (몬스터가 Camera.main 을 사용한다)
    private static void CreateCamera()
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 55f, 0f);
        cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
        cameraObject.AddComponent<AudioListener>();
    }

    // 몬스터와 경험치 구슬이 "Player" 태그를 찾으므로 추적 대상만 둔다.
    // 콜라이더가 없어 몬스터의 공격(Player.TakeDamage)은 일어나지 않는다.
    private static void CreateFakePlayer()
    {
        GameObject fakePlayer = new GameObject("FakePlayer");
        fakePlayer.tag = "Player";
        fakePlayer.transform.position = new Vector3(0f, 1f, 0f);
    }

    // 다른 ID 로 다른 투사체가 나오는지 보기 위한 두 번째 투사체. 씬 안의 비활성 오브젝트를 원본으로 쓴다.
    private static GameObject CreateBigBulletTemplate()
    {
        GameObject root = new GameObject("Templates");

        GameObject template = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        template.name = "BigBulletTemplate";
        template.transform.SetParent(root.transform);
        template.transform.localScale = Vector3.one * 1.2f;
        template.AddComponent<PlayerBullet>();
        template.SetActive(false);

        return template;
    }

    private static Transform[] CreateSpawnPoints()
    {
        GameObject root = new GameObject("SpawnPoints");
        Transform[] points = new Transform[SpawnPointCount];

        for (int i = 0; i < SpawnPointCount; i++)
        {
            float angle = Mathf.PI * 2f * i / SpawnPointCount;
            GameObject point = new GameObject($"SpawnPoint_{i}");
            point.transform.SetParent(root.transform);
            point.transform.position = new Vector3(Mathf.Cos(angle) * SpawnRadius, 1f, Mathf.Sin(angle) * SpawnRadius);
            points[i] = point.transform;
        }

        return points;
    }

    private static ProjectileSpawner CreateProjectileSpawner(GameObject bulletPrefab, GameObject bigBulletTemplate)
    {
        ProjectileSpawner spawner = new GameObject("ProjectileSpawner").AddComponent<ProjectileSpawner>();

        var serialized = new SerializedObject(spawner);
        SerializedProperty entries = serialized.FindProperty("_projectiles");
        entries.arraySize = 2;
        SetEntry(entries.GetArrayElementAtIndex(0), BulletId, bulletPrefab, 100);
        SetEntry(entries.GetArrayElementAtIndex(1), BigBulletId, bigBulletTemplate, 0);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return spawner;
    }

    private static EnemySpawner CreateEnemySpawner(GameObject[] enemyPrefabs, Transform[] spawnPoints)
    {
        EnemySpawner spawner = new GameObject("EnemySpawner").AddComponent<EnemySpawner>();

        var serialized = new SerializedObject(spawner);
        SerializedProperty entries = serialized.FindProperty("_enemies");
        entries.arraySize = enemyPrefabs.Length;
        for (int i = 0; i < enemyPrefabs.Length; i++)
        {
            SetEntry(entries.GetArrayElementAtIndex(i), EnemyIds[i], enemyPrefabs[i], 0);
        }

        SerializedProperty points = serialized.FindProperty("_spawnPoints");
        points.arraySize = spawnPoints.Length;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            points.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
        }

        // 테스트 카메라가 아레나 전체를 보므로 시야 밖 조건은 끈다.
        serialized.FindProperty("_positionFinder").FindPropertyRelative("_outsideView").boolValue = false;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return spawner;
    }

    private static ExpSpawner CreateExpSpawner(GameObject expPrefab)
    {
        ExpSpawner spawner = new GameObject("ExpSpawner").AddComponent<ExpSpawner>();

        var serialized = new SerializedObject(spawner);
        SerializedProperty entries = serialized.FindProperty("_expOrbs");
        entries.arraySize = 1;
        SetEntry(entries.GetArrayElementAtIndex(0), ExpId, expPrefab, 20);
        serialized.FindProperty("_defaultExpId").stringValue = ExpId;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return spawner;
    }

    private static void CreateTester(ProjectileSpawner projectileSpawner, EnemySpawner enemySpawner, ExpSpawner expSpawner)
    {
        GameObject testerObject = new GameObject("PoolSpawnTester");
        testerObject.transform.position = new Vector3(0f, 1f, 0f);
        PoolSpawnTester tester = testerObject.AddComponent<PoolSpawnTester>();

        var serialized = new SerializedObject(tester);
        serialized.FindProperty("_projectileSpawner").objectReferenceValue = projectileSpawner;
        serialized.FindProperty("_enemySpawner").objectReferenceValue = enemySpawner;
        serialized.FindProperty("_expSpawner").objectReferenceValue = expSpawner;

        SerializedProperty projectileIds = serialized.FindProperty("_projectileIds");
        projectileIds.arraySize = 2;
        projectileIds.GetArrayElementAtIndex(0).stringValue = BulletId;
        projectileIds.GetArrayElementAtIndex(1).stringValue = BigBulletId;

        SerializedProperty enemyIds = serialized.FindProperty("_enemyIds");
        enemyIds.arraySize = EnemyIds.Length;
        for (int i = 0; i < EnemyIds.Length; i++)
        {
            enemyIds.GetArrayElementAtIndex(i).stringValue = EnemyIds[i];
        }

        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetEntry(SerializedProperty entry, string id, GameObject prefab, int prewarm)
    {
        entry.FindPropertyRelative("_id").stringValue = id;
        entry.FindPropertyRelative("_prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("_prewarm").intValue = prewarm;
    }
}
