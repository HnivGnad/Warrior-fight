using Ink = BossCombatFx.Ink;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class HollowWarden : Enemy, ICounterable
{
    public Sprite[] oak, thorn, magic;
    public SpriteRenderer body;
    public Canvas hud;
    public Text title;
    public float arenaLeft = 120, arenaRight = 132;
    private Player hero;
    private Entity_Health victim;
    private Enemy_Health health;
    private Vector2 home;
    private bool corrupted, engaged, busy;
    private int turn;
    private float poisonUntil, nextTick;
    private readonly SpriteRenderer[] effects = new SpriteRenderer[3];

    private float Delta => hero.transform.position.x - transform.position.x;
    private float Distance => Mathf.Abs(Delta);
    public override bool InCombat => engaged && health && !health.IsDead;
    public bool CanBeCountered => canBeStunned && !health.IsDead;

    private BossCombatFx accents;

    protected override void Start()
    {
        accents = gameObject.AddComponent<BossCombatFx>();
        hero = FindFirstObjectByType<Player>();
        victim = hero.GetComponent<Entity_Health>();
        health = GetComponent<Enemy_Health>();
        home = rb.position;
        hud.enabled = false;
        HandleFlip(-1);
        for (int i = 0; i < effects.Length; i++)
        {
            var fx = new GameObject("Warden spell").AddComponent<SpriteRenderer>();
            fx.transform.SetParent(transform, false);
            fx.sortingLayerName = "Enemy";
            fx.sortingOrder = 6;
            fx.enabled = false;
            effects[i] = fx;
        }
    }

    protected override void OnDrawGizmos() { }
    public override void ReciveKnockback(Vector2 force, float duration) { }

    public override void TryEnterBattleState(Transform attacker)
    {
        if (!engaged)
        {
            engaged = true;
            hud.enabled = true;
            title.text = corrupted ? "THE HOLLOW WARDEN   /   II" : "THE HOLLOW WARDEN   /   I";
        }
    }

    private void Pose(int index)
    {
        body.sprite = (corrupted ? thorn : oak)[index];
        body.transform.localPosition = Vector3.right * (index == 3 ? .65f : 0);
        body.transform.localScale = Vector3.one;
    }

    protected override void Update()
    {
        if (WorldClock.Frozen || Reeling) return;
        if (health.IsDead || victim.IsDead) return;
        if (engaged && hero.transform.position.x < arenaLeft - 3)
        {
            ResetFight(false);
            return;
        }
        if (!engaged)
        {
            if (hero.transform.position.x < arenaLeft)
            {
                body.transform.localScale = new Vector3(1, WorldClock.Now % 1.3f < .6f ? .98f : 1, 1);
                return;
            }
            TryEnterBattleState(hero.transform);
        }
        if (WorldClock.Now < poisonUntil && WorldClock.Now >= nextTick)
        {
            nextTick += .5f;
            victim.EnemyDamageTick(2);
            if (victim.IsDead) return;
        }
        if (!corrupted && health.HealthFraction <= .5f)
        {
            Cancel();
            Begin(TransformPhase());
            return;
        }
        if (busy) return;
        HandleFlip(Delta);
        if (corrupted)
        {
            if (turn % 3 == 0) Begin(Volley());
            else if (turn % 3 == 1) Begin(Charge());
            else if (Distance < 3.5f) Begin(Claws(), interruptible: true);
            else Approach(4.6f);
        }
        else if (turn % 2 == 0) Begin(Roots());
        else if (Distance < 3.1f) Begin(Slam(), interruptible: true);
        else Approach(2.25f);
    }

    private void Approach(float speed)
    {
        Pose((int)(WorldClock.Now * (corrupted ? 8 : 5)) % 2);
        rb.linearVelocityX = facingDir * speed * MovementScale;
        if (rb.position.x <= arenaLeft + .05f && facingDir < 0)
            Begin(corrupted ? Volley() : Roots());
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen || Reeling) return;
        if (!rb.simulated) return;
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
        Cancel();
        turn = 0;
        Pose(0);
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
        HideSpells();
        Pose(0);
        yield return new WorldClock.Delay(corrupted ? .46f : .74f);
        busy = false;
    }

    private void HideSpells()
    {
        foreach (var fx in effects) fx.enabled = false;
    }

    private void Cancel()
    {
        accents?.Clear();
        StopAllCoroutines();
        HideSpells();
        canBeStunned = busy = false;
        body.color = Color.white;
        rb.linearVelocityX = 0;
    }

    private SpriteRenderer Spell(int slot, int art, float x, float height = 0)
    {
        var fx = effects[slot];
        fx.sprite = magic[art];
        fx.transform.position = new Vector3(x, home.y + height, 0);
        fx.transform.localScale = Vector3.one;
        fx.flipX = false;
        fx.enabled = true;
        return fx;
    }

    private bool Hit(float x, float range, float height, float damage)
    {
        if (Mathf.Abs(hero.transform.position.x - x) > range ||
            hero.GetComponent<Collider2D>().bounds.min.y > home.y + height) return false;
        return victim.TakeDamage(damage, transform);
    }

    private IEnumerator Roots()
    {
        turn++;
        Pose(2);
        float x = hero.transform.position.x;
        for (int i = 0; i < 3; i++)
        {
            float spot = Mathf.Clamp(x + (i - 1) * 3.8f, arenaLeft, arenaRight + 1);
            accents.Mark(new Vector2(spot, home.y), 1.08f, .95f, Ink.Grove);
            Spell(i, 0, spot).transform.localScale = new Vector3(.75f, .1f, 1);
        }
        yield return new WorldClock.Delay(.95f);
        Pose(3);
        foreach (var fx in effects) accents.Burst(fx.transform.position, 1.08f, Ink.Grove);
        for (float t = 0; t < 1; t += Time.deltaTime * 6)
        {
            foreach (var fx in effects) fx.transform.localScale = new Vector3(.75f, .1f + t * .75f, 1);
            yield return WorldClock.NextFrame;
        }
        foreach (var fx in effects)
            if (Hit(fx.transform.position.x, 1.08f, 2, 15)) break;
        yield return new WorldClock.Delay(.36f);
    }

    private IEnumerator Slam()
    {
        turn++;
        canBeStunned = true;
        yield return BasicWindup(.78f, () =>
        {
            Pose(2);
            accents.Clear();
            accents.Mark(rb.position, 3.35f, .78f, Ink.Grove);
        });
        accents.Burst(rb.position, 3.35f, Ink.Grove);
        canBeStunned = false;
        Pose(3);
        for (int i = 0; i < 3; i++) Spell(i, 3, rb.position.x + (i - 1) * 2.2f);
        Hit(rb.position.x, 3.35f, 1.35f, 21);
        yield return new WorldClock.Delay(.42f);
    }

    private IEnumerator TransformPhase()
    {
        turn = 0;
        title.text = "THE HOLLOW WARDEN   /   II";
        corrupted = true;
        accents.Halo(rb.position, 1.04f, Ink.Blight);
        for (int i = 0; i < 8; i++)
        {
            body.sprite = i % 2 == 0 ? oak[3] : thorn[0];
            body.color = Color.Lerp(Color.white, new Color(.85f, .45f, 1), i / 8f);
            yield return new WorldClock.Delay(.13f);
        }
        body.color = Color.white;
        Pose(0);
    }

    private IEnumerator Volley()
    {
        turn++;
        Pose(2);
        yield return new WorldClock.Delay(.62f);
        Pose(3);
        float origin = rb.position.x;
        var blocked = new bool[3];
        var lastX = new[] { origin, origin, origin };
        for (float t = 0; t < 1.85f; t += Time.deltaTime)
        {
            for (int i = 0; i < 3; i++)
            {
                float age = t - i * .22f;
                if (age < 0 || blocked[i]) continue;
                float x = origin + facingDir * age * 11;
                if (x < arenaLeft - 1 || x > arenaRight + 2)
                {
                    effects[i].enabled = false;
                    continue;
                }
                float y = home.y + .6f;
                if (BloodSlashFront.Intercept(new Vector2(lastX[i], y), new Vector2(x, y),
                    new Vector2(.85f, .59f), true))
                {
                    blocked[i] = true;
                    effects[i].enabled = false;
                    continue;
                }
                lastX[i] = x;
                var fx = Spell(i, 1, x, .6f);
                fx.flipX = facingDir < 0;
                accents.Trail(fx.transform.position, facingDir, Ink.Blight);
                if (Hit(x, .85f, 1.18f, 10))
                {
                    if (!victim.IsDead)
                    {
                        poisonUntil = WorldClock.Now + 1.65f;
                        nextTick = WorldClock.Now + .5f;
                    }
                    yield break;
                }
            }
            yield return WorldClock.NextFrame;
        }
    }

    private IEnumerator Charge()
    {
        turn++;
        Pose(2);
        canBeStunned = true;
        yield return new WorldClock.Delay(.46f);
        canBeStunned = false;
        Pose(1);
        rb.linearVelocityX = facingDir * 13 * MovementScale;
        float end = WorldClock.Now + .65f;
        while (WorldClock.Now < end && Delta * facingDir > 2)
        {
            accents.Trail(rb.position + Vector2.up, facingDir, Ink.Blight);
            yield return WorldClock.NextFrame;
        }
        rb.linearVelocityX = 0;
        Pose(3);
        accents.Slash(rb.position + Vector2.up * 1.55f, facingDir, Ink.Blight, 2.95f);
        Hit(rb.position.x + facingDir, 1.95f, 1.85f, 18);
        yield return new WorldClock.Delay(.31f);
    }

    private IEnumerator Claws()
    {
        turn++;
        for (int i = 0; i < 3; i++)
        {
            yield return BasicWindup(i == 0 ? .45f : .23f, () =>
            {
                HandleFlip(Delta);
                Pose(2);
            });
            Pose(3);
            float x = rb.position.x + facingDir * 2.1f;
            accents.Slash(rb.position + Vector2.up * 1.7f, facingDir, Ink.Blight, Mathf.Abs(x - rb.position.x) + 1.95f);
            Hit(x, 1.95f, 2.6f, 10);
            yield return new WorldClock.Delay(.2f);
        }
    }

    public void HandleCounter()
    {
        if (!CanBeCountered) return;
        Cancel();
        Begin(Stagger());
    }

    private IEnumerator Stagger()
    {
        MobCombatFx.Stagger(this);
        Pose(0);
        body.color = new Color(.6f, .75f, .95f);
        yield return new WorldClock.Delay(1.2f);
        body.color = Color.white;
    }

    private void ResetFight(bool onDeath)
    {
        Cancel();
        engaged = hud.enabled = false;
        poisonUntil = 0;
        if (onDeath)
        {
            corrupted = false;
            turn = 0;
            health.RestoreFullHealth();
        }
        rb.position = home;
        HandleFlip(-1);
        Pose(0);
    }

    protected override void HandlePlayerDeath()
    {
        if (!health || health.IsDead || (!engaged && health.HealthFraction >= 1f)) return;
        ResetFight(true);
        StartCoroutine(Retry());
    }

    private IEnumerator Retry()
    {
        yield return new WorldClock.Delay(1.6f);
        hero.Respawn(new Vector2(arenaLeft - 2, home.y + 3.4f));
    }

    public override void EntityDeath()
    {
        Cancel();
        rb.simulated = false;
        hud.enabled = false;
        SkillBook.Drop(hero, transform.position, BookSkill.Grasp);
        StartCoroutine(Dissolve());
    }

    private IEnumerator Dissolve()
    {
        Pose(0);
        for (float t = 0; t < 1; t += Time.deltaTime)
        {
            body.color = new Color(1, .72f, 1, 1 - t);
            body.transform.localScale = new Vector3(1, 1 - t * t, 1);
            yield return WorldClock.NextFrame;
        }
        gameObject.SetActive(false);
    }
}
