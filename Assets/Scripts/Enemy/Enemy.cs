using System;
using UnityEngine;

public class Enemy : Entity {
    // Return true when the windup must take precedence over generic knockback.
    private int openerCount;
    public virtual bool HandleBasicSwing(int swing)
    {
        if (swing == 1) openerCount++;
        return false;
    }

    // Only opted-in melee windups rewind. Keep the same coroutine and attack turn.
    protected System.Collections.IEnumerator BasicWindup(float duration, Action begin, Action<float> pose = null)
    {
        int started;
        do
        {
            started = openerCount;
            begin();
            float start = WorldClock.Now;
            do
            {
                pose?.Invoke(WorldClock.Now - start);
                yield return WorldClock.NextFrame;
            } while (started == openerCount && WorldClock.Now - start < duration);
        } while (started != openerCount);
    }

    protected System.Collections.IEnumerator RemoveCorpse()
    {
        yield return new WorldClock.Delay(.45f);
        Destroy(gameObject);
    }

    // These arenas have flat floors. Settle an interrupted leap before walking back.
    protected bool WalkHome(Vector2 home, float speed)
    {
        if (CounterStunned || Time.timeScale == 0) return false;
        float dt = Mathf.Min(.05f, Time.deltaTime);
        Vector2 pos = rb.position;
        rb.linearVelocity = Vector2.zero;
        if (pos.y > home.y + .06f)
        {
            rb.position = new Vector2(pos.x, Mathf.MoveTowards(pos.y, home.y, 12f * dt));
            return false;
        }
        float dx = home.x - pos.x;
        HandleFlip(Mathf.Abs(dx) > .04f ? dx : -1);
        if (Mathf.Abs(dx) <= .04f) return false;
        rb.position = new Vector2(Mathf.MoveTowards(pos.x, home.x, speed * MovementScale * dt), pos.y);
        return true;
    }

    // Mandatory airborne patrols must offer a melee opening even without spells.
    protected float HoverHeight(float homeY, Collider2D body, Collider2D target)
    {
        if (!Campaign.RequiresPatrolClear ||
            Mathf.Abs(target.bounds.center.x - body.bounds.center.x) > 5f)
            return homeY;

        float height = target.bounds.center.y + 1f;
        var floor = Physics2D.Raycast(body.bounds.center, Vector2.down, 9, whatIsGround);
        if (floor) height = Mathf.Max(height, floor.point.y + body.bounds.extents.y + .45f);
        return Mathf.Min(homeY, height + rb.position.y - body.bounds.center.y);
    }

    public bool IsBoss => this is FallenCaptain or HollowWarden or NautilusRegent or LastToll;
    public virtual bool InCombat => false;
    public bool AnchorStunned { get; set; }
    public bool IsRooted { get; private set; }
    internal bool Reeling { get; set; }
    public bool MovementLocked => WorldClock.Frozen || Reeling || IsRooted || AnchorStunned;
    internal virtual bool InterruptZenith() => false;
    private RigidbodyConstraints2D savedConstraints;
    private RigidbodyInterpolation2D savedInterpolation;
    private float rootUntil, savedSpeed;

    public void ApplyRoot(float duration)
    {
        rootUntil = Mathf.Max(rootUntil, WorldClock.Now + duration);
        if (IsRooted) return;

        // Roots take priority over an active pull. Restore its animator before saving ours.
        if (TryGetComponent(out AnchorSnare snare)) snare.enabled = false;
        if (TryGetComponent(out SpriteRecoil recoil)) recoil.enabled = false;
        IsRooted = true;
        savedConstraints = rb.constraints;
        // Discard the last interpolated motion sample before locking the rendered pose.
        savedInterpolation = rb.interpolation;
        if (savedInterpolation != RigidbodyInterpolation2D.None)
        {
            rb.interpolation = RigidbodyInterpolation2D.None;
            transform.position = new Vector3(rb.position.x, rb.position.y, transform.position.z);
        }
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
        if (anim)
        {
            savedSpeed = anim.speed;
            anim.speed = 0;
        }
    }

    private void LateUpdate()
    {
        if (IsRooted && WorldClock.Now >= rootUntil) ReleaseRoot();
    }

    public void ReleaseRoot()
    {
        if (!IsRooted) return;
        IsRooted = false;
        rootUntil = 0;
        if (rb)
        {
            rb.constraints = savedConstraints;
            rb.interpolation = savedInterpolation;
            rb.linearVelocity = Vector2.zero;
        }
        if (anim) anim.speed = savedSpeed;
    }
    private float slowUntil;
    protected float MovementScale => WorldClock.Now < slowUntil ? .7f : 1f;

    public void Slow(float duration)
    {
        slowUntil = Mathf.Max(slowUntil, WorldClock.Now + duration);
    }

    public Enemy_IdleState idleState;
    public Enemy_MoveState moveState;
    public Enemy_AttackState attackState;
    public Enemy_BattleState battleState;
    public Enemy_DeathState deathState;
    public Enemy_StunnedState stunnedState;

    [Header("Stun state details")]
    public float stunnedDuration = 1;

    // Q uses world time so a freeze or hit stop preserves the punish window.
    private float counterUntil;
    public bool CounterStunned => WorldClock.Now < counterUntil;
    public float BeginCounterStun()
    {
        float duration = IsBoss ? 1f : 2f;
        counterUntil = WorldClock.Now + duration;
        MobCombatFx.Stagger(this);
        MobCombatFx.Dazed(this, duration);
        return duration;
    }

