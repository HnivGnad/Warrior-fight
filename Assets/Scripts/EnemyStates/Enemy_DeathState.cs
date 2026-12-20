using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class Enemy_DeathState : EnemyState {

    public Enemy_DeathState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) {
    }

    public override void Enter() {
        anim.SetTrigger("death");
        // Keep the actual impact velocity instead of always launching right.
        rb.linearVelocityX = Mathf.Clamp(rb.linearVelocityX, -3.5f, 3.5f);

        stateMachine.SwitchOffStateMachine();
        
    }

}
