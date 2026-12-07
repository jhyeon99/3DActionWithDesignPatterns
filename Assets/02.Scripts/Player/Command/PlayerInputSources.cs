using System.Collections.Generic;
using UnityEngine;

// 역할 : 입력을 명령으로 바꾸는 쪽. 키보드, 패드, 테스트 스크립트 등으로 바꿔 끼울 수 있다.
public interface IPlayerInputSource
{
    // 이번 프레임에 실행할 명령을 commands에 담는다.
    void Collect(List<IPlayerCommand> commands);
}

// 기본 키보드 입력. Unity Input Manager의 Horizontal/Vertical/Dodge 축을 읽는다.
public sealed class KeyboardInputSource : IPlayerInputSource
{
    private readonly MoveCommand _moveCommand = new();

    public void Collect(List<IPlayerCommand> commands)
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        _moveCommand.Direction = new Vector3(horizontal, 0f, vertical).normalized;
        commands.Add(_moveCommand);

        if (Input.GetButtonDown("Dodge"))
        {
            commands.Add(DodgeCommand.Instance);
        }
    }
}
