using UnityEngine;

public class Player_JumpAttackState : PlayerState {
    private bool touchGround;
    private readonly Collider2D body;
    private readonly Collider2D[] contacts = new Collider2D[12];
    private readonly ContactFilter2D filter = new ContactFilter2D
    {
        useTriggers = true, useLayerMask = true, layerMask = LayerMask.GetMask("Enemy")
    };

    public Player_JumpAttackState(Player player, StateMachine stateMachine, string stateName) : base(player, stateMachine, stateName) {
        body = player.GetComponent<Collider2D>();
    }
    public override void Enter() {
        base.Enter();
        touchGround = false;

        player.SetVelocity(player.jumpAttackVelocity.x * player.facingDir, player.jumpAttackVelocity.y);
    }
    public override void Update() {
        base.Update();
        if (stateMachine.currentState != this) return;
        // The normal attack event fires only after landing. Check the descending blade
        // separately for chests, without applying a second hit to combat targets.
        if (!touchGround && rb.linearVelocityY <= 0)
        {
            var bounds = body.bounds;
            Vector2 foot = new Vector2(bounds.center.x + player.facingDir * .52f, bounds.min.y + .25f);
            int count = Physics2D.OverlapBox(foot, new Vector2(1.6f, 1.15f), 0, filter, contacts);
            for (int i = 0; i < count; i++)
                if (contacts[i].TryGetComponent<Chest>(out var chest))
                    chest.TakeDamage(0, player.transform);
        }
        if (player.groundDetect && !touchGround) {
            touchGround = true;
            anim.SetTrigger("jumpAttackTrigger");
            player.SetVelocity(0, rb.linearVelocityY);
        }
        if (triggerCall && player.groundDetect) {
            stateMachine.ChangeState(player.idleState);
        }
    }
}
