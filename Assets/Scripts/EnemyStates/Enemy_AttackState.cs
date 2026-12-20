using UnityEngine;

public class Enemy_AttackState : EnemyState {
    public Enemy_AttackState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) {
    }
    public override void Enter() {
        base.Enter();
        if (enemy is Enemy_Skeleton skeleton) skeleton.Telegraph();
    }

    public override void Exit() {
        MobCombatFx.Interrupt(enemy.GetComponent<Collider2D>());
        base.Exit();
    }

    public override void Update() {
        if (triggerCall)
            stateMachine.ChangeState(enemy.battleState);
    
    }
}