    private void ClearCounterStun() => counterUntil = 0;

    public Vector2 stunnedVelocity = new Vector2(2, 1);
    [SerializeField] protected bool canBeStunned;

    [Header("Battle detaild")]
    public float battleMoveSpeed = 3;
    public float attackDistance = 2;
    public float battleTimeDuration = 5;
    public float minRetreatDistance = 1;
    public Vector2 retreatVelocity;

    [Header("Movement details")]
    public float idleTime = 2;
    public float moveSpeed = 1.5f;
    [Min(0)] public float patrolRadius = 2.25f;
    [SerializeField] private bool holdPost;
    public bool HoldsPost => holdPost;
    public float PostX => patrolOrigin;
    private Collider2D patrolBody;
    private float patrolOrigin, resumePatrol;
    private int patrolDirection;
    private readonly RaycastHit2D[] patrolHits = new RaycastHit2D[6];

    protected void BeginPatrol()
    {
        patrolBody = GetComponent<Collider2D>();
        patrolOrigin = rb.position.x;
        patrolDirection = facingDir;
        resumePatrol = WorldClock.Now + Mathf.Repeat(Mathf.Abs(patrolOrigin) * .37f, .9f);
    }

    // Return a signed speed. A blocked route pauses before trying the other side.
    public float PatrolSpeed(bool flying = false)
    {
        if (MovementLocked || !patrolBody || patrolRadius <= 0 || WorldClock.Now < resumePatrol) return 0;
        float offset = rb.position.x - patrolOrigin;
        float remaining = patrolRadius - offset * patrolDirection;
        if (remaining <= .035f || !ClearPatrolPath(flying))
        {
            patrolDirection *= -1;
            resumePatrol = WorldClock.Now + Mathf.Clamp(idleTime, .45f, 1.25f);
            return 0;
        }
        HandleFlip(patrolDirection);
        return patrolDirection * Mathf.Min(moveSpeed, remaining / Time.fixedDeltaTime);
    }

    private bool ClearPatrolPath(bool flying)
    {
        Bounds b = patrolBody.bounds;
        Vector2 ahead = Vector2.right * patrolDirection;
        float reach = b.extents.x + .16f;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(whatIsGround);
        filter.useTriggers = false;
        int count = Physics2D.BoxCast(b.center, new Vector2(.06f, b.size.y * .8f),
            0, ahead, filter, patrolHits, reach);
        for (int i = 0; i < count; i++)
            if (!patrolHits[i].collider.usedByEffector) return false;
        if (flying) return true;
        Vector2 edge = new Vector2(b.center.x, b.min.y + .22f) + ahead * reach;
        count = Physics2D.Raycast(edge, Vector2.down, filter, patrolHits, .54f);
        for (int i = 0; i < count; i++)
            if (patrolHits[i].fraction > 0 && patrolHits[i].normal.y > .5f) return true;
        return false;
    }

    [Range(0, 2)]
    public float moveAnimSpeedMutiplier = 1;

    [Header("Player detect")]
    [SerializeField] private LayerMask whatIsPlayer;
    [SerializeField] private Transform playerCheck;
    [SerializeField] private float playerCheckDistance = 10;
    public Transform player { get; private set;}
    public void EnableCounterWindow(bool enable) => canBeStunned = enable;

    public override void EntityDeath() {
        base.EntityDeath();

        stateMachine.ChangeState(deathState);
    }
    protected virtual void HandlePlayerDeath() {
        stateMachine.ChangeState(idleState);
    }
    public virtual void TryEnterBattleState(Transform player) {
        if(CounterStunned || stateMachine.currentState == battleState)
            return;

        if (stateMachine.currentState == attackState)
            return;

        this.player = player;
        stateMachine.ChangeState(battleState);
    }
    public Transform GetPlayerReference() {
        if (player == null)
            player = PlayerDetected().transform;

        return player;
    }
    public RaycastHit2D PlayerDetected()
    {
        RaycastHit2D hit = Physics2D.Raycast(playerCheck.position, Vector2.right * facingDir , playerCheckDistance, whatIsPlayer | whatIsGround);
        
        if (hit.collider == null || hit.collider.gameObject.layer != LayerMask.NameToLayer("Player"))
            return default;

        return hit;
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(playerCheck.position, new Vector3(playerCheck.position.x + (facingDir * playerCheckDistance), playerCheck.position.y));
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(playerCheck.position, new Vector3(playerCheck.position.x + (facingDir * attackDistance), playerCheck.position.y));
        Gizmos.color = Color.green;
        Gizmos.DrawLine(playerCheck.position, new Vector3(playerCheck.position.x + (facingDir * minRetreatDistance), playerCheck.position.y));

    }

    private void OnEnable() {
        Player.OnPlayerDeath += ReleaseRoot;
        Player.OnPlayerDeath += ClearCounterStun;
        Player.OnPlayerDeath += HandlePlayerDeath;
    }
    private void OnDisable() {
        ReleaseRoot();
        if (AnchorStunned && TryGetComponent(out AnchorSnare snare)) snare.enabled = false;
        Player.OnPlayerDeath -= ReleaseRoot;
        ClearCounterStun();
        Player.OnPlayerDeath -= ClearCounterStun;
        Player.OnPlayerDeath -= HandlePlayerDeath;
    }

}
