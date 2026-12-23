using Ink = BossCombatFx.Ink;
using System.Collections;
using UnityEngine;

public class FallenCaptain : Enemy, ICounterable
{
    [SerializeField] private Player hero;
    [SerializeField] private Transform fireWave;
    [SerializeField] private float arenaLeft = 111;
    [SerializeField] private float arenaRight = 135;
    private Enemy_Health health;
    private Entity_Health heroHealth;
    private Collider2D playerBody, bossBody;
    private Enemy_VFX effects;
    private bool burning;
    private bool busy;
    private bool engaged;
    private int poise;
    private float lastHit;
    private string currentClip;
    private float postX;

    public override bool InCombat => engaged && health && !health.IsDead;
    public bool CanBeCountered => canBeStunned && !health.IsDead;
    private float Distance => Mathf.Abs(hero.transform.position.x - transform.position.x);
    private float Tempo => burning ? 1.25f : 1;

    private BossCombatFx accents;

    protected override void Awake()
    {
        accents = gameObject.AddComponent<BossCombatFx>();
        base.Awake();
        health = GetComponent<Enemy_Health>();
        heroHealth = hero.GetComponent<Entity_Health>();
        effects = GetComponent<Enemy_VFX>();
        playerBody = hero.GetComponent<Collider2D>();
        bossBody = GetComponent<Collider2D>();
        postX = transform.position.x;
    }

    protected override void Start()
    {
        base.Start();
        feedback = hero.GetComponent<PlayerFeedback>();
    }

    private void Play(string action, bool restart = true)
    {
        string clip = (burning ? "Ash" : "Steel") + action;
        if (!restart && currentClip == clip)
            return;

        currentClip = clip;
        anim.Play(clip, 0, 0);
    }

