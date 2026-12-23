using static MobCombatFx;
using System.Collections;
using UnityEngine;

public class ForestEnemy : Enemy, ICounterable
{
    public enum Species { Wolf, Slime, Archer }
    public Species species;
    public Sprite[] poses;
    public Sprite arrow;
    public float damage = 10;
    public float detectionRange = 8;
    public float cooldown = 1.5f;

    private enum Phase { Roam, Prepare, Strike, Recover, Hurt, Dead }
    private Phase phase;
    private float until, nextAttack;
    private Vector2 home;
    private bool connected;
    private SpriteRenderer view;
    private Collider2D body, target;
    private Entity_Health victim;

    public Tone Palette => Archer ? Tone.Leaf : Slime ? Tone.Venom : Tone.Frost;
    private bool Archer => species == Species.Archer;
    private bool Slime => species == Species.Slime;
    public bool CanBeCountered => phase == Phase.Prepare;

    protected override void Start()
    {
        home = transform.position;
        view = GetComponentInChildren<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        var hero = FindFirstObjectByType<Player>();
        target = hero.GetComponent<Collider2D>();
        victim = hero.GetComponent<Entity_Health>();
        HandleFlip(-1);
        BeginPatrol();
    }

    // These enemies use timed sprite poses instead of the skeleton Animator states.
    protected override void Update() { }
    protected override void OnDrawGizmos() { }
    public override void TryEnterBattleState(Transform attacker) { }

    private void Enter(Phase state, float duration)
    {
        Interrupt(body);
        if (state == Phase.Prepare && !Archer && !Slime) GameAudio.Near("Growl",rb.position,.45f);
        if (state == Phase.Prepare)
            Play(Move.Focus, Palette, rb.position, facingDir, body.bounds.extents.x, duration, body);
        phase = state;
        until = WorldClock.Now + duration;
    }

    protected override void HandlePlayerDeath()
    {
        if (phase == Phase.Dead) return;
        StopAllCoroutines();
        Enter(Phase.Recover, 1);
        SetVelocity(0, rb.linearVelocity.y);
    }

    internal override bool InterruptZenith()
    {
        connected = false;
        Enter(Phase.Hurt, .33f);
        nextAttack = until + .15f;
        Pose(Slime ? 4 : Archer ? 2 : 3);
        return true;
    }

    public void HandleCounter()
    {
        if (!CanBeCountered) return;
        Enter(Phase.Hurt, BeginCounterStun());
        nextAttack = until + .25f;
        // Separate the short recoil from the much longer stun.
        base.ReciveKnockback(new Vector2(-facingDir * 3, 3), .16f);
    }

    public override void ReciveKnockback(Vector2 force, float duration)
    {
        if (CounterStunned) return;
        Enter(Phase.Hurt, duration + .05f);
        nextAttack = until + .25f;
        base.ReciveKnockback(force, duration);
    }

    public override void EntityDeath()
    {
        Enter(Phase.Dead, .45f);
        rb.simulated = false;
        StartCoroutine(RemoveCorpse());
    }

    private bool SafeStep(float direction)
    {
        Vector2 edge = (Vector2)body.bounds.center + Vector2.right * direction * (body.bounds.extents.x + .14f);
        return !Physics2D.Linecast(body.bounds.center, edge, whatIsGround)
            && Physics2D.Raycast(edge, Vector2.down, body.bounds.extents.y + .45f, whatIsGround);
    }

    private void PrepareAttack() => Enter(Phase.Prepare, Archer ? .72f : Slime ? .45f : .34f);

