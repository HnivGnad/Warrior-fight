using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player_AiredState : PlayerState {
    public Player_AiredState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) {
    }

    public override void Update() {
        base.Update();
        if (stateMachine.currentState != this) return;
        if (input.Player.Jump.WasPressedThisFrame() && player.TryAirJump()) return;
        if (player.moveInput.x != 0)
            player.SetVelocity(player.Blocked(player.moveInput.x) ? 0 :
                player.moveInput.x * player.MovementSpeed * player.inAirMoveMutiplier, rb.linearVelocity.y);
        if (input.Player.Attack.WasPressedThisFrame()) {
            stateMachine.ChangeState(player.jumpAttackState);
        }
    }
}
