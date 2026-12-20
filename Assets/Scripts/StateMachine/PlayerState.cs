using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class PlayerState : EntityState
{
    protected Player player;
    protected PlayerInputSet input;
    
    public PlayerState (Player player, StateMachine stateMachine, string animBoolName) : base (stateMachine, animBoolName)
    {
        this.player = player;

        anim = player.anim;
        rb = player.rb;
        input = player.input;
    }
    public override void Update()
    {
        base.Update();
        if (input.Player.Dash.WasPressedThisFrame() && this is not Player_DeathState && this != player.dashState)
            player.dashState.TryStart(player.Skills.ConsumeDashInput());
    }
    public override void UpdateAnimationParameters()
    {
        base.UpdateAnimationParameters();
        anim.SetFloat("yVelocity", rb.linearVelocity.y);

    }
}
