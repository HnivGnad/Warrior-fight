using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player_MoveState : Player_GroundedState {
    
    public Player_MoveState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) {
    }
    public override void Update() {
        base.Update();
        if (stateMachine.currentState != this) return;

        if (player.moveInput.x == 0 || player.Blocked(player.moveInput.x))
        {
            stateMachine.ChangeState(player.idleState);
            return;
        }

        player.SetVelocity(player.moveInput.x * player.MovementSpeed, rb.linearVelocity.y);

    }
}
