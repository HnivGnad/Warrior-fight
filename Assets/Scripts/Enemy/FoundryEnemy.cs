using UnityEngine;
using static MobCombatFx;

public sealed class FoundryEnemy : Enemy, ICounterable
{
    public enum Kind { Boar, Moth, Smith }
    public Kind kind;
    public Sprite[] frames;
    public Sprite[] fire;
    public float damage;

    private enum Phase { Patrol, Windup, Charge, Strike, Rest, Hurt, Dead }
    private Phase phase;
    private Collider2D body, target;
    private Entity_Health victim;
    private SpriteRenderer view;
    private Vector2 home, aim;
    private float began, until, ready;
    private bool special, nextSpecial, locked;
    private bool Flying => kind == Kind.Moth;
    private bool Armored => kind == Kind.Smith && special && phase == Phase.Windup;
    public Tone Palette => kind == Kind.Smith ? Tone.Gold : Tone.Ember;
    public bool CanBeCountered => !Armored && phase == Phase.Windup;
    private Vector2 Feet => new(body.bounds.center.x, body.bounds.min.y);

    protected override void Start()
    {
        home = rb.position;
        view = GetComponentInChildren<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        target = FindFirstObjectByType<Player>().GetComponent<Collider2D>();
        victim = target.GetComponent<Entity_Health>();
        HandleFlip(-1);
        BeginPatrol();
    }

    protected override void Update() { }
    protected override void OnDrawGizmos() { }
    public override void TryEnterBattleState(Transform attacker) { }
    protected override void HandlePlayerDeath()
    {
        if (phase != Phase.Dead) Enter(Phase.Rest, 1, 0);
    }

    private void Pose(int frame) => view.sprite = frames[frame];

    private void Enter(Phase state, float duration, int frame)
    {
        Interrupt(body);
        phase = state;
        began = WorldClock.Now;
        until = began + duration;
        rb.linearVelocityX = 0;
        Pose(frame);
        if (state == Phase.Windup)
            Play(Move.Focus, Palette, body.bounds.center, facingDir, body.bounds.extents.x, duration, body);
    }

    public override void EntityDeath()
    {
        Enter(Phase.Dead, .45f, Flying ? 2 : 5);
        rb.simulated = false;
        StartCoroutine(RemoveCorpse());
    }

    public override void ReciveKnockback(Vector2 force, float duration)
    {
        if (CounterStunned || Armored || phase == Phase.Dead) return;
        Enter(Phase.Hurt, duration, Flying ? 2 : 0);
        if (!Flying && CanAdvance(Mathf.Sign(force.x))) rb.linearVelocity = force;
        ready = until + .2f;
    }

    internal override bool InterruptZenith()
    {
        if (phase == Phase.Dead) return false;
        nextSpecial = false;
        Enter(Phase.Hurt, .36f, 0);
        ready = until + .2f;
        return true;
    }

    public void HandleCounter()
    {
        if (!CanBeCountered) return;
        if (Flying) rb.linearVelocityY = 0;
        Enter(Phase.Hurt, BeginCounterStun(), Flying ? 2 : kind == Kind.Boar ? 5 : 0);
    }

    private void Stun()
    {
        Enter(Phase.Hurt, stunnedDuration, kind == Kind.Boar ? 5 : 0);
        Play(Move.Impact, Tone.Gold, body.bounds.center);
    }

    public override bool HandleBasicSwing(int swing)
    {
        if (phase != Phase.Windup) return false;
        if (!Armored && swing == 1) Windup();
        return true;
    }

    private void Windup()
    {
        Vector2 delta = target.bounds.center - body.bounds.center;
        HandleFlip(delta.x);
        aim = delta.sqrMagnitude > .01f ? delta.normalized : Vector2.right * facingDir;
        float duration = Flying ? .62f : kind == Kind.Boar ? .66f : special ? .95f : .5f;
        Enter(Phase.Windup, duration, 3);
    }

