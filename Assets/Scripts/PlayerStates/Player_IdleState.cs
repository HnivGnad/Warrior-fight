using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player_IdleState : Player_GroundedState {
    public Player_IdleState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) {
    }
    public override void Enter() {
        base.Enter();
        player.SetVelocity(0, rb.linearVelocity.y);
    }
    public override void Update() {
        base.Update();
        if (stateMachine.currentState != this) return;

        if (player.Blocked(player.moveInput.x))
            return;

        if (player.moveInput.x != 0)
            stateMachine.ChangeState(player.moveState);

    }
}
