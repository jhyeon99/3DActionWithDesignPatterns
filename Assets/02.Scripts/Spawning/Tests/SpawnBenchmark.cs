using System;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

// 풀링 전후 비교용 측정기. 씬에 배치하지 않아도 실행 시 자동 생성된다.
// F10: 몬스터 50마리를 소환(DebugOverlay 의 F5 와 같은 방식)하고 60초 동안 측정한 뒤 Docs/Benchmarks 에 결과를 저장한다.
// 증강 선택 창 등으로 일시정지(timeScale 0)된 시간은 측정에서 뺀다.
// GameManager 와 DebugStats 만 사용하므로, 풀링 적용 전 코드(develop)에 이 파일만 복사해도 같은 방식으로 기준선을 잴 수 있다.
public class SpawnBenchmark : MonoBehaviour
{
    private const KeyCode StartKey = KeyCode.F10;
    private const int SpawnCount = 50;
    private const float Duration = 60f;

    private static readonly StatKind[] Kinds = (StatKind[])Enum.GetValues(typeof(StatKind));

    private readonly int[] _createdAtStart = new int[Kinds.Length];
    private readonly int[] _destroyedAtStart = new int[Kinds.Length];

    private bool _isRunning;
    private float _elapsed;
    private int _frames;
    private float _worstMs;
    private int _gcAtStart;
    private long _allocatedBytes;
    private ProfilerRecorder _gcAllocRecorder;
    private string _lastResult = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (FindFirstObjectByType<SpawnBenchmark>() != null)
        {
            return;
        }