    private bool CanAdvance(float side)
    {
        var edge = Feet + new Vector2(side * (body.bounds.extents.x + .32f), .26f);
        return !ForgeShot.Blocked(body.bounds.center, new Vector2(edge.x, body.bounds.center.y), whatIsGround)
            && Physics2D.Raycast(edge, Vector2.down, .65f, whatIsGround);
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        float now = WorldClock.Now;
        if (phase == Phase.Dead)
        {
            view.color = new Color(1,1,1, Mathf.Clamp01((until-now)/.45f));
            return;
        }
        if (CounterStunned || !target || victim.IsDead) return;
        if (MovementLocked)
        {
            if (!locked) Interrupt(body);
            locked = true;
            return;
        }
        if (locked)
        {
            locked = false;
            Enter(Phase.Rest, .3f, 0);
        }
        if (rb.position.y < -6.2f)
        {
            rb.position = home;
            rb.linearVelocity = Vector2.zero;
            Enter(Phase.Rest, .75f, 0);
            return;
        }
        Vector2 delta = target.bounds.center - body.bounds.center;
        float dx = Mathf.Abs(delta.x);
        float dy = Mathf.Abs(delta.y);
        bool seen = dx < 9 && dy < (Flying ? 5 : 1.7f)
            && !ForgeShot.Blocked(body.bounds.center, target.bounds.center, whatIsGround);
        float elapsed = now - began;
        if (Flying)
        {
            float y = HoverHeight(home.y, body, target) + .36f * Mathf.Sin(now * 2.5f + home.x);
            rb.linearVelocityY = Mathf.Clamp((y - rb.position.y)*5,-3,3);
        }
        if (phase == Phase.Charge)
        {
            if (seen && dx < body.bounds.extents.x + target.bounds.extents.x + .38f && dy < 1.25f)
            {
                Play(Move.Bite, Palette, body.bounds.center, facingDir);
                Hit();
                Enter(Phase.Strike, .28f, 4);
            }
            else if (!CanAdvance(facingDir)) Stun();
            else if (now >= until) Enter(Phase.Rest, .7f, 0);
            else
            {
                rb.linearVelocityX = facingDir * 10;
                Pose(((int)(elapsed*14) & 1) == 0 ? 4 : 2);
            }
            return;
        }
        if (phase == Phase.Windup)
        {
            if (now >= until) Strike(seen, delta);
            else if (kind == Kind.Boar) Pose(((int)(elapsed*9)&1)==0 ? 3 : 1);
            else if (kind == Kind.Smith && special && until-now < .55f) Pose(4);
            return;
        }
        if (now < until) return;

        phase = Phase.Patrol;
        bool chase = seen && Mathf.Abs(rb.position.x-home.x) < 6;
        if (chase && Mathf.Abs(delta.x) > .1f) HandleFlip(delta.x);
        float range = attackDistance;
        if (nextSpecial && Flying) range = 1.25f;
        if (nextSpecial && kind == Kind.Smith) range = 4.5f;
        if (chase && dx <= range && now >= ready)
        {
            special = nextSpecial;
            Windup();
            return;
        }
        float speed = chase ? (dx > range ? facingDir * battleMoveSpeed : 0) : PatrolSpeed(Flying);
        if (chase && !Flying && speed != 0 && !CanAdvance(facingDir)) speed = 0;
        rb.linearVelocityX = speed;
        int beat = (int)((now + home.x) * (Flying ? 12 : 7)) & 3;
        if (Flying) Pose(beat == 3 ? 1 : beat);
        else Pose(speed == 0 || beat % 2 == 0 ? 0 : beat == 1 ? 1 : 2);
    }

    private void Hit()
    {
        if (victim.TakeDamage(damage, transform))
            Play(Move.Impact, Palette, target.bounds.center, size:.8f);
    }

    private void Strike(bool seen, Vector2 delta)
    {
        ready = WorldClock.Now + (Flying ? 1.85f : 1.55f);
        if (kind == Kind.Boar)
        {
            Enter(Phase.Charge, .7f, 4);
            GameAudio.Near("Dash", rb.position);
            return;
        }
        nextSpecial = !special;
        Enter(Phase.Strike, Flying ? .3f : .56f, Flying && !special ? 4 : 5);
        if (Flying)
        {
            Vector2 origin = body.bounds.center;
            if (!special) Shoot(origin, aim);
            else
            {
                // Two falling cinders spread under the flight path.
                Shoot(origin, new Vector2(facingDir*.55f,-1).normalized);
                Shoot(origin, Vector2.down);
            }
            return;
        }
        Play(Move.Bash, Palette, Feet + Vector2.right * facingDir, facingDir, 1.3f);
        if (special)
        {
            GameAudio.Near("Breaker", Feet);
            Shoot(Feet + Vector2.up*.25f, Vector2.right * facingDir, true);
        }
        else if (seen && delta.x*facingDir >= -.2f && Mathf.Abs(delta.x) <= 2.1f && Mathf.Abs(delta.y)<1.4f)
            Hit();
    }

    private void Shoot(Vector2 origin, Vector2 direction, bool wave = false) =>
        ForgeShot.Fire(fire, origin, direction, damage, whatIsGround, wave);
}
