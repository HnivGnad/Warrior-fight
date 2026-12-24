using static MobCombatFx;
using UnityEngine;

public class RuinsEnemy : Enemy, ICounterable
{
    public enum Kind { Crab, Wisp, Lancer }
    public Kind kind;
    public Sprite[] frames;
    public float damage;
    public float sight;
    public float cooldown;

    private enum Action { Patrol, Windup, Dash, Strike, Guard, Rest, Hurt, Dead }
    private Action action;
    private Vector2 home, aim;
    private float until, ready, guardAt;
    private bool sweep, waitAtSpawn;
    private float spawnX;
    private SpriteRenderer view;
    private Collider2D body, target;
    private Entity_Health victim;
    public Tone Palette => Crab ? Tone.Coral : Wisp ? Tone.Foam : Tone.Deep;
    private bool Crab => kind == Kind.Crab;
    private bool Wisp => kind == Kind.Wisp;
    public bool Guarding => action == Action.Guard;
    public bool CanBeCountered => action == Action.Windup;

    protected override void Start()
    {
        home = rb.position;
        view = GetComponentInChildren<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        target = FindFirstObjectByType<Player>().GetComponent<Collider2D>();
        victim = target.GetComponent<Entity_Health>();
        HandleFlip(-1);
        guardAt = WorldClock.Now + 3;
        BeginPatrol();
    }

    // Physics and pose timings share the same clock, independent of skeleton states.
    protected override void Update() { }
    protected override void OnDrawGizmos() { }
    public override void TryEnterBattleState(Transform attacker) => waitAtSpawn = false;

    public void ReturnHome()
    {
        if (action == Action.Dead || !target) return;
        ReleaseRoot();
        if (TryGetComponent(out AnchorSnare snare)) snare.enabled = false;
        rb.position = home;
        rb.linearVelocity = Vector2.zero;
        HandleFlip(-1);
        sweep = false;
        waitAtSpawn = true;
        spawnX = target.transform.position.x;
        ready = WorldClock.Now + 1.5f;
        Enter(Action.Rest, 1, 0);
    }

    protected override void HandlePlayerDeath() => ReturnHome();

    private void Pose(int frame)
    {
        view.sprite = frames[frame];
        float offset = 0;
        if (Crab && frame == 3) offset = .32f;
        if (kind == Kind.Lancer) offset = frame >= 3 ? .53f : frame == 2 ? -.16f : .1f;
        view.transform.localPosition = Vector3.right * offset;
    }

    private void Enter(Action next, float seconds, int frame)
    {
        Interrupt(body);
        if (next == Action.Windup || next == Action.Guard)
            Play(next == Action.Guard ? Move.Guard : Move.Focus, Palette, rb.position,
                facingDir, body.bounds.extents.x, seconds, body);
        if (next == Action.Dash)
            Play(Move.Splash, Palette, new Vector2(body.bounds.center.x, body.bounds.min.y));
        action = next;
        until = WorldClock.Now + seconds;
        rb.linearVelocityX = 0;
        Pose(frame);
    }

    public override void EntityDeath()
    {
        Enter(Action.Dead, .45f, Crab ? 4 : 1);
        rb.simulated = false;
        StartCoroutine(RemoveCorpse());
    }

    public override void ReciveKnockback(Vector2 force, float duration)
    {
        if (CounterStunned) return;
        Enter(Action.Hurt, duration, Crab ? 1 : 2);
        if (!Wisp && SafeStep(Mathf.Sign(force.x)))
            rb.linearVelocity = force;
        ready = until + .18f;
    }

    internal override bool InterruptZenith()
    {
        sweep = false;
        Enter(Action.Hurt, .33f, Crab ? 1 : 2);
        ready = until + .15f;
        return true;
    }

    public void HandleCounter()
    {
        if (!CanBeCountered) return;
        if (Wisp) rb.linearVelocityY = 0;
        Enter(Action.Hurt, BeginCounterStun(), Crab ? 1 : 2);
        ready = until + .35f;
    }

    private bool SafeStep(float direction)
    {
        Vector2 edge = (Vector2)body.bounds.center + Vector2.right * direction * (body.bounds.extents.x + .27f);
        return !Physics2D.Linecast(body.bounds.center, edge, whatIsGround)
            && Physics2D.Raycast(edge, Vector2.down, body.bounds.extents.y + .45f, whatIsGround);
    }

