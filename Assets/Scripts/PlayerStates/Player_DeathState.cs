using UnityEngine;

public class Player_DeathState : PlayerState
{
    public Player_DeathState(Player player, StateMachine stateMachine, string stateName)
        : base(player, stateMachine, stateName) { }

    public override void Enter()
    {
        base.Enter();
        input.Disable();
        player.dashTrail.Clear();
        // Preserve the killing blow's direction and let gravity finish an airborne fall.
        rb.linearVelocityX = Mathf.Clamp(rb.linearVelocityX, -3.5f, 3.5f);
    }

    public override void Update()
    {
        if (!rb.simulated || !player.groundDetect) return;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
    }
}
