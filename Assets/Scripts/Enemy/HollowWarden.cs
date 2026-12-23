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
    // Roots can reach the elevated approach; the body stays on the lower floor.
    public float arenaLeft = 119.25f, arenaRight = 144;
    public float entrance = 112;
    private Player hero;
    private Collider2D playerBody;
    private Vector2 Feet => new(rb.position.x, home.y);
    private Entity_Health victim;
    private Enemy_Health health;
    private Vector2 home;
    private bool corrupted, engaged, busy;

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
        feedback = hero.GetComponent<PlayerFeedback>();
        gravity = rb.gravityScale;
        hurtbox = GetComponent<Collider2D>();
        victim = hero.GetComponent<Entity_Health>();
        playerBody = hero.GetComponent<Collider2D>();
        health = GetComponent<Enemy_Health>();
        home = rb.position;
        // The lower arena is flat. Anchor effects to its solid floor, not the spawn offset.
        foreach (var hit in Physics2D.RaycastAll(home + Vector2.up, Vector2.down, 3, whatIsGround))
        {
            if (hit.collider.isTrigger || hit.collider.usedByEffector || hit.normal.y < .5f) continue;
            home.y = hit.point.y;
            break;
        }
        Pose(0);
        accents.WardenShadow(body);
        accents.ArenaCenter = new Vector2((entrance + arenaRight) * .5f, home.y);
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
        if (!engaged && hero.transform.position.x >= entrance && hero.transform.position.x <= arenaRight)
        {
            engaged = true;
            hud.enabled = true;
            title.text = corrupted ? "THE HOLLOW WARDEN   /   II" : "THE HOLLOW WARDEN   /   I";
        }
    }

    private void Pose(int index)
    {
        body.sprite = (corrupted ? thorn : oak)[index];
        // Thorn1 ends in two toe pixels. Seat the wider part of the foot on the moss.
        float inset = corrupted && index == 1 ? .15f : .045f;
        body.transform.localPosition = new Vector3(index == 3 ? .65f : 0, -inset, 0);
        body.transform.localScale = Vector3.one;
    }

    protected override void Update()
    {
        if (WorldClock.Frozen || Reeling) return;
        if (health.IsDead || victim.IsDead) return;
        float heroX = hero.transform.position.x;
        if (engaged && (heroX < entrance - 3 || heroX > arenaRight + 3))
            ResetFight(false);
        if (!engaged)
        {
            if (heroX < entrance || heroX > arenaRight || rb.position.y > home.y + .06f)
            {
                bool walking = WalkHome(home, 3.5f);
                Pose(walking ? (int)(WorldClock.Now * 6) % 2 : 0);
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
        if (CounterStunned) return;
        if (!corrupted && health.HealthFraction <= .5f)
        {
            Cancel();
            Begin(TransformPhase());
            return;
        }
        if (busy) return;
        HandleFlip(Delta);
        ChooseHunt();
    }

    private enum Hunt { None, Hop, Roots, Slam, Perch, Volley, Ambush, Leap, Claws, Blood }
    private Hunt last;
    private float nextPerch, nextAmbush, nextLeap, nextBlood;
    private float gravity;
    private Collider2D hurtbox;
    private bool airborne;
    private PlayerFeedback feedback;
    private bool Frenzy => corrupted && health.HealthFraction <= .25f;

    private float Arena(float x) => Mathf.Clamp(x, arenaLeft, arenaRight);
    private float Target => Arena(hero.transform.position.x);

    private void ChooseHunt()
    {
        float now = WorldClock.Now;
        if (hero.transform.position.x < arenaLeft - 1.25f)
        {
            if (last == Hunt.Roots && rb.position.x > arenaLeft + .4f)
                Approach(corrupted ? 4.6f : 2.25f);
            else StartHunt(Hunt.Roots, Roots());
            return;
        }

        if (!corrupted)
        {
            if (last == Hunt.Roots && now >= nextPerch)
                StartHunt(Hunt.Perch, TreeDive());
            else if (Distance < 3.1f && last != Hunt.Slam)
                StartHunt(Hunt.Slam, Slam(), true);
            else if (Distance > 5 && last is not (Hunt.Hop or Hunt.Roots))
                StartHunt(Hunt.Hop, Stalk());
            else if (last != Hunt.Roots)
                StartHunt(Hunt.Roots, Roots());
            else Approach(2.8f);
            return;
        }

        if (Frenzy && now >= nextBlood && last != Hunt.Blood)
            StartHunt(Hunt.Blood, BloodHunt());
        else if (Distance > 5 && last != Hunt.Volley && last != Hunt.Ambush)
            StartHunt(Hunt.Volley, Volley());
        else if (now >= nextAmbush && last != Hunt.Ambush)
            StartHunt(Hunt.Ambush, ShadowHunt());
        else if (now >= nextLeap && last != Hunt.Leap)
            StartHunt(Hunt.Leap, PredatorLeap());
        else if (Distance < 3.5f && last != Hunt.Claws)
            StartHunt(Hunt.Claws, Claws(), true);
        else if (last != Hunt.Volley)
            StartHunt(Hunt.Volley, Volley());
        else if (Distance > 3) Approach(4.6f);
        else StartHunt(Hunt.Claws, Claws(), true);
    }

    private void StartHunt(Hunt move, IEnumerator action, bool interruptible = false)
    {
        last = move;
        Begin(action, interruptible);
    }

    // Move the hurtbox with the sprite. Keep the shadow on the arena floor.
    private IEnumerator Bound(float x, float height, float arc, float seconds)
    {
        Vector2 start = rb.position, end = new(Arena(x), home.y + height);
        airborne = true;
        rb.gravityScale = 0;
        rb.linearVelocity = Vector2.zero;
        Pose(1);
        GameAudio.Near("Dash", start, .38f);
        float elapsed = 0;
        while (elapsed < seconds)
        {
            yield return WorldClock.NextFrame;
            elapsed += Time.deltaTime * MovementScale;
            float t = Mathf.Clamp01(elapsed / seconds);
            rb.position = Vector2.Lerp(start, end, t) + Vector2.up * (4 * arc * t * (1 - t));
            accents.ShadowHeight(rb.position.y - home.y);
            if (height == 0 && t > .72f) Pose(3);
        }
        if (height == 0) Ground();
    }

    private void Ground()
    {
        if (airborne)
        {
            rb.position = Feet;
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = gravity;
            airborne = false;
        }
        hurtbox.enabled = true;
        accents.ShadowHeight(0);
        body.color = Color.white;
    }

    private void Impact(Vector2 point, float impulse)
    {
        accents.Leaves(point, corrupted);
        GameAudio.Near("Boom", point, .72f);
        if (feedback && Mathf.Abs(hero.transform.position.x - point.x) < 11)
            feedback.Shake(impulse * facingDir);
    }

    private IEnumerator Stalk()
    {
        Pose(0);
        yield return new WorldClock.Delay(.22f);
        yield return Bound(rb.position.x + facingDir * Mathf.Min(3.3f, Distance - 2), 0, 1.45f, .43f);
        accents.Leaves(Feet, false);
    }

    private IEnumerator TreeDive()
    {
        // The two large trunks in Whispering Forest flank the old arch.
        float perch = Target < 134 ? 130.5f : 139.5f;
        HandleFlip(perch - rb.position.x);
        Pose(2);
        yield return new WorldClock.Delay(.24f);
        yield return Bound(perch, 3.8f, 1.25f, .52f);
        nextPerch = WorldClock.Now + 5;
        HandleFlip(Delta);
        accents.Leaves(rb.position, false);
        GameAudio.Near("Growl", rb.position);
        float mark = Target;
        accents.HuntMark(new Vector2(mark, home.y), .98f, false);
        yield return new WorldClock.Delay(.59f);
        yield return Bound(mark, 0, .46f, .39f);
        Impact(Feet, .073f);
        bool hit = Hit(mark, 2.05f, 1.55f, 21);
        yield return new WorldClock.Delay(hit ? .25f : .69f);
    }

    private IEnumerator ShadowHunt()
    {
        nextAmbush = WorldClock.Now + 7;
        GameAudio.Near("Spirit", Feet);
        Vector2 start = Feet;
        accents.ThornBreak(start + Vector2.up * 2);
        hurtbox.enabled = false;
        airborne = true;
        rb.gravityScale = 0;
        rb.linearVelocity = Vector2.zero;
        for (float t = 0; t < 1; t += Time.deltaTime * 3.3f)
        {
            body.color = new Color(.65f,.22f,1,1-t);
            accents.ShadowHeight(5*t);
            yield return WorldClock.NextFrame;
        }
        body.color = Color.clear;
        float mark = Target;
        int side = -hero.facingDir;
        if (Mathf.Abs(Arena(mark + side*5) - mark) < 3.5f) side = -side;
        rb.position = new Vector2(Arena(mark + side*5), home.y);
        HandleFlip(mark - rb.position.x);
        Pose(2);
        accents.HuntEyes(Feet + Vector2.up * 3.2f, .72f);
        accents.HuntMark(new Vector2(mark, home.y), 1.08f, true);
        GameAudio.Near("Growl", Feet);
        yield return new WorldClock.Delay(.54f);
        Ground();
        yield return new WorldClock.Delay(.18f);
        yield return Pounce(mark, .36f, 1.55f, 18);
    }

    private IEnumerator Pounce(float mark, float duration, float height, int damage)
    {
        HandleFlip(mark - rb.position.x);
        float stop = Arena(mark - facingDir * 1.9f);
        if (Mathf.Abs(stop - mark) < 1.5f) stop = Arena(mark + facingDir * 1.9f);
        yield return Bound(stop, 0, height, duration);
        HandleFlip(mark - rb.position.x);
        accents.Rake(Feet, facingDir, 3.65f, 2);
        Impact(new Vector2(mark, home.y), .055f);
        bool hit = Hit(mark, 1.75f, 2.1f, damage);
        yield return new WorldClock.Delay(hit ? .22f : .52f);
    }

    private IEnumerator PredatorLeap()
    {
        nextLeap = WorldClock.Now + 6;
        float mark = Target;
        int dir = facingDir;
        float landing = Arena(mark + dir*3);
        // Leave one escape lane even when the player is against the arena edge.
        float trap = Arena(mark + dir*4.8f);
        if (Mathf.Abs(trap-mark)<3) trap = Arena(mark-dir*4.8f);
        Vector2 spot = new(trap, home.y);
        accents.Snare(spot);
        accents.HuntMark(new Vector2(mark, home.y), 1.19f, true);
        Pose(2);
        GameAudio.Near("Bark", spot);
        yield return new WorldClock.Delay(.55f);
        StartCoroutine(TrapDamage(trap));
        yield return Bound(landing, 0, 4, .64f);
        HandleFlip(mark - landing);
        accents.Rake(Feet, facingDir, 4.05f, 1);
        Impact(Feet, .046f);
        bool hit = Hit(mark, 1.65f, 2.1f, 15);
        yield return new WorldClock.Delay(hit ? .26f : .53f);
    }

    private IEnumerator TrapDamage(float x)
    {
        bool triggered = false;
        float until = WorldClock.Now + .8f;
        while (WorldClock.Now < until)
        {
            if (!triggered && Hit(x, 1.05f, 1.85f, 10)) triggered = true;
            yield return WorldClock.NextFrame;
        }
    }

    private IEnumerator BloodHunt()
    {
        nextBlood = WorldClock.Now + 8;
        for (int i=0;i<2;i++)
        {
            if (Distance < 4) yield return Withdraw();
            float mark = Target;
            HandleFlip(Delta);
            Pose(2);
            float windup = i == 0 ? .62f : .4f;
            accents.HuntEyes(Feet + new Vector2(facingDir*1.05f,3.25f), windup);
            accents.HuntMark(new Vector2(mark,home.y), windup + .35f, true);
            GameAudio.Near("Growl", Feet, .8f);
            yield return new WorldClock.Delay(windup);
            yield return Pounce(mark, .35f, 1.75f, 16);
        }
    }

    private void Approach(float speed)
    {
        Pose((int)(WorldClock.Now * (corrupted ? 8 : 5)) % 2);
        rb.linearVelocityX = facingDir * speed * MovementScale;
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
        last = Hunt.None;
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
        yield return new WorldClock.Delay(last == Hunt.Hop ? .12f : Frenzy ? .29f : corrupted ? .46f : .58f);
        busy = false;
    }

    private void HideSpells()
    {
        foreach (var fx in effects) fx.enabled = false;
    }

    private void Cancel()
    {
        Ground();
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
            playerBody.bounds.min.y > home.y + height) return false;
        return victim.TakeDamage(damage, transform);
    }

    private IEnumerator Roots()
    {
        Pose(2);
        float x = Mathf.Clamp(hero.transform.position.x, entrance - 3, arenaRight + 1);
        for (int i = 0; i < 3; i++)
        {
            float spot = Mathf.Clamp(x + (i - 1) * 3.8f, entrance - 3, arenaRight + 1);
            float groundY = home.y;
            foreach (var hit in Physics2D.RaycastAll(new Vector2(spot, home.y + 4), Vector2.down, 5, whatIsGround))
            {
                if (hit.collider.usedByEffector || hit.collider.isTrigger || hit.normal.y < .5f) continue;
                groundY = hit.point.y;
                break;
            }
            accents.Mark(new Vector2(spot, groundY), 1.08f, .95f, Ink.Grove);
            Spell(i, 0, spot, groundY - home.y).transform.localScale = new Vector3(.75f, .1f, 1);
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
            if (Hit(fx.transform.position.x, 1.08f, fx.transform.position.y - home.y + 2, 15)) break;
        yield return new WorldClock.Delay(.36f);
    }

    private IEnumerator Slam()
    {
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
        Impact(Feet, .06f);
        Hit(rb.position.x, 3.35f, 1.35f, 21);
        yield return new WorldClock.Delay(.42f);
    }

    private IEnumerator TransformPhase()
    {
        last = Hunt.None;
        title.text = "THE HOLLOW WARDEN   /   II";
        corrupted = true;
        nextBlood = nextLeap = nextAmbush = 0;
        accents.Halo(Feet, 1.04f, Ink.Blight);
        Pose(0);
        for (int i = 0; i < 8; i++)
        {
            body.sprite = i < 3 ? oak[0] : thorn[0];
            body.color = Color.Lerp(Color.white, new Color(.85f, .45f, 1), i / 8f);
            yield return new WorldClock.Delay(.13f);
        }
        body.color = Color.white;
        Pose(0);
        if (Distance < 5) yield return Withdraw();
    }

    private IEnumerator Withdraw()
    {
        float mark = Target;
        int side = rb.position.x < mark ? -1 : 1;
        if (Mathf.Abs(Arena(mark + side * 6.5f) - mark) < 5) side = -side;
        yield return Bound(mark + side * 6.5f, 0, 2.3f, .45f);
        HandleFlip(Delta);
        Pose(0);
    }

    private IEnumerator Volley()
    {
        if (Distance < 5) yield return Withdraw();
        HandleFlip(Delta);
        Pose(2);
        int dir = facingDir;
        accents.ThornWindup(Feet, dir, .62f);
        yield return new WorldClock.Delay(.62f);
        Pose(3);

        // The sprite pivot is at its bottom. Keep the centre of all three
        // projectiles and both collision tests on the same horizontal line.
        Vector2 origin = Feet + Vector2.up * 1.5f;
        Vector2 half = magic[1].bounds.extents;
        float edge = dir < 0 ? arenaLeft - 1 : arenaRight + 2;
        float muzzle = Mathf.Clamp(Distance - half.x, 0, 2.85f);
        var blocked = new bool[3];
        float launchX = origin.x + dir * muzzle;
        var lastX = new[] { launchX, launchX, launchX };
        for (float t = 0; t < 1.85f; t += Time.deltaTime)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                float age = t - i * .22f;
                if (age < 0 || blocked[i]) continue;
                float x = launchX + dir * age * 11;
                bool atEdge = (x - edge) * dir >= 0;
                if (atEdge) x = edge;
                Vector2 from = new(lastX[i], origin.y), to = new(x, origin.y);
                if (BloodSlashFront.Intercept(from, to, half, true))
                {
                    blocked[i] = true;
                    effects[i].enabled = false;
                    accents.ThornBreak(to);
                    continue;
                }
                lastX[i] = x;
                // The parent already mirrors the sprite when facing left.
                var fx = Spell(i, 1, x, origin.y - home.y - half.y);
                accents.Trail(to, dir, Ink.Blight);
                var sweep = new Bounds((from + to) * .5f,
                    new Vector3(Mathf.Abs(x - from.x) + 2 * half.x, 2 * half.y, 2));
                if (sweep.Intersects(playerBody.bounds) && victim.TakeDamage(10, transform))
                {
                    if (!victim.IsDead)
                    {
                        poisonUntil = WorldClock.Now + 1.65f;
                        nextTick = WorldClock.Now + .5f;
                    }
                    BreakVolley();
                    yield break;
                }
                if (atEdge)
                {
                    blocked[i] = true;
                    fx.enabled = false;
                    accents.ThornBreak(to);
                }
            }
            yield return WorldClock.NextFrame;
        }
        BreakVolley();
    }

    private void BreakVolley()
    {
        foreach (var fx in effects)
        {
            if (!fx.enabled) continue;
            accents.ThornBreak(fx.bounds.center);
            fx.enabled = false;
        }
    }

    private IEnumerator Claws()
    {
        for (int i = 0; i < 3; i++)
        {
            yield return BasicWindup(i == 0 ? .45f : .23f, () =>
            {
                HandleFlip(Delta);
                accents.ThornWindup(Feet, facingDir, i == 0 ? .45f : .23f);
                Pose(2);
            });
            Pose(3);
            float x = rb.position.x + facingDir * 2.1f;
            accents.Rake(Feet, facingDir, 4.05f, i);
            if (i == 2) Impact(Feet, .04f);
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
        float duration = BeginCounterStun();
        Pose(0);
        body.color = new Color(.6f, .75f, .95f);
        yield return new WorldClock.Delay(duration);
        body.color = Color.white;
    }

    private void ResetFight(bool onDeath)
    {
        // Cancel normally snaps an interrupted leap to the floor.
        if (!onDeath && airborne)
        {
            airborne = false;
            rb.gravityScale = gravity;
            rb.linearVelocity = Vector2.zero;
        }
        Cancel();
        engaged = hud.enabled = false;
        poisonUntil = 0;
        nextPerch = nextBlood = nextLeap = nextAmbush = 0;
        if (onDeath)
        {
            corrupted = false;
            last = Hunt.None;
            health.RestoreFullHealth();
            rb.position = home;
        }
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
