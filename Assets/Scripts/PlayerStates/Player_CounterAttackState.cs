using UnityEngine;

public class Player_CounterAttackState : PlayerState
{
    private Player_Combat combat;
    private bool counteredSomebody;
    public Player_CounterAttackState(Player player, StateMachine stateMachine, string animBoolName) : base(player, stateMachine, animBoolName)
    {
        combat = player.GetComponent<Player_Combat>();
    }
    public override void Enter()
    {
        base.Enter();

        stateTimer = combat.GetCounterRecoveryDuration();
        counteredSomebody = combat.CounterAttackPerformed();

        anim.SetBool("counterAttackPerformed", counteredSomebody);
        player.SetVelocity(0, rb.linearVelocity.y);
        player.CombatFx.Parry(counteredSomebody, stateTimer);
        if (counteredSomebody) player.ConfirmHit();
    }
    public override void Exit()
    {
        anim.SetBool("counterAttackPerformed", false);
        base.Exit();
    }

    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;

        player.SetVelocity(0, rb.linearVelocity.y);

        if (triggerCall || (stateTimer < 0 && !counteredSomebody))
            stateMachine.ChangeState(player.idleState);


    }
}
