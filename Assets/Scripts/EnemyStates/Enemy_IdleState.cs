using UnityEngine;

public class Enemy_IdleState : Enemy_GroudedState
{
    public Enemy_IdleState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
    }
    public override void Enter()
    {
        base.Enter();
        enemy.SetVelocity(0, rb.linearVelocity.y);
        stateTimer = Mathf.Clamp(enemy.idleTime, .45f, 1.25f);

    }
    override public void Update()
    {
        base.Update();
        if (stateMachine.currentState == this && stateTimer <= 0)
        {
            stateMachine.ChangeState(enemy.moveState);
        }
    }

}
