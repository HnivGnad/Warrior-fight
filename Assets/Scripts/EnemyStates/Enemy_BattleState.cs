using UnityEngine;

public class Enemy_BattleState : EnemyState
{
    private Transform player;
    private float lastTimeWasBattle;
    public Enemy_BattleState(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName)
    {
    }
    public override void Enter()
    {
        base.Enter();
        UpdateBattleTime();

        if (player == null)
            player = enemy.GetPlayerReference();

        if (!enemy.HoldsPost && ShouldRetreat())
        {
            rb.linearVelocity = new Vector2(enemy.retreatVelocity.x * -DirectionToPlayer(), enemy.retreatVelocity.y);
            enemy.HandleFlip(DirectionToPlayer());
        }
    }

    public override void Update()
    {
        base.Update();

        if (enemy.PlayerDetected())
            UpdateBattleTime();

        if (BattleTimeOver())
        {
            stateMachine.ChangeState(enemy.idleState);
            return;
        }

        if (enemy.HoldsPost)
        {
            GuardPost();
            return;
        }

        if (WithinAttackRange() && enemy.PlayerDetected())
            stateMachine.ChangeState(enemy.attackState);
        else
            enemy.SetVelocity(enemy.battleMoveSpeed * DirectionToPlayer(), rb.linearVelocity.y);
    }

    private void GuardPost()
    {
        if (!player) return;
        float dx = player.position.x - rb.position.x;
        if (Mathf.Abs(dx) > .18f) enemy.HandleFlip(Mathf.Sign(dx));
        if (WithinAttackRange() && enemy.PlayerDetected())
        {
            enemy.SetVelocity(0, rb.linearVelocity.y, false);
            stateMachine.ChangeState(enemy.attackState);
            return;
        }

        // Approach on our own side of the chest. Return normally after knockback.
        float goal = Mathf.Clamp(player.position.x, enemy.PostX - enemy.patrolRadius,
            enemy.PostX + enemy.patrolRadius);
        float delta = goal - rb.position.x;
        float speed = Mathf.Abs(delta) < .08f ? 0 :
            Mathf.Clamp(delta * 6, -enemy.battleMoveSpeed, enemy.battleMoveSpeed);
        enemy.SetVelocity(speed, rb.linearVelocity.y, false);
    }

    private void UpdateBattleTime() => lastTimeWasBattle = WorldClock.Now;

    private bool BattleTimeOver() => WorldClock.Now > lastTimeWasBattle + enemy.battleTimeDuration;

    private bool WithinAttackRange() => DistanceToPlayer() < enemy.attackDistance;

    private bool ShouldRetreat() => DistanceToPlayer() < enemy.minRetreatDistance;


    private float DistanceToPlayer()
    {
        if (player == null)
            return float.MaxValue;

        return Mathf.Abs(player.position.x - enemy.transform.position.x);
    }
    private int DirectionToPlayer()
    {
        if (player == null)
            return 0;

        return player.position.x > enemy.transform.position.x ? 1 : -1;
    }
}
