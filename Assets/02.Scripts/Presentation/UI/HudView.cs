using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 점수·경험치·레벨·경과 시간을 화면에 그리는 구독자. 게임 규칙은 모르고 이벤트와 서비스 값만 읽는다.
// GameManager(기본 순서 0)의 Update 뒤에 돌아야 같은 프레임의 경과 시간을 그리므로 실행 순서를 뒤로 미룬다.
[DefaultExecutionOrder(100)]
public class HudView : MonoBehaviour
{
    [Header("게임 UI")]
    [SerializeField] private TextMeshProUGUI currentTimeText; // 경과 시간
    [SerializeField] private TextMeshProUGUI experienceText; // 경험치
    [SerializeField] private TextMeshProUGUI scoreText; // 점수
    [SerializeField] private Slider experienceSlider; // 경험치 바
    [SerializeField] private TextMeshProUGUI levelText; // 레벨

    private IGameEventBus bus;
    private IScoreService scoreService;
    private IExperienceService experienceService;

    // 구독한 이벤트는 반드시 해제한다.
    private void OnEnable()
    {
        // GameBootstrap이 없는 씬에서 GameManager보다 먼저 켜져도 서비스를 꺼낼 수 있게 한다.
        GameBootstrap.RegisterDefaultServices();
        bus = ServiceLocator.Get<IGameEventBus>();
        scoreService = ServiceLocator.Get<IScoreService>();
        experienceService = ServiceLocator.Get<IExperienceService>();

        bus.Subscribe<ScoreChangedEvent>(HandleScoreChanged);
        bus.Subscribe<ExperienceChangedEvent>(HandleExperienceChanged);
        bus.Subscribe<LevelUpEvent>(HandleLevelUp);
        bus.Subscribe<GameStartedEvent>(HandleGameStarted);

        // 게임이 이미 시작된 뒤에 켜지면 지난 이벤트를 놓치므로 현재 값으로 한 번 그린다.
        RefreshFromServices();
    }

    private void OnDisable()
    {
        bus.Unsubscribe<ScoreChangedEvent>(HandleScoreChanged);
        bus.Unsubscribe<ExperienceChangedEvent>(HandleExperienceChanged);
        bus.Unsubscribe<LevelUpEvent>(HandleLevelUp);
        bus.Unsubscribe<GameStartedEvent>(HandleGameStarted);
    }

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        float currentTime = gameManager.CurrentTime;
        int minutes = Mathf.FloorToInt(currentTime / 60f);
        int seconds = Mathf.FloorToInt(currentTime) % 60;
        currentTimeText.text = $"{minutes:00}:{seconds:00}";
    }

    // 새 게임이 시작되면 시간 글자를 비우고 서비스의 초기 값으로 다시 그린다.
    private void HandleGameStarted(GameStartedEvent gameEvent)
    {
        currentTimeText.text = "";
        RefreshFromServices();
    }

    // 점수가 바뀌면 화면의 점수 글자를 갱신한다. (점수를 올리는 쪽은 화면을 모른다)
    private void HandleScoreChanged(ScoreChangedEvent gameEvent)
    {
        scoreText.text = gameEvent.Score.ToString("0");
    }

    // 경험치가 바뀌면 경험치 바와 글자를 갱신한다.
    private void HandleExperienceChanged(ExperienceChangedEvent gameEvent)
    {
        experienceSlider.maxValue = gameEvent.MaxExperience;
        experienceSlider.value = gameEvent.Experience;
        experienceText.text = $"{gameEvent.Experience:0} / {gameEvent.MaxExperience:0}";
    }

    // 레벨이 오르면 레벨 글자를 갱신한다. (증강 창은 GameManager가 연다)
    private void HandleLevelUp(LevelUpEvent gameEvent)
    {
        levelText.text = gameEvent.Level.ToString("0");
    }

    // 점수·경험치·레벨 글자와 경험치 바를 서비스의 현재 값으로 맞춘다.
    private void RefreshFromServices()
    {
        scoreText.text = scoreService.Score.ToString("0");
        experienceText.text = $"{experienceService.Experience:0} / {experienceService.MaxExperience:0}";
        levelText.text = experienceService.Level.ToString("0");

        experienceSlider.minValue = 0f;
        experienceSlider.maxValue = experienceService.MaxExperience;
        experienceSlider.value = experienceService.Experience;
    }
}
