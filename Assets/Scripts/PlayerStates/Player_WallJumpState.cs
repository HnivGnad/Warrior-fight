using UnityEngine;

public class Player_WallJumpState : PlayerState
{
    public Player_WallJumpState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }

    override public void Enter()
    {
        base.Enter();

        player.SetVelocity(player.wallJumpForce.x * -player.facingDir, player.wallJumpForce.y);

    }
    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;
        if (stateMachine.currentState != this) return;
        if (rb.linearVelocity.y < 0)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }
        if(player.wallDetect)
        {
            stateMachine.ChangeState(player.wallSlideState);
        }
    }
}
