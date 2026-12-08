using UnityEngine;

// 역할 : 플레이어 이동 상태(State 패턴).
// PlayerMove는 지금 상태에게 맡기기만 하고, 상태마다 "이번 프레임에 어떻게 움직일지"와
// "회피 요청을 받을지"를 스스로 정한다.  Move ⇄ Dodge → Dead
public interface IPlayerMoveState
{
    void Enter(PlayerMove move);
    void Tick(PlayerMove move);
    void Exit(PlayerMove move);

    // DodgeCommand가 들어왔을 때. 받을지는 상태가 정한다.
    void OnDodge(PlayerMove move);
}

// 평소 이동. 회피 요청을 받으면 회피 상태로 바꾼다.
public sealed class MoveState : IPlayerMoveState
{
    public void Enter(PlayerMove move) { }

    public void Tick(PlayerMove move)
    {
        move.MoveBy(move.Stat.MoveSpeed);
    }

    public void Exit(PlayerMove move) { }

    public void OnDodge(PlayerMove move)
    {
        move.ChangeState(move.DodgeState);
    }
}

// 회피. 회피 속도로 DodgeTime 동안 움직이고 끝나면 이동 상태로 돌아간다.
// 회피 중 회피 요청은 무시한다. (예전에는 코루틴이 겹쳐 회피가 중간에 끊겼다)
public sealed class DodgeState : IPlayerMoveState
{
    private float _elapsed;

    public void Enter(PlayerMove move)
    {
        _elapsed = 0f;
        Debug.Log("Dodge Start");
    }

    public void Tick(PlayerMove move)
    {
        move.MoveBy(move.Stat.DodgeSpeed);

        _elapsed += Time.deltaTime;
        if (_elapsed >= move.Stat.DodgeTime)
        {
            move.ChangeState(move.MoveStateInstance);
        }
    }

    public void Exit(PlayerMove move) { }

    public void OnDodge(PlayerMove move) { }
}

// 사망. 움직이지 않고 어떤 요청도 받지 않는다. 새 런이 시작되면 이동 상태로 돌아간다.
public sealed class DeadState : IPlayerMoveState
{
    public void Enter(PlayerMove move) { }

    public void Tick(PlayerMove move) { }

    public void Exit(PlayerMove move) { }

    public void OnDodge(PlayerMove move) { }
}
