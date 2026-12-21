using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player_GroundedState : PlayerState {
    public Player_GroundedState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) {
    }
    public override void Update() {
        base.Update();
        if (stateMachine.currentState != this) return;
        if (!player.groundDetect)
        {
            stateMachine.ChangeState(player.fallState);
            return;
        }

        // Commit at most one action. Dash has already been handled by PlayerState.
        if (input.Player.Jump.WasPressedThisFrame())
        {
            if (!player.TryDropThrough()) stateMachine.ChangeState(player.jumpState);
        }
        else if (input.Player.Attack.WasPressedThisFrame())
            stateMachine.ChangeState(player.basicAttackState);
        else if (input.Player.CounterAttack.WasPressedThisFrame())
            stateMachine.ChangeState(player.counterAttackState);
        else
            player.Skills.TrySkill();
    }
}
