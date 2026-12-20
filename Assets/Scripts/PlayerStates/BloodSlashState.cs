using UnityEngine;

public class BloodSlashState : PlayerState
{
    private readonly BloodSlash skill;

    public BloodSlashState(Player player, StateMachine machine, BloodSlash skill)
        : base(player, machine, "basicAttack")
    {
        this.skill = skill;
    }

    public override void Enter()
    {
        player.Skills.FaceAttack();
        player.SetVelocity(0, rb.linearVelocity.y);
        anim.SetInteger("basicAttackIndex", 1);
        base.Enter();
        skill.Charge();
    }

    public override void Update()
    {
        if (triggerCall)
            stateMachine.ChangeState(player.idleState);
    }

    public override void Exit()
    {
        skill.EndCast();
        base.Exit();
    }
}
