using UnityEngine;

public class Player_DashState : PlayerState
{
    public float originGravityScale { get; private set; }
    private const float AttackBuffer = .12f;
    private int followUp;
    private float attackUntil;
    public int dashDir { get; private set; }
    public Player_DashState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName)
    {
    }
    public void TryStart(int direction)
    {
        int travel = direction == 0 ? -player.facingDir : direction;
        if (player.Blocked(travel) || !player.TrySpendStaminaForDash()) return;
        // Only an interrupted swing starts a fresh window. Repeated dashes
        // while idle must not keep an old combo alive indefinitely.
        followUp = stateMachine.currentState == player.basicAttackState
            ? player.basicAttackState.FollowUpIndex : -1;
        attackUntil = float.NegativeInfinity;
        dashDir = travel;
        if (direction != 0) player.HandleFlip(direction);
        stateMachine.ChangeState(this);
    }

    public override void Enter()
    {
        animBoolName = dashDir == player.facingDir ? "dash" : "backstep";
        base.Enter();
        player.dashTrail.Begin(dashDir);
        if (!player.groundDetect) player.Phoenix.Flare(true, dashDir);
        stateTimer = player.dashDuration;
        originGravityScale = rb.gravityScale;
        rb.gravityScale = 0f;
        player.SetVelocity(player.dashSpeed * dashDir, 0f, false);
    }
    public override void Update()
    {
        base.Update();
        if (input.Player.Attack.WasPressedThisFrame()) attackUntil = Time.time + AttackBuffer;
        CancelDashIfNeeded();
        if (stateMachine.currentState != this) return;

        player.SetVelocity(player.dashSpeed * dashDir, 0f, false);

        if (stateTimer < 0)
        {
            if (player.groundDetect)
            {
                FinishGrounded();
            }
            else
            {
                stateMachine.ChangeState(player.fallState);
            }
        }
    }
    private void FinishGrounded()
    {
        bool buffered = Time.time <= attackUntil && (followUp >= 0 || player.basicAttackState.CanContinue);
        if (buffered) stateMachine.ChangeState(player.basicAttackState);
        else stateMachine.ChangeState(player.idleState);
    }

    public override void Exit()
    {
        player.basicAttackState.ResumeAfterDash(followUp);
        player.dashTrail.End();
        base.Exit();
        player.SetVelocity(0f, 0f);
        rb.gravityScale = originGravityScale;
    }
    private void CancelDashIfNeeded()
    {
        if (player.Blocked(dashDir))
        {
            if (player.groundDetect)
            {
                FinishGrounded();
            }
            else
            {
                stateMachine.ChangeState(dashDir == player.facingDir ? player.wallSlideState : player.fallState);
            }
        }
    }
}
