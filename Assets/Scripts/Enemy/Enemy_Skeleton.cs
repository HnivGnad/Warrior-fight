using static MobCombatFx;
using UnityEngine;
using UnityEngine.InputSystem;

public class Enemy_Skeleton : Enemy, ICounterable
{
    public enum Role { Warrior, Archer, Shield }
    [SerializeField] private Role role;
    [SerializeField] private Sprite arrowSprite;
    public bool IsArcher => role == Role.Archer;
    private bool recovering;

    public Tone Palette => IsArcher ? Tone.Ember : role == Role.Shield ? Tone.Gold : Tone.Bone;

    private int rewindFrame = -1;
    public override bool HandleBasicSwing(int swing)
    {
        if (stateMachine.currentState != attackState || recovering) return false;
        if (swing == 1)
        {
            rewindFrame = Time.frameCount;
            EnableCounterWindow(false);
            GetComponent<Enemy_VFX>().EnableAttackAlert(false);
            Interrupt(GetComponent<Collider2D>());
            anim.Play("Base Layer.Skeleton_Attack", 0, 0);
            Telegraph();
        }
        return true;
    }

    internal override bool InterruptZenith()
    {
        recovering = false;
        EnableCounterWindow(false);
        GetComponent<Enemy_VFX>().EnableAttackAlert(false);
        stateMachine.ChangeState(idleState);
        return true;
    }

    public void Telegraph()
    {
        Play(Move.Focus, Palette, rb.position, facingDir, .86f, IsArcher ? .8f : role == Role.Shield ? .5f : .533f, GetComponent<Collider2D>());
    }

    public void Swing(float reach)
    {
        Play(role == Role.Shield ? Move.Bash : Move.Cut, Palette, rb.position, facingDir, reach);
    }

    public bool Blocks(Transform attacker)
    {
        return role == Role.Shield && !recovering && stateMachine.currentState != stunnedState
            && stateMachine.currentState != deathState
            && (attacker.position.x - transform.position.x) * facingDir > 0;
    }

    public bool WindingUp => stateMachine.currentState == attackState && !recovering && rewindFrame != Time.frameCount;

    public void ReleaseAttack()
    {
        if (MovementLocked || !WindingUp)
            return;

        Interrupt(GetComponent<Collider2D>());
        recovering = true;
        var combat = GetComponent<Entity_Combat>();
        if (!IsArcher)
        {
            combat.PerformAttack();
            return;
        }

        var target = GetPlayerReference();
        if (!target || !target.GetComponent<Rigidbody2D>().simulated)
            return;

        Vector2 origin = (Vector2)transform.position + Vector2.down * .15f;
        if ((target.position.x - origin.x) * facingDir > 0)
            SkeletonArrow.Fire(arrowSprite, origin, facingDir, combat.damage, whatIsGround);
    }

    public bool CanBeCountered { get => canBeStunned;}

    protected override void Awake()
    {
        base.Awake();
        idleState = new Enemy_IdleState(this, stateMachine, "idle");
        moveState = new Enemy_MoveState(this, stateMachine, "move");
        attackState = new Enemy_AttackState(this, stateMachine, "attack");
        battleState = role == Role.Warrior
            ? new Enemy_BattleState(this, stateMachine, "battle")
            : new GuardBattleState(this, stateMachine);
        deathState = new Enemy_DeathState(this, stateMachine, "empty");
        stunnedState = new Enemy_StunnedState(this, stateMachine, "stunned");
    }

    protected override void Start()
    {
        base.Start();
        BeginPatrol();
        stateMachine.Initialize(idleState);
    }

    protected override void Update()
    {
        if (WorldClock.Frozen) return;
        if (MovementLocked) return;
        base.Update();
        if (role == Role.Warrior && Keyboard.current?.fKey.wasPressedThisFrame == true)
            HandleCounter();

        if (stateMachine.currentState != attackState)
        {
            recovering = false;
            if (canBeStunned)
            {
                EnableCounterWindow(false);
                GetComponent<Enemy_VFX>().EnableAttackAlert(false);
            }
        }
    }
    public void HandleCounter()
    {
        if(!canBeStunned)
            return;

        Interrupt(GetComponent<Collider2D>());
        stateMachine.ChangeState(stunnedState);
    }
}
