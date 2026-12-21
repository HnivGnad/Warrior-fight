using UnityEngine;

public class GuardBattleState : Enemy_BattleState
{
    private readonly Enemy_Skeleton guard;
    private Transform target;
    private float nextAttack;

    public GuardBattleState(Enemy_Skeleton guard, StateMachine machine)
        : base(guard, machine, "battle")
    {
        this.guard = guard;
    }

    public override void Enter()
    {
        anim.SetBool(animBoolName, true);
        target = guard.GetPlayerReference();
        stateTimer = guard.battleTimeDuration;
    }

    public override void Update()
    {
        UpdateAnimationParameters();
        if (!target || stateTimer <= 0)
        {
            guard.SetVelocity(0, rb.linearVelocity.y);
            stateMachine.ChangeState(guard.idleState);
            return;
        }

        Vector2 delta = target.position - guard.transform.position;
        int facing = delta.x < 0 ? -1 : 1;
        guard.HandleFlip(facing);
        float distance = Mathf.Abs(delta.x);
        bool clear = Mathf.Abs(delta.y) < (guard.IsArcher ? 3 : 1.2f)
            && !Physics2D.Linecast(rb.position, target.position, guard.whatIsGround);
        if (clear && distance <= guard.attackDistance)
            stateTimer = guard.battleTimeDuration;
        else
            stateTimer -= Time.deltaTime;

        bool retreat = guard.IsArcher && distance < guard.minRetreatDistance;
        int step = retreat ? -facing : facing;
        Vector2 ahead = rb.position + Vector2.right * (.8f * step);
        bool safe = !Physics2D.Linecast(rb.position, ahead, guard.whatIsGround)
            && Physics2D.Raycast(ahead, Vector2.down, 1.65f, guard.whatIsGround);
        bool inRange = clear && distance <= guard.attackDistance;
        if (inRange && WorldClock.Now >= nextAttack && (!retreat || !safe))
        {
            guard.SetVelocity(0, rb.linearVelocity.y);
            nextAttack = WorldClock.Now + (guard.IsArcher ? 2.2f : 1.85f);
            stateMachine.ChangeState(guard.attackState);
            return;
        }

        // Backpedal without turning the bow away from the player.
        float speed = safe && (retreat || !inRange) ? step * guard.battleMoveSpeed : 0;
        guard.SetVelocity(speed, rb.linearVelocity.y, false);
    }
}