    public override bool HandleBasicSwing(int swing)
    {
        if (phase != Phase.Prepare) return false;
        if (swing == 1) PrepareAttack();
        return true;
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        if (MovementLocked && phase != Phase.Dead) return;
        if (!target || !view) return;
        // Falling off an island must not leave an unreachable objective.
        if (phase != Phase.Dead && rb.position.y < -12f)
        {
            rb.position = home;
            rb.linearVelocity = Vector2.zero;
            Enter(Phase.Recover, .5f);
            return;
        }
        float left = until - WorldClock.Now;
        if (phase == Phase.Dead || phase == Phase.Hurt)
        {
            Pose(Slime ? 4 : Archer ? 2 : 3);
            if (phase == Phase.Dead)
            {
                view.color = new Color(1, 1, 1, Mathf.Clamp01(left * 3));
                return;
            }
            if (CounterStunned || left > 0) return;
            phase = Phase.Roam;
        }

        Vector2 delta = target.bounds.center - body.bounds.center;
        float distance = Mathf.Abs(delta.x);
        bool visible = !victim.IsDead && distance < detectionRange && Mathf.Abs(delta.y) < (Archer ? 4 : 2.2f)
            && !Physics2D.Linecast(body.bounds.center, target.bounds.center, whatIsGround);
        bool grounded = Physics2D.Raycast(body.bounds.center, Vector2.down, body.bounds.extents.y + .12f, whatIsGround);

        if (phase == Phase.Prepare)
        {
            Pose(Slime ? 2 : 3);
            if (left > 0) return;
            connected = false;
            nextAttack = WorldClock.Now + cooldown;
            Enter(Phase.Strike, Archer ? .25f : Slime ? .72f : .34f);
            if (Archer)
                SkeletonArrow.Fire(arrow, body.bounds.center, facingDir, damage, whatIsGround, Palette);
            else
            {
                Play(Move.Splash, Palette, new Vector2(body.bounds.center.x, body.bounds.min.y), size: .9f);
                if (!Slime)
                    Play(Move.Thrust, Palette, body.bounds.center, facingDir, 1.45f, .19f);
                float speed = facingDir * Mathf.Clamp(distance / (Slime ? .64f : .32f), 1, Slime ? 5 : 9);
                SetVelocity(speed, Slime ? 9 : 4.8f);
            }
        }

        if (phase == Phase.Strike)
        {
            Pose(Slime ? 3 : 4);
            if (!Archer)
            {
                if (!Physics2D.Raycast(body.bounds.center + Vector3.right * facingDir * .6f, Vector2.down, 3, whatIsGround))
                    SetVelocity(0, rb.linearVelocity.y);
                if (!connected && visible && body.Distance(target).distance < .18f)
                {
                    connected = true;
                    Play(Slime ? Move.Impact : Move.Bite, Palette, body.bounds.center, facingDir, Slime ? 1.15f : 1.75f);
                    if (victim.TakeDamage(damage, transform) && Slime && !victim.IsDead)
                        StartCoroutine(Poison());
                }
            }
            if (WorldClock.Now < until && (!Slime || !grounded || rb.linearVelocity.y > 0)) return;
            if (Slime && grounded)
                Play(Move.Splash, Palette, new Vector2(body.bounds.center.x, body.bounds.min.y), size: 1.45f, seconds: .4f);
            Enter(Phase.Recover, .38f);
        }

        SetVelocity(0, rb.linearVelocity.y);
        if (phase == Phase.Recover && WorldClock.Now < until)
        {
            Pose(Slime ? 2 : 0);
            return;
        }
        phase = Phase.Roam;
        float offset = home.x - transform.position.x;
        bool chase = visible && Mathf.Abs(offset) < 10;
        float direction = Mathf.Sign(delta.x);
        if (chase) HandleFlip(direction);
        if (chase && grounded && distance <= attackDistance && WorldClock.Now >= nextAttack)
        {
            PrepareAttack();
            return;
        }

        float walk = Archer && distance < 3 ? -direction : distance > attackDistance ? direction : 0;
        float walkSpeed = chase ? walk * battleMoveSpeed : PatrolSpeed();
        if (walkSpeed != 0 && grounded && (!chase || SafeStep(walk)))
        {
            SetVelocity(walkSpeed, rb.linearVelocity.y, false);
            int frame = (int)(WorldClock.Now * (Archer ? 8 : 12)) % 4;
            Pose(frame == 1 ? 1 : frame == 3 ? 2 : 0);
        }
        else Pose(Slime && WorldClock.Now % 1 < .35f ? 1 : 0);
    }

    private IEnumerator Poison()
    {
        for (int i = 0; i < 3; i++)
        {
            yield return new WorldClock.Delay(.5f);
            if (!victim || victim.IsDead || phase == Phase.Dead) yield break;
            Play(Move.Impact, Palette, target.bounds.center, size: .48f);
            victim.EnemyDamageTick(2);
        }
    }

    private void Pose(int index)
    {
        view.sprite = poses[index];
        bool breathe = index == 0 && phase == Phase.Roam && WorldClock.Now % 1.4f < .55f;
        view.transform.localScale = new Vector3(1, breathe ? 1 - 1f / poses[0].rect.height : 1, 1);
        // Keep the archer's feet planted as the bow extends.
        view.transform.localPosition = Vector3.right * (Archer && index >= 3 ? .16f : 0);
    }
}
