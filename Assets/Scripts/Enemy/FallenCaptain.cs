using Ink = BossCombatFx.Ink;
using System.Collections;
using UnityEngine;

public class FallenCaptain : Enemy, ICounterable
{
    [SerializeField] private Player hero;
    [SerializeField] private Transform fireWave;
    [SerializeField] private float arenaLeft = 120;
    [SerializeField] private float arenaRight = 130;
    private Enemy_Health health;
    private Entity_Health heroHealth;
    private Enemy_VFX effects;
    private bool burning;
    private bool busy;
    private bool engaged;
    private int attackIndex;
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
        postX = transform.position.x;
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

        if (!burning && health.HealthFraction <= .5f)
        {
            CancelMove();
            burning = true;
            attackIndex = 0;
            Begin(Ignite());
        }

        if (busy)
            return;

        if (hero.transform.position.x < arenaLeft - 1)
            engaged = false;
        else if (Distance < 9)
            engaged = true;

        if (!engaged)
        {
            float home = postX - transform.position.x;
            if (Mathf.Abs(home) > .1f)
            {
                Play("Walk", false);
                SetVelocity(Mathf.Sign(home) * moveSpeed * MovementScale, rb.linearVelocity.y);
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
        if (burning && attackIndex % 4 == 0)
            Begin(Wave());
        else if (Distance > 3 && attackIndex % 3 == 0)
            Begin(Dash());
        else if (attackIndex % 3 == 2)
            Begin(Slam());
        else if (Distance <= 2.5f)
            Begin(Combo(), interruptible: true);
        else
        {
            Play("Walk", false);
            rb.linearVelocityX = facingDir * 2.8f * Tempo * MovementScale;
        }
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
        attackIndex = 0;
        Play("Stun");
        return true;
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
        protectedMove = false;
        Warn(false);
        Play("Idle");
        yield return new WorldClock.Delay(.65f / Tempo);
        busy = false;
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
        fireWave.gameObject.SetActive(false);
        rb.linearVelocityX = 0;
        busy = false;
        poise = 0;
    }

    private Vector2 Feet => rb.position + Vector2.down * 1.95f;
    private Ink Palette => burning ? Ink.Fire : Ink.Steel;

    private void Strike(float reach, float damage, bool radial = false)
    {
        if (radial) accents.Burst(Feet, reach, Palette);
        else accents.Slash(rb.position, facingDir, Palette, reach);
        Vector2 offset = hero.transform.position - transform.position;
        if (Distance > reach || Mathf.Abs(offset.y) > 1.8f || (!radial && offset.x * facingDir < 0))
            return;

        if (heroHealth.TakeDamage(damage, transform))
            effects.CreateOnHitVfx(hero.transform);
    }

    private IEnumerator Combo()
    {
        attackIndex++;
        yield return BasicWindup(.5f / Tempo, () =>
        {
            Play("Combo");
            Warn(true);
        });
        Warn(false);
        Strike(2.9f, burning ? 25 : 20);
        yield return new WorldClock.Delay(.4f / Tempo);
        Strike(2.7f, burning ? 25 : 20);
        yield return new WorldClock.Delay(.5f / Tempo);
        Strike(3, burning ? 30 : 25);
        yield return new WorldClock.Delay(.4f / Tempo);
    }

    private IEnumerator Dash()
    {
        attackIndex++;
        Play("Dash");
        accents.Mark(Feet, 1, .6f / Tempo, Palette);
        Warn(true);
        yield return new WorldClock.Delay(.6f / Tempo);
        Warn(false);
        rb.linearVelocityX = facingDir * 14 * Tempo * MovementScale;
        float end = WorldClock.Now + .35f / Tempo;
        while (WorldClock.Now < end && (hero.transform.position.x - transform.position.x) * facingDir > 2)
        {
            accents.Trail(burning ? Feet : rb.position, facingDir, Palette);
            yield return WorldClock.NextFrame;
        }
        rb.linearVelocityX = 0;
        Strike(2.9f, burning ? 30 : 25);
        yield return new WorldClock.Delay(.35f);
    }

    private IEnumerator Slam()
    {
        attackIndex++;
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
        accents.Halo(Feet, 1.4f, Ink.Fire);
        yield return new WorldClock.Delay(1.4f);
    }

    private IEnumerator Wave()
    {
        attackIndex++;
        Play("Wave");
        accents.Mark(Feet, 1, .7f, Ink.Fire);
        yield return new WorldClock.Delay(.7f);
        fireWave.position = transform.position + Vector3.down * 1.95f;
        fireWave.gameObject.SetActive(true);
        GameAudio.Near("Fire",rb.position);
        float end = WorldClock.Now + 1.6f;
        while (WorldClock.Now < end)
        {
            Vector2 center = (Vector2)fireWave.position + Vector2.up * 1.2f;
            fireWave.position += Vector3.right * (facingDir * 8 * Time.deltaTime);
            if (BloodSlashFront.Intercept(center, (Vector2)fireWave.position + Vector2.up * 1.2f,
                new Vector2(.8f, 1.2f), true)) break;
            accents.Trail(fireWave.position, facingDir, Ink.Fire);
            Vector2 delta = hero.transform.position - fireWave.position;
            if (Mathf.Abs(delta.x) < .8f && delta.y < 2.4f && delta.y > 0)
            {
                accents.Burst(fireWave.position, .8f, Ink.Fire);
                heroHealth.TakeDamage(25, fireWave);
                break;
            }
            yield return WorldClock.NextFrame;
        }
        fireWave.gameObject.SetActive(false);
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
        if (CanBeCountered)
            BreakGuard();
    }

    private void BreakGuard()
    {
        CancelMove();
        Begin(Stagger());
    }

    private IEnumerator Stagger()
    {
        MobCombatFx.Stagger(this);
        Play("Stun");
        yield return new WorldClock.Delay(stunnedDuration);
    }

    public override void TryEnterBattleState(Transform player) => engaged = true;

    protected override void HandlePlayerDeath()
    {
        if (health.IsDead)
            return;
        CancelMove();
        engaged = false;
        burning = false;
        attackIndex = 0;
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
