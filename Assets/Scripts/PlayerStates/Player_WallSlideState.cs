using UnityEngine;

public class Player_WallSlideState : PlayerState
{
    public Player_WallSlideState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }
    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;
        if (player.groundDetect)
        {
            stateMachine.ChangeState(player.idleState);
            return;
        }
        if (input.Player.Jump.WasPressedThisFrame())
        {
            stateMachine.ChangeState(player.wallJumpState);
            return;
        }
        if (!player.wallDetect || player.moveInput.x * player.facingDir < 0)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }
        float slide = player.moveInput.y < 0 ? 1 : player.wallSlideSlowMultiplier;
        player.SetVelocity(0, rb.linearVelocityY * slide);
    }
}
