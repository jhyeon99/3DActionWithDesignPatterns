using UnityEngine;

// 역할 : 플레이어에게 내리는 명령(Command 패턴).
// 입력은 "무엇을 할지"만 명령으로 만들고, 실제 이동 계산은 PlayerMove가 한다.
public interface IPlayerCommand
{
    void Execute(PlayerMove move);
}

// 이동 방향 명령. (x = 좌우, z = 앞뒤, 카메라 기준 변환은 PlayerMove가 한다)
// 매 프레임 새로 만들지 않도록 입력 소스가 하나를 재사용한다.
public sealed class MoveCommand : IPlayerCommand
{
    public Vector3 Direction { get; set; }

    public void Execute(PlayerMove move)
    {
        move.SetMoveInput(Direction);
    }
}

// 회피 명령
public sealed class DodgeCommand : IPlayerCommand
{
    public static readonly DodgeCommand Instance = new();

    public void Execute(PlayerMove move)
    {
        move.Dodge();
    }
}