        GameObject benchmark = new GameObject("SpawnBenchmark");
        DontDestroyOnLoad(benchmark);
        benchmark.AddComponent<SpawnBenchmark>();
    }

    private void OnEnable()
    {
        _gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
    }

    private void OnDisable()
    {
        _gcAllocRecorder.Dispose();
    }

    private void Update()
    {
        if (!_isRunning)
        {
            if (Input.GetKeyDown(StartKey))
            {
                Begin();
            }

            return;
        }

        // 일시정지 중인 프레임은 비교 대상이 아니므로 세지 않는다.
        if (Time.timeScale <= 0f)
        {
            return;
        }

        float deltaMs = Time.unscaledDeltaTime * 1000f;
        _elapsed += Time.unscaledDeltaTime;
        _frames++;
        _worstMs = Mathf.Max(_worstMs, deltaMs);
        if (_gcAllocRecorder.Valid)
        {
            _allocatedBytes += _gcAllocRecorder.LastValue;
        }

        if (_elapsed >= Duration)
        {
            Finish();
        }
    }

    private void Begin()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || gameManager.MonsterPrefabs == null || gameManager.MonsterPrefabs.Length == 0 ||
            gameManager.SpawnPoints == null || gameManager.SpawnPoints.Length == 0)
        {
            _lastResult = "측정 실패: GameManager 또는 몬스터 프리팹/스폰 포인트가 없습니다.";
            Debug.LogWarning($"[SpawnBenchmark] {_lastResult}");
            return;
        }

        for (int i = 0; i < Kinds.Length; i++)
        {
            _createdAtStart[i] = DebugStats.Created[(int)Kinds[i]];
            _destroyedAtStart[i] = DebugStats.Destroyed[(int)Kinds[i]];
        }

        _gcAtStart = GC.CollectionCount(0);
        _elapsed = 0f;
        _frames = 0;
        _worstMs = 0f;
        _allocatedBytes = 0;
        _isRunning = true;

        for (int i = 0; i < SpawnCount; i++)
        {
            gameManager.SpawnMonster(UnityEngine.Random.Range(0, gameManager.MonsterPrefabs.Length),
                UnityEngine.Random.Range(0, gameManager.SpawnPoints.Length));
        }

        DebugStats.Log($"Benchmark start: spawn x{SpawnCount}, {Duration:0}s");
    }

    private void Finish()
    {
        _isRunning = false;

        string report = BuildReport();
        string path = SaveReport(report);

        _lastResult = $"측정 완료: {path}";
        Debug.Log($"[SpawnBenchmark] 결과를 저장했습니다: {path}\n{report}");
    }

    private string BuildReport()
    {
        float averageFps = _frames / Mathf.Max(0.0001f, _elapsed);
        float gcPerSecond = (GC.CollectionCount(0) - _gcAtStart) / Mathf.Max(0.0001f, _elapsed);

        var builder = new StringBuilder();
        builder.AppendLine("# Spawn Benchmark");
        builder.AppendLine();
        builder.AppendLine($"- 측정 시각: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        builder.AppendLine($"- 브랜치: {ReadGitBranch()}");
        builder.AppendLine($"- 씬: {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        builder.AppendLine($"- 조건: 몬스터 {SpawnCount}마리 소환 후 {Duration:0}초 (일시정지 시간 제외)");
        builder.AppendLine();
        builder.AppendLine("| 지표 | 값 |");
        builder.AppendLine("|---|---|");
        builder.AppendLine($"| 평균 FPS | {averageFps:0.0} |");
        builder.AppendLine($"| worst ms | {_worstMs:0.0} |");
        builder.AppendLine($"| GC/s (Gen0 수집 횟수) | {gcPerSecond:0.00} |");
        builder.AppendLine(_gcAllocRecorder.Valid
            ? $"| GC 할당 KB/s | {_allocatedBytes / 1024f / Mathf.Max(0.0001f, _elapsed):0.0} |"
            : "| GC 할당 KB/s | 측정 불가 |");
        builder.AppendLine();
        builder.AppendLine("| 종류 | created | destroyed |");
        builder.AppendLine("|---|---|---|");
        for (int i = 0; i < Kinds.Length; i++)
        {
            int created = DebugStats.Created[(int)Kinds[i]] - _createdAtStart[i];
            int destroyed = DebugStats.Destroyed[(int)Kinds[i]] - _destroyedAtStart[i];
            builder.AppendLine($"| {Kinds[i]} | {created} | {destroyed} |");
        }

        return builder.ToString();
    }

    // 에디터에서는 프로젝트의 Docs/Benchmarks, 빌드에서는 persistentDataPath 에 저장한다.
    private static string SaveReport(string report)
    {
        string folder = Application.isEditor
            ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "Docs", "Benchmarks")
            : Path.Combine(Application.persistentDataPath, "Benchmarks");
        Directory.CreateDirectory(folder);

        string path = Path.Combine(folder, $"benchmark_{DateTime.Now:yyyyMMdd_HHmmss}.md");
        File.WriteAllText(path, report, Encoding.UTF8);
        return path;
    }

    // 결과 파일에 어느 코드로 잰 것인지 남기기 위해 현재 브랜치 이름을 읽는다. (에디터 전용)
    private static string ReadGitBranch()
    {
        try
        {
            string gitPath = Path.Combine(Path.GetDirectoryName(Application.dataPath), ".git");

            // git worktree 에서는 .git 이 폴더가 아니라 실제 위치를 가리키는 파일이다.
            if (File.Exists(gitPath))
            {
                string pointer = File.ReadAllText(gitPath).Trim();
                gitPath = pointer.StartsWith("gitdir:") ? pointer.Substring(7).Trim() : gitPath;
            }

            string head = File.ReadAllText(Path.Combine(gitPath, "HEAD")).Trim();
            return head.StartsWith("ref: refs/heads/") ? head.Substring(16) : head;
        }
        catch (Exception)
        {
            return "알 수 없음";
        }
    }

    private void OnGUI()
    {
        string text = _isRunning
            ? $"Benchmark {_elapsed:0}/{Duration:0}s"
            : string.IsNullOrEmpty(_lastResult) ? "" : _lastResult;

        if (text.Length > 0)
        {
            GUI.Label(new Rect(10f, Screen.height - 30f, 900f, 24f), text);
        }
    }
}
