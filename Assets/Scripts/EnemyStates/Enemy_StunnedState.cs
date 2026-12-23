using UnityEngine;

public class Enemy_StunnedState : EnemyState
{

    private Enemy_VFX enemy_VFX;
    public Enemy_StunnedState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
        enemy_VFX = enemy.GetComponent<Enemy_VFX>();
    }

    public override void Enter()
    {
        base.Enter();
        enemy_VFX.EnableAttackAlert(false);
        enemy.EnableCounterWindow(false);
        enemy.BeginCounterStun();
        rb.linearVelocity = new Vector2(enemy.stunnedVelocity.x * -enemy.facingDir, enemy.stunnedVelocity.y);

    }

    public override void Update()
    {
        base.Update();
        if (!enemy.MovementLocked && rb.linearVelocity.y <= 0) rb.linearVelocityX = 0;
        if (!enemy.CounterStunned)
        {
            stateMachine.ChangeState(enemy.idleState);
        }
    }
}
