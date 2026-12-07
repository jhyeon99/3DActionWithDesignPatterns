using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerStat))]
public class PlayerMove : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Transform _cameraTransform;

    private float _currentSpeed = 0f;
    private bool _isDodge = false;

    private CharacterController _controller;
    private Player _player;
    private PlayerStat _stat;

    // 입력은 명령으로 받는다. 기본은 키보드이고 SetInputSource로 바꿔 끼울 수 있다.
    private IPlayerInputSource _inputSource = new KeyboardInputSource();
    private readonly List<IPlayerCommand> _commands = new();
    private Vector3 _moveInput; // MoveCommand가 정한 이동 입력 (카메라 변환 전)

    // 디버그 표시용 읽기 전용 값
    public float MoveSpeed => _stat.MoveSpeed;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _player = GetComponent<Player>();
        _stat = PlayerStat.GetOrAdd(gameObject);

        _currentSpeed = _stat.MoveSpeed;
    }

    private void OnEnable()
    {
        _stat.Changed += OnStatsChanged;
    }

    private void OnDisable()
    {
        _stat.Changed -= OnStatsChanged;
    }

    // 버프·디버프로 이동 속도가 바뀌면 반영한다. 회피 중에는 회피가 끝날 때 반영된다.
    private void OnStatsChanged()
    {
        if (!_isDodge)
        {
            _currentSpeed = _stat.MoveSpeed;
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

        // 2. 카메라 좌우 기준으로 이동 방향을 구한다.
        Vector3 direction = Quaternion.Euler(0f, _cameraTransform.eulerAngles.y, 0f) * _moveInput;

        float slowRate = _player != null && _player.IsMoveSlowed ? _stat.MoveSlowRate : 1f;
        Vector3 velocity = direction * _currentSpeed * slowRate * Time.deltaTime;
        _controller.Move(velocity);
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

    // DodgeCommand가 부른다.
    public void Dodge()
    {
        Debug.Log("Dodge Start");
        StartCoroutine(DodgeRoutine());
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

    // 증강: 이동 속도 +rate (기본값 대비 누적)
    public void UpgradeMoveSpeed(float rate)
    {
        _stat.UpgradeMoveSpeed(rate);
        if (!_isDodge)
        {
            _currentSpeed = _stat.MoveSpeed;
        }
    }

    public void ResetStats()
    {
        StopAllCoroutines();
        _isDodge = false;
        _stat.ResetMoveBonus();
        _currentSpeed = _stat.MoveSpeed;
    }

    private IEnumerator DodgeRoutine()
    {
        _isDodge = true;
        _currentSpeed = _stat.DodgeSpeed;

        yield return new WaitForSeconds(_stat.DodgeTime);

        _isDodge = false;
        _currentSpeed = _stat.MoveSpeed;
    }
}