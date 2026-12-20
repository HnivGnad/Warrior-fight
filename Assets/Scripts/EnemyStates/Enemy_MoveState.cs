using UnityEngine;

public class Enemy_MoveState : Enemy_GroudedState
{
    
    public Enemy_MoveState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
    }
    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;
        float speed = enemy.PatrolSpeed();
        enemy.SetVelocity(speed, rb.linearVelocity.y, false);
        if (speed == 0) stateMachine.ChangeState(enemy.idleState);
    }
}
