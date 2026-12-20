using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player_JumpState : Player_AiredState {
    public Player_JumpState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) {
    }
    public override void Enter() {
        base.Enter();
        player.SetVelocity(rb.linearVelocity.x, player.JumpSpeed);
        // The blend tree would otherwise see the previous (idle or falling) velocity for one frame.
        anim.SetFloat("yVelocity", rb.linearVelocityY);
        if (rb.linearVelocityY > 0) player.CombatFx.TakeOff(!player.groundDetect);
    }

    public override void Update() {
        base.Update();
        //can chac rang khong jumpAttackState khi chuyen sang fallState
        if(rb.linearVelocity.y < 0 && stateMachine.currentState == this)
            stateMachine.ChangeState(player.fallState);
    }
}