    private void PrepareAttack() => Enter(Action.Windup, Wisp ? .78f : Crab ? .48f : .64f, 2);

    public override bool HandleBasicSwing(int swing)
    {
        if (action != Action.Windup) return false;
        if (swing == 1) PrepareAttack();
        return true;
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        if (action == Action.Dead)
        {
            view.color = new Color(1, 1, 1, Mathf.Clamp01((until - WorldClock.Now) / .45f));
            return;
        }
        if (CounterStunned || MovementLocked || !target || victim.IsDead) return;
        if (rb.position.y < -6.2f) ReturnHome();

        Vector2 delta = target.bounds.center - body.bounds.center;
        float distance = Mathf.Abs(delta.x);
        bool visible = distance < sight && Mathf.Abs(delta.y) < (Wisp ? 3.8f : 1.65f)
            && !Physics2D.Linecast(body.bounds.center, target.bounds.center, whatIsGround);
        if (Wisp)
        {
            float y = HoverHeight(home.y, body, target) + .18f * Mathf.Sin(WorldClock.Now * 2.8f + home.x);
            rb.linearVelocityY = Mathf.Clamp((y - rb.position.y) * 8, -3, 3);
        }

        // Let guards resume their routes without attacking a stationary respawn.
        if (waitAtSpawn)
        {
            waitAtSpawn = Mathf.Abs(target.transform.position.x - spawnX) < .25f;
            if (waitAtSpawn) visible = false;
        }

        if (action == Action.Dash)
        {
            if (WorldClock.Now < until && delta.x * facingDir > 1.8f && SafeStep(facingDir))
            {
                rb.linearVelocityX = facingDir * 9;
                return;
            }
            Attack(delta, visible);
            return;
        }
        if (WorldClock.Now < until) return;
        if (action == Action.Windup)
        {
            if (kind == Kind.Lancer && !sweep && distance > 2.4f)
                Enter(Action.Dash, .36f, 1);
            else Attack(delta, visible);
            return;
        }
        if (action == Action.Strike)
        {
            Enter(Action.Rest, .46f, 0);
            return;
        }
        action = Action.Patrol;
        float homeDelta = home.x - rb.position.x;
        bool chase = visible && Mathf.Abs(homeDelta) < 5;
        float dir = Mathf.Sign(delta.x);
        if (chase) HandleFlip(dir);
        if (chase && Crab && WorldClock.Now >= guardAt && distance < 3)
        {
            guardAt = WorldClock.Now + 4.6f;
            Enter(Action.Guard, .95f, 4);
            return;
        }
        float range = sweep ? 2.25f : attackDistance;
        if (chase && distance <= range && WorldClock.Now >= ready)
        {
            aim = delta.sqrMagnitude > .01f ? delta.normalized : Vector2.right * facingDir;
            PrepareAttack();
            return;
        }

        float step = chase ? (distance > range ? dir * battleMoveSpeed : 0) : PatrolSpeed(Wisp);
        if (chase && !Wisp && step != 0 && !SafeStep(dir)) step = 0;
        rb.linearVelocityX = step;
        int beat = (int)(WorldClock.Now * (Wisp ? 4 : 7)) % 2;
        Pose(Wisp || step != 0 ? beat : 0);
    }

    private void Attack(Vector2 delta, bool visible)
    {
        ready = WorldClock.Now + cooldown;
        Enter(Action.Strike, .28f, sweep ? 4 : 3);
        if (Wisp)
        {
            TideBubble.Fire(frames[4], body.bounds.center, aim, damage, whatIsGround);
            return;
        }
        float reach = Crab ? 1.98f : sweep ? 2.6f : 2.8f;
        Play(Crab ? Move.Pinch : sweep ? Move.Sweep : Move.Thrust, Palette, body.bounds.center, facingDir, reach);
        bool inArc = sweep || delta.x * facingDir >= 0;
        if (!Crab) sweep = !sweep;
        if (visible && inArc && Mathf.Abs(delta.x) <= reach && Mathf.Abs(delta.y) < 1.28f
            && victim.TakeDamage(damage, transform))
            Play(Move.Impact, Palette, target.bounds.center, size: .8f);
    }
}
