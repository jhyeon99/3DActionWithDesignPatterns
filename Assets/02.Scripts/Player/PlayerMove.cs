using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerStat))]
public class PlayerMove : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Transform _cameraTransform;

    private CharacterController _controller;
    private Player _player;
    private PlayerStat _stat;

    // 입력은 명령으로 받는다. 기본은 키보드이고 SetInputSource로 바꿔 끼울 수 있다.
    private IPlayerInputSource _inputSource = new KeyboardInputSource();
    private readonly List<IPlayerCommand> _commands = new();
    private Vector3 _moveInput; // MoveCommand가 정한 이동 입력 (카메라 변환 전)

    // 이동 상태. 상태 전환은 ChangeState 한 곳에서만 한다.
    private readonly MoveState _moveState = new();
    private readonly DodgeState _dodgeState = new();
    private readonly DeadState _deadState = new();
    private IPlayerMoveState _state;

    // 디버그 표시용 읽기 전용 값
    public float MoveSpeed => _stat.MoveSpeed;
    public IPlayerMoveState CurrentState => _state;

    // 상태 클래스가 쓰는 값
    internal PlayerStat Stat => _stat;
    internal MoveState MoveStateInstance => _moveState;
    internal DodgeState DodgeState => _dodgeState;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _player = GetComponent<Player>();
        _stat = PlayerStat.GetOrAdd(gameObject);

        ChangeState(_moveState);
    }

    private void OnEnable()
    {
        if (_player != null)
        {
            _player.Died += OnPlayerDied;
            _player.Revived += OnPlayerRevived;
        }
    }

    private void OnDisable()
    {
        if (_player != null)
        {
            _player.Died -= OnPlayerDied;
            _player.Revived -= OnPlayerRevived;
        }
    }

    private void Update()
    {
        // 기절 중에는 이동/회피 불가
        if (_player != null && _player.IsStunned)
        {
            return;
        }

        // 1. 입력 소스에서 이번 프레임의 명령을 받아 실행한다.
        _commands.Clear();
        _inputSource.Collect(_commands);
        foreach (IPlayerCommand command in _commands)
        {
            command.Execute(this);
        }

        // 2. 움직임은 지금 상태에게 맡긴다.
        _state.Tick(this);
    }

    // 상태를 바꾼다. 이전 상태의 Exit, 새 상태의 Enter가 순서대로 불린다.
    public void ChangeState(IPlayerMoveState next)
    {
        if (next == null || next == _state)
        {
            return;
        }

        _state?.Exit(this);
        _state = next;
        _state.Enter(this);
    }

    // 상태가 부른다. 이동 입력 방향으로 speed만큼 이번 프레임에 움직인다. (카메라 기준, 감속 디버프 반영)
    internal void MoveBy(float speed)
    {
        Vector3 direction = Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f) * _moveInput;
        float slowRate = _player != null && _player.IsMoveSlowed ? _stat.MoveSlowRate : 1f;
        _controller.Move(direction * speed * slowRate * Time.deltaTime);
    }

    // 명령 하나를 바로 실행한다. (테스트 스크립트나 AI가 키보드 없이 조작할 때)
    public void Execute(IPlayerCommand command)
    {
        command.Execute(this);
    }

    // 입력 소스를 바꾼다. null이면 키보드로 되돌린다.
    public void SetInputSource(IPlayerInputSource inputSource)
    {
        _inputSource = inputSource ?? new KeyboardInputSource();
    }

    // MoveCommand가 부른다. 카메라 변환 전 이동 입력.
    public void SetMoveInput(Vector3 input)
    {
        _moveInput = input;
    }

    // DodgeCommand가 부른다. 받을지는 지금 상태가 정한다.
    public void Dodge()
    {
        _state.OnDodge(this);
    }

    // 테스트 씬 생성기에서 카메라를 지정할 때 사용
    public void SetCameraTransform(Transform cameraTransform)
    {
        _cameraTransform = cameraTransform;
    }

    public Transform GetCameraTransform()
    {
        if (_cameraTransform != null)
        {
            return _cameraTransform;
        }
        else
        {
            Debug.Log("CameraTrasform is null");
            return null;
        }
    }

    // 증강: 이동 속도 +rate (기본값 대비 누적). 상태가 매 프레임 스탯을 읽으므로 바로 반영된다.
    public void UpgradeMoveSpeed(float rate)
    {
        _stat.UpgradeMoveSpeed(rate);
    }

    public void ResetStats()
    {
        _stat.ResetMoveBonus();
        bool isDead = _player != null && _player.IsDead;
        ChangeState(isDead ? _deadState : _moveState);
    }

    private void OnPlayerDied()
    {
        ChangeState(_deadState);
    }

    private void OnPlayerRevived()
    {
        ChangeState(_moveState);
    }
}