    protected override void Update()
    {
        if (WorldClock.Frozen || Reeling) return;
        if (health.IsDead || heroHealth.IsDead)
            return;

        // A queued swing must not keep combat active outside the arena.
        if (hero.transform.position.x < arenaLeft - 2 || hero.transform.position.x > arenaRight + 3)
        {
            if (engaged) { CancelMove(); ResetDuel(); }
            engaged = false;
        }
        else if (hero.transform.position.x >= arenaLeft + 1 && hero.transform.position.x <= arenaRight)
            engaged = true;

        if (CounterStunned) return;
        if (engaged && !burning && health.HealthFraction <= .5f)
        {
            CancelMove();
            burning = true;
            accents.LightSword(anim.GetComponent<SpriteRenderer>());
            ResetDuel();
            Begin(Ignite());
        }

        if (busy)
        {
            // Shift into guard only after repeated hits during an interruptible exchange.
            if (pressure >= 2 && WorldClock.Now - lastSwing < 1.25f && last == Duel.Combo && !protectedMove && !recovering &&
                WorldClock.Now >= guardReady && Distance < 3.2f)
            {
                CancelMove();
                HandleFlip(Delta);
                StartDuel(Duel.Guard, Guard());
            }
            return;
        }

        if (!engaged)
        {
            float home = postX - transform.position.x;
            if (Mathf.Abs(home) > .1f)
            {
                Play("Walk", false);
                SetVelocity(Mathf.Sign(home) * 3.5f * MovementScale, rb.linearVelocity.y);
            }
            else
            {
                rb.linearVelocityX = 0;
                HandleFlip(-1);
                Play("Idle", false);
            }
            return;
        }

        HandleFlip(hero.transform.position.x - transform.position.x);
        Decide();
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen || Reeling) return;
        float x = Mathf.Clamp(rb.position.x, arenaLeft, arenaRight);
        if (x != rb.position.x)
        {
            rb.position = new Vector2(x, rb.position.y);
            rb.linearVelocityX = 0;
        }
    }

    private bool protectedMove;

    internal override bool InterruptZenith()
    {
        if (busy && protectedMove) return false;
        CancelMove();
        ResetDuel();
        Play("Stun");
        return true;
    }

    private void ResetDuel()
    {
        last = Duel.None;
        guardReady = crossReady = feintReady = slamReady = 0;
        blocks = pressure = 0;
    }

    private void Begin(IEnumerator move, bool interruptible = false)
    {
        protectedMove = !interruptible;
        busy = true;
        rb.linearVelocityX = 0;
        StartCoroutine(Execute(move));
    }

    private IEnumerator Execute(IEnumerator move)
    {
        yield return move;
        recovering = true;
        protectedMove = false;
        Warn(false);
        Play("Idle");
        yield return new WorldClock.Delay(.65f / Tempo);
        recovering = busy = false;
    }

    private void Warn(bool active)
    {
        canBeStunned = active;
        effects.EnableAttackAlert(active);
    }

    private void CancelMove()
    {
        accents?.Clear();
        StopAllCoroutines();
        Warn(false);
        accents.StopFlame();
        rb.linearVelocityX = 0;
        guarding = recovering = busy = false;
        protectedMove = false;
        poise = 0;
    }

    private Vector2 Feet => new(rb.position.x, bossBody.bounds.min.y);
    private Ink Palette => burning ? Ink.Fire : Ink.Steel;

    private void Strike(float reach, float damage, bool radial = false)
    {
        if (radial && burning) accents.Shatter(Feet,reach);
        else if (radial) accents.Burst(Feet, reach, Palette);
        else if (last is Duel.Guard or Duel.Thrust)
            accents.Thrust(Feet, facingDir, Palette, reach);
        else accents.Slash(rb.position, facingDir, Palette, reach);
        Vector2 offset = hero.transform.position - transform.position;
        if (Distance > reach || Mathf.Abs(offset.y) > 1.8f || (!radial && offset.x * facingDir < 0))
            return;

        if (heroHealth.TakeDamage(damage, transform))
            effects.CreateOnHitVfx(hero.transform);
    }

    private enum Duel { None, Guard, Thrust, Combo, Feint, Cross, Wave, Slam }
    private Duel last;
    private bool guarding, recovering;
    private int blocks, pressure;
    private float lastSwing, guardReady, crossReady, feintReady, slamReady;
    private float Delta => hero.transform.position.x - rb.position.x;
    private float RoomAhead => facingDir > 0 ? arenaRight - rb.position.x : rb.position.x - arenaLeft;
    private PlayerFeedback feedback;

    private void Decide()
    {
        float now = WorldClock.Now;
        if (now - lastSwing > 1.25f) pressure = 0;
        if (Distance < 3.2f && now >= guardReady && (pressure >= 2 || last == Duel.None && !burning))
            StartDuel(Duel.Guard, Guard());
        else if (burning && last != Duel.Cross && now >= crossReady && Distance < 7 && RoomAhead > Distance + 1.45f &&
            (last == Duel.Feint || last == Duel.Wave || Distance > 3.3f))
            StartDuel(Duel.Cross, CrossSlash());
        else if (burning && last != Duel.Cross && Distance <= 4.25f && now >= feintReady && last != Duel.Feint)
            StartDuel(Duel.Feint, Feint());
        else if (burning && Distance > 6.8f && last != Duel.Wave && last != Duel.Feint)
            StartDuel(Duel.Wave, Wave());
        else if (Distance > 3.1f || last == Duel.Guard || last == Duel.Combo)
        {
            if (Distance > 8.5f)
            {
                Play("Walk", false);
                rb.linearVelocityX = facingDir * 3.6f * Tempo * MovementScale;
            }
            else StartDuel(Duel.Thrust, StepThrust());
        }
        else if (now >= slamReady && last == Duel.Thrust && hero.transform.position.y > rb.position.y + .9f)
        {
            slamReady = now + 6;
            StartDuel(Duel.Slam, Slam());
        }
        else StartDuel(Duel.Combo, Combo(), true);
    }

    private void StartDuel(Duel move, IEnumerator routine, bool interruptible = false)
    {
        last = move;
        Begin(routine, interruptible);
    }

    public override bool HandleBasicSwing(int swing)
    {
        if (!recovering && currentClip != "SteelStun" && currentClip != "AshStun")
        {
            pressure = WorldClock.Now - lastSwing <= 1.25f ? pressure + 1 : 1;
            lastSwing = WorldClock.Now;
        }
        return base.HandleBasicSwing(swing);
    }

    private void Clash(bool deflect)
    {
        float side = Mathf.Clamp(Distance * .52f, .48f, 1.45f);
        Vector2 contact = Feet + new Vector2(facingDir * side, 1.67f);
        accents.SwordContact(contact, deflect);
        // Q already plays Parry and applies the player's hit feedback.
        if (!deflect)
        {
            GameAudio.Near("Guard", contact, .76f);
            if (feedback) feedback.Shake(-facingDir * .05f);
        }
    }

    public bool BlocksBlade(Transform attacker)
    {
        if (!guarding || WorldClock.Frozen || Reeling || blocks >= 2 ||
            (attacker.position.x - transform.position.x) * facingDir <= 0) return false;
        blocks++;
        Clash(false);
        return true;
    }

    private IEnumerator Guard()
    {
        guardReady = WorldClock.Now + 4.2f;
        pressure = blocks = 0;
        Play("Guard");
        GameAudio.Near("Ready", Feet, .38f);
        yield return new WorldClock.Delay(.09f);
        guarding = true;
        float end = WorldClock.Now + .83f;
        while (WorldClock.Now < end && blocks < 2 && Delta * facingDir > 0)
            yield return WorldClock.NextFrame;
        guarding = false;
        if (blocks == 0 || Delta * facingDir <= 0)
        {
            Play("Recover");
            yield return new WorldClock.Delay(.2f);
            yield break;
        }
        Warn(true);
        yield return new WorldClock.Delay(.28f);
        Play("Riposte");
        yield return Step(Mathf.Min(1.1f, Mathf.Max(0, Distance - 1.75f)), .1f);
        Warn(false);
        Strike(2.85f, burning ? 26 : 21);
        yield return new WorldClock.Delay(.27f);
    }

    // Lock direction and distance on commitment. Never track a dodge through the player.
    private IEnumerator Step(float distance, float duration, bool scorch = false)
    {
        float origin = rb.position.x;
        float end = Mathf.Clamp(origin + distance * facingDir * MovementScale, arenaLeft, arenaRight);
        float start = WorldClock.Now;
        float t;
        do
        {
            t = Mathf.Clamp01((WorldClock.Now - start) / duration);
            rb.position = new Vector2(Mathf.SmoothStep(origin, end, t), rb.position.y);
            if (scorch) accents.Scorch(Feet, facingDir);
            if (t < 1) yield return WorldClock.NextFrame;
        } while (t < 1);
    }

    private IEnumerator StepThrust()
    {
        if (Distance < 3.65f)
        {
            Play("Retreat");
            GameAudio.Near("Dash", Feet, .42f);
            yield return Step(-2.15f, .27f);
        }
        Play("Dash");
        Warn(true);
        yield return new WorldClock.Delay(.39f / Tempo);
        float reach = Mathf.Clamp(Delta * facingDir - 1.85f, 0, 6.8f);
        Play("Lunge");
        GameAudio.Near("Dash", Feet, .54f);
        yield return Step(reach, .24f, burning);
        yield return new WorldClock.Delay(.12f);
        Warn(false);
        Strike(2.9f, burning ? 30 : 25);
        yield return new WorldClock.Delay(.12f);
        Play("Recover");
        yield return new WorldClock.Delay(.23f);
    }

    private IEnumerator Combo()
    {
        yield return BasicWindup(.42f / Tempo, () =>
        {
            Play("Combo");
            Warn(true);
        });
        yield return ComboCuts(Distance < 2.15f ? 3 : 2, .65f);
    }

    private IEnumerator ComboCuts(int count, float advance)
    {
        for (int i = 0; i < count; i++)
        {
            if (Delta * facingDir <= 0 || (i > 0 && Distance > 3 + advance)) break;
            Play("Cut");
            yield return Step(Mathf.Clamp(Distance - 1.9f, 0, advance), .16f);
            Warn(false);
            Strike(i == 2 ? 3 : 2.9f, (burning ? 25 : 20) + (i == 2 ? 5 : 0));
            yield return new WorldClock.Delay(i == 0 ? .22f : .33f);
        }
        Warn(false);
    }

    private IEnumerator Feint()
    {
        feintReady = WorldClock.Now + 6;
        Play("Feint");
        GameAudio.Near("Ready", Feet, .4f);
        yield return Step(Mathf.Clamp(Distance - 1.85f, 0, .42f), .23f);
        yield return new WorldClock.Delay(.22f);
        Warn(true);
        yield return new WorldClock.Delay(.21f);
        yield return ComboCuts(2, 1.55f);
        // The retreat opens a lane for the existing grounded fire wave.
        if (Delta * facingDir > 0)
        {
            Play("Retreat");
            yield return Step(-2.9f, .34f);
            HandleFlip(Delta);
            yield return Wave();
        }
    }

    private IEnumerator CrossSlash()
    {
        crossReady = WorldClock.Now + 5.5f;
        Play("Dash");
        GameAudio.Near("Ready", Feet);
        yield return new WorldClock.Delay(.34f);
        float pass = Mathf.Clamp(Delta * facingDir + 2, 0, 9);
        Play("Pass");
        GameAudio.Near("Dash", Feet);
        yield return Step(pass, .31f, true);
        HandleFlip(Delta);
        Play("Turn");
        Warn(true);
        yield return new WorldClock.Delay(.39f);
        Play("Cut");
        yield return new WorldClock.Delay(.16f);
        Warn(false);
        Strike(3, 30);
        yield return new WorldClock.Delay(.32f);
    }

    private IEnumerator Slam()
    {
        Play("Jump");
        yield return new WorldClock.Delay(.45f);
        float dx = hero.transform.position.x - transform.position.x;
        rb.linearVelocity = new Vector2(Mathf.Clamp(dx / .78f, -8, 8) * MovementScale, 13.5f);
        yield return new WorldClock.Delay(.5f);
        while (WorldClock.Frozen || rb.linearVelocity.y < -.1f)
            yield return new WaitForFixedUpdate();
        rb.linearVelocityX = 0;
        Play("Slam");
        Strike(burning ? 4 : 3, burning ? 35 : 30, true);
        yield return new WorldClock.Delay(.6f);
    }

    private IEnumerator Ignite()
    {
        Play("Ignite");
        accents.Crown(Feet);
        yield return new WorldClock.Delay(.4f);
        GameAudio.Near("Fire", Feet);
        yield return new WorldClock.Delay(1f);
    }

    private IEnumerator Wave()
    {
        Play("Wave");
        int dir = facingDir;
        Vector2 forward = Vector2.right * dir;
        // AshWave reaches the horizontal sword pose at 0.7 seconds.
        const float speed = 8, range = 12.8f;
        float reach = range;
        foreach (var hit in Physics2D.RaycastAll(Feet + Vector2.up*.55f,forward,range,whatIsGround))
        {
            if (hit.collider.isTrigger || hit.collider.usedByEffector) continue;
            reach = hit.distance;
            break;
        }
        accents.Kindle(Feet, dir, reach);
        yield return new WorldClock.Delay(.7f);
        var start = Feet;
        GameAudio.Near("Cleave",rb.position,.7f);
        GameAudio.Near("Fire",start);
        float released = WorldClock.Now;
        float travelled = 0;
        Vector2 half = new(.8f,1.2f);
        while (true)
        {
            float age = WorldClock.Now - released;
            // Sweep from the hilt to the tip on release, then track the advancing crest.
            float next = Mathf.Min(reach,1.85f + speed*age);
            var foot = start + forward*next;
            var from = start + forward*travelled + Vector2.up*half.y;
            var to = foot + Vector2.up*half.y;
            // The old scenery flame stays disabled. Keep its transform as damage source.
            fireWave.position = foot;
            if (BloodSlashFront.Intercept(from,to,half,true))
            {
                accents.Burst(foot,.65f,Ink.Fire);
                break;
            }
            var swept = new Bounds((from+to)*.5f,new Vector3(next-travelled+half.x*2,half.y*2,2));
            if (!hero.IsDashing && swept.Intersects(playerBody.bounds))
            {
                accents.Burst(foot,1.2f,Ink.Fire);
                heroHealth.TakeDamage(25,fireWave);
                break;
            }
            if (next>=reach)
            {
                accents.Burst(foot,.9f,Ink.Fire);
                break;
            }
            accents.AdvanceFlame(foot,dir,age);
            travelled = next;
            yield return WorldClock.NextFrame;
        }
        accents.StopFlame();
    }

    public override void ReciveKnockback(Vector2 knockback, float duration)
    {
        // The captain holds his ground until a sustained series of hits breaks his guard.
        if (currentClip == "AshIgnite" || currentClip == "AshStun" || currentClip == "SteelStun")
            return;
        if (WorldClock.Now - lastHit > 2)
            poise = 0;
        lastHit = WorldClock.Now;
        if (++poise >= 5)
            BreakGuard();
    }

    public void HandleCounter()
    {
        if (!CanBeCountered) return;
        BreakGuard(true);
        Clash(true);
    }

    private void BreakGuard(bool parried = false)
    {
        CancelMove();
        Begin(Stagger(parried));
    }

    private IEnumerator Stagger(bool parried)
    {
        float duration = parried ? BeginCounterStun() : stunnedDuration;
        if (!parried) MobCombatFx.Stagger(this);
        Play("Stun");
        yield return new WorldClock.Delay(duration);
    }

    public override void TryEnterBattleState(Transform player)
    {
        if (hero.transform.position.x >= arenaLeft + 1 && hero.transform.position.x <= arenaRight)
            engaged = true;
    }

    protected override void HandlePlayerDeath()
    {
        if (health.IsDead)
            return;
        CancelMove();
        engaged = false;
        burning = false;
        accents.LightSword(null);
        ResetDuel();
        health.RestoreFullHealth();
        Play("Idle");
    }

    public override void EntityDeath()
    {
        CancelMove();
        Play("Death");
        SkillBook.Drop(hero, transform.position, BookSkill.BloodSlash);
        StartCoroutine(Settle());
    }

    private IEnumerator Settle()
    {
        yield return new WorldClock.Delay(.8f);
        while (WorldClock.Frozen || Mathf.Abs(rb.linearVelocity.y) > .1f)
            yield return new WaitForFixedUpdate();
        rb.simulated = false;
    }
}
