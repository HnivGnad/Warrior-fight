using Ink = BossCombatFx.Ink;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class NautilusRegent : Enemy, ICounterable
{
    public Sprite[] regent, kraken, spells;
    public Sprite[] armorMotion, abyssMotion;
    public SpriteRenderer body;
    public Canvas hud;
    public Text title;
    public float entrance = 105, rightEdge = 139;

    private Player hero;
    private Collider2D target;
    private Entity_Health victim;
    private Enemy_Health life;
    private Vector2 home;
    private SpriteRenderer effect, wake;
    private float floorY;
    private bool active, enraged, busy, pulling;
    private int turn;
    private float moveSpeedX;
    private float Delta => hero.transform.position.x - rb.position.x;
    public bool Guarding { get; private set; }
    public override bool InCombat => active && life && !life.IsDead;
    public bool CanBeCountered => canBeStunned && !life.IsDead;
    public float DamageScale => life.HealthFraction > .5f ? .8f : 1f;

    private BossCombatFx accents;

    protected override void Start()
    {
        accents = gameObject.AddComponent<BossCombatFx>();
        hero = FindFirstObjectByType<Player>();
        target = hero.GetComponent<Collider2D>();
        victim = hero.GetComponent<Entity_Health>();
        life = GetComponent<Enemy_Health>();
        home = rb.position;
        accents.ArenaCenter = new Vector2((entrance + rightEdge) * .5f, home.y);
        effect = new GameObject("Regent attack").AddComponent<SpriteRenderer>();
        effect.transform.SetParent(transform, false);
        effect.sortingLayerName = "Enemy";
        effect.sortingOrder = 5;
        wake = new GameObject("Rolling wake").AddComponent<SpriteRenderer>();
        wake.transform.SetParent(transform, false);
        wake.sortingLayerName = "Enemy";
        wake.sortingOrder = 4;
        wake.enabled = effect.enabled = hud.enabled = false;
        var floor = Physics2D.Raycast(home + Vector2.up, Vector2.down, 4, whatIsGround);
        floorY = floor ? floor.point.y : home.y;
        Pose(0);
        HandleFlip(-1);
    }

    protected override void OnDrawGizmos() { }
    public override void ReciveKnockback(Vector2 force, float duration) { }

    public override void TryEnterBattleState(Transform attacker)
    {
        if (active || hero.transform.position.x < entrance || hero.transform.position.x > rightEdge) return;
        active = hud.enabled = true;
        title.text = enraged ? "THE NAUTILUS REGENT   /   II" : "THE NAUTILUS REGENT   /   I";
    }

    private void Pose(int frame)
    {
        var poses = enraged ? kraken : regent;
        var motion = enraged ? abyssMotion : armorMotion;
        body.sprite = frame < 4 ? poses[frame] : motion[frame - 4];
        float x = frame == 2 ? .72f : frame == 7 ? .32f : 0;
        body.transform.localPosition = new Vector3(x, floorY - transform.position.y - .05f);
        body.transform.localScale = Vector3.one;
    }

    private void Spell(int index, float x, float y = 0)
    {
        effect.enabled = true;
        effect.color = Color.white;
        effect.sprite = spells[index];
        effect.transform.position = new Vector3(x, floorY + y, 0);
        effect.transform.localScale = Vector3.one;
        effect.transform.localRotation = Quaternion.identity;
    }

    private void LateUpdate()
    {
        if (!effect || !effect.enabled || effect.sprite == spells[1]) return;
        // Align the dense base, excluding droplets below the swirl and tentacle.
        float inset = effect.sprite == spells[2] ? 7f / effect.sprite.pixelsPerUnit :
            effect.sprite == spells[3] ? 2f / effect.sprite.pixelsPerUnit : TidalFlow.BaseInset(effect.sprite);
        Ground(effect, inset);
        if (wake.enabled) Ground(wake, TidalFlow.BaseInset(wake.sprite));
    }

    private void Ground(SpriteRenderer view, float inset)
    {
        Vector3 pos = view.transform.position;
        var floor = Physics2D.Raycast(new Vector2(pos.x, floorY + .5f), Vector2.down, 1, whatIsGround);
        pos.y = (floor ? floor.point.y : floorY) - inset * view.transform.lossyScale.y;
        view.transform.position = pos;
    }

    protected override void Update()
    {
        if (WorldClock.Frozen || Reeling) return;
        if (life.IsDead || victim.IsDead) return;
        float heroX = hero.transform.position.x;
        if (active && (heroX < entrance - 3 || heroX > rightEdge + 3))
        {
            Cancel();
            active = hud.enabled = false;
        }
        if (!active)
        {
            if (heroX < entrance || heroX > rightEdge)
            {
                bool walking = WalkHome(home, 2.9f);
                Pose(walking && (int)(WorldClock.Now * 7) % 2 != 0 ? 4 : 0);
                return;
            }
            TryEnterBattleState(hero.transform);
        }
        if (CounterStunned) return;
        if (!enraged && life.HealthFraction <= .5f)
        {
            Cancel();
            enraged = true;
            turn = 0;
            Begin(BreakShell());
        }
        if (busy) return;

        HandleFlip(Delta);
        if (!enraged)
        {
            switch (turn % 3)
            {
                case 0: Begin(Wave()); break;
                case 1:
                    if (Mathf.Abs(Delta) <= 3.15f) Begin(Slam(), interruptible: true);
                    else Approach(2.9f);
                    break;
                default: Begin(Guard()); break;
            }
        }
        else
        {
            switch (turn % 3)
            {
                case 0: Begin(ThrowAnchor()); break;
                case 1:
                    if (Mathf.Abs(Delta) <= 5.5f) Begin(Barrage());
                    else Approach(5.3f);
                    break;
                default: Begin(Whirlpool()); break;
            }
        }
    }

    private void Approach(float speed)
    {
        Pose((int)(WorldClock.Now * (enraged ? 10 : 7)) % 2 == 0 ? 0 : 4);
        moveSpeedX = facingDir * speed;
        if (rb.position.x < entrance + .15f && Delta < 0)
            Begin(enraged ? ThrowAnchor() : Wave());
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen || Reeling) return;
        if (!active || life.IsDead) return;
        float x = Mathf.Clamp(rb.position.x, entrance, rightEdge - 1.6f);
        if (x != rb.position.x) rb.position = new Vector2(x, rb.position.y);
        rb.linearVelocityX = moveSpeedX * MovementScale;
        if (pulling && !hero.IsDashing && target.bounds.min.y < floorY + 1.3f)
        {
            float offset = effect.transform.position.x - target.bounds.center.x;
            if (Mathf.Abs(offset) < 5)
                hero.rb.linearVelocityX = Mathf.MoveTowards(hero.rb.linearVelocityX,
                    Mathf.Clamp(offset * 4, -4, 4), 2.6f);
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

    private void Begin(IEnumerator attack, bool interruptible = false)
    {
        protectedMove = !interruptible;
        busy = true;
        moveSpeedX = rb.linearVelocityX = 0;
        StartCoroutine(Execute(attack));
    }

    private IEnumerator Execute(IEnumerator attack)
    {
        yield return attack;
        protectedMove = false;
        effect.enabled = wake.enabled = false;
        Pose(0);
        yield return new WorldClock.Delay(enraged ? .55f : .65f);
        busy = false;
    }

    private bool Hit(float x, float radius, float height, float damage)
    {
        if (victim.IsDead || hero.IsDashing || Mathf.Abs(target.bounds.center.x - x) > radius ||
            target.bounds.min.y > floorY + height) return false;
        // A contact consumes the attack even when the player's evasion roll succeeds.
        victim.TakeDamage(damage, effect.enabled ? effect.transform : transform);
        return true;
    }

    private IEnumerator RaiseAnchor(float seconds)
    {
        Pose(5);
        yield return new WorldClock.Delay(.14f);
        Pose(1);
        yield return new WorldClock.Delay(seconds - .24f);
        Pose(6);
        yield return new WorldClock.Delay(.1f);
    }

    private IEnumerator Wave()
    {
        turn++;
        yield return RaiseAnchor(.87f);
        Pose(2);
        float start = rb.position.x + facingDir * 1.4f;
        float edge = facingDir > 0 ? rightEdge : entrance - 2;
        float duration = Mathf.Abs(edge - start) / 8;
        Spell(0, start);
        Vector2 crest = new Vector2(start + facingDir * .4f, floorY + .675f);
        accents.Burst(new Vector2(start, floorY), 1.3f, Ink.Tide);
        bool connected = false;
        for (float t = 0; t < duration; t += Time.deltaTime)
        {
            float x = start + facingDir * t * 8;
            Vector2 nextCrest = new Vector2(x + facingDir * .4f, crest.y);
            if (BloodSlashFront.Intercept(crest, nextCrest, new Vector2(1.3f, .675f), true))
                yield break;
            crest = nextCrest;
            float left = duration - t;
            effect.sprite = TidalFlow.Frame(t, left);
            effect.transform.position = new Vector3(x, floorY, 0);
            accents.Trail(effect.transform.position, facingDir, Ink.Tide);
            // A slower, low current runs behind the crest and recedes at the edge.
            wake.enabled = t > .08f;
            wake.sprite = TidalFlow.Frame(Mathf.Max(0, t - .15f), left);
            wake.transform.position = new Vector3(x - facingDir * 2.3f, floorY, 0);
            wake.transform.localScale = new Vector3(1.08f, .25f, 1);
            float opacity = Mathf.Clamp01(left * 9);
            effect.color = new Color(1, 1, 1, opacity);
            wake.color = new Color(1, 1, 1, opacity * Mathf.Clamp01(t * 4));
            if (!connected) connected = Hit(x + facingDir * .4f, 1.3f, 1.35f, 20);
            if (t > .42f) Pose(0);
            else if (t > .22f) Pose(7);
            yield return WorldClock.NextFrame;
        }
    }

    private IEnumerator Slam()
    {
        turn++;
        canBeStunned = true;
        yield return BasicWindup(.76f, () =>
        {
            accents.Clear();
            accents.Mark(new Vector2(rb.position.x + facingDir * 1.8f, floorY), 2.7f, .76f, Ink.Tide);
        }, elapsed => Pose(elapsed < .14f ? 5 : elapsed < .66f ? 1 : 6));
        canBeStunned = false;
        Pose(2);
        float center = rb.position.x + facingDir * 1.8f;
        Spell(2, center);
        accents.Burst(new Vector2(center, floorY), 2.7f, Ink.Tide);
        effect.transform.localScale = new Vector3(1.25f, .34f, 1);
        Hit(center, 2.7f, 1.4f, 25);
        yield return new WorldClock.Delay(.24f);
        Pose(7);
        yield return new WorldClock.Delay(.16f);
    }

    private IEnumerator Guard()
    {
        turn++;
        Pose(5);
        yield return new WorldClock.Delay(.14f);
        Pose(3);
        Guarding = true;
        accents.Guard(new Vector2(rb.position.x, floorY + 2), facingDir);
        yield return new WorldClock.Delay(1.32f);
        Guarding = false;
        Pose(5);
        yield return new WorldClock.Delay(.14f);
    }

    private IEnumerator BreakShell()
    {
        accents.Halo(new Vector2(rb.position.x, floorY), 1.33f, Ink.Abyss);
        title.text = "THE NAUTILUS REGENT   /   II";
        // The shell protects the Regent only during the seven visible flashes.
        Guarding = true;
        Pose(1);
        for (int i = 0; i < 7; i++)
        {
            body.sprite = i % 2 == 0 ? regent[3] : kraken[1];
            body.color = i % 2 == 0 ? new Color(.55f, 1, .94f) : Color.white;
            yield return new WorldClock.Delay(.13f);
        }
        Guarding = false;
        body.color = Color.white;
        Pose(1);
        yield return new WorldClock.Delay(.42f);
    }

    private IEnumerator ThrowAnchor()
    {
        turn++;
        Pose(0);
        canBeStunned = true;
        yield return new WorldClock.Delay(.18f);
        Pose(5);
        yield return new WorldClock.Delay(.38f);
        canBeStunned = false;
        Pose(7);
        float start = rb.position.x + facingDir * 1.1f;
        float end = Mathf.Clamp(start + facingDir * 12, entrance - 2, rightEdge);
        Spell(1, start, 1.18f);
        GameAudio.Near("Chain",rb.position);
        bool hit = false;
        for (float t = 0; t < 1; t += Time.deltaTime / 1.7f)
        {
            float x = Mathf.Lerp(start, end, Mathf.Sin(t * Mathf.PI));
            Vector2 next = new Vector2(x, floorY + 1.18f);
            if (BloodSlashFront.Intercept(effect.transform.position, next, new Vector2(.95f, .925f), true))
                yield break;
            effect.transform.position = next;
            effect.transform.localRotation = Quaternion.Euler(0, 0, -720 * t);
            accents.Trail(effect.transform.position, t < .5f ? facingDir : -facingDir, Ink.Abyss);
            if (!hit) hit = Hit(x, .95f, 1.85f, 30);
            yield return WorldClock.NextFrame;
        }
    }

    private IEnumerator Barrage()
    {
        turn++;
        for (int i = 0; i < 3; i++)
        {
            HandleFlip(Delta);
            Pose(1);
            float x = Mathf.Clamp(target.bounds.center.x, entrance - 2, rightEdge);
            Spell(2, x);
            accents.Mark(new Vector2(x, floorY), 1.02f, .58f, Ink.Abyss);
            effect.transform.localScale = new Vector3(.54f, .13f, 1);
            yield return new WorldClock.Delay(.32f);
            Pose(6);
            yield return new WorldClock.Delay(.15f);
            Pose(7);
            yield return new WorldClock.Delay(.11f);
            Pose(2);
            Spell(3, x);
            accents.Burst(new Vector2(x, floorY), 1.02f, Ink.Abyss);
            Hit(x, 1.02f, 2.5f, 25);
            yield return new WorldClock.Delay(.33f);
        }
    }

    private IEnumerator Whirlpool()
    {
        turn++;
        Pose(6);
        yield return new WorldClock.Delay(.16f);
        Pose(3);
        float x = Mathf.Clamp(hero.transform.position.x + facingDir * 1.3f, entrance, rightEdge - 1);
        Spell(2, x);
        accents.Vortex(new Vector2(x, floorY));
        for (float t = 0; t < 1.85f; t += Time.deltaTime)
        {
            pulling = t > .35f;
            float size = Mathf.SmoothStep(.25f, 1.15f, t);
            effect.transform.localScale = new Vector3(size, size * .58f, 1);
            effect.flipX = (int)(t * 8) % 2 == 0;
            yield return WorldClock.NextFrame;
        }
        pulling = effect.flipX = false;
        accents.Burst(new Vector2(x, floorY), 2.2f, Ink.Abyss);
        Hit(x, 2.2f, 1.4f, 35);
        yield return new WorldClock.Delay(.23f);
    }

    private void Cancel()
    {
        accents?.Clear();
        StopAllCoroutines();
        pulling = wake.enabled = effect.flipX = effect.enabled = Guarding = canBeStunned = busy = false;
        moveSpeedX = rb.linearVelocityX = 0;
        body.color = effect.color = Color.white;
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
        body.color = new Color(.6f, .78f, 1);
        yield return new WorldClock.Delay(duration);
        body.color = Color.white;
    }

    private void ResetEncounter()
    {
        Cancel();
        active = hud.enabled = enraged = false;
        turn = 0;
        life.RestoreFullHealth();
        rb.position = home;
        HandleFlip(-1);
        Pose(0);
    }

    protected override void HandlePlayerDeath()
    {
        if (life && !life.IsDead) ResetEncounter();
    }

    public override void EntityDeath()
    {
        Cancel();
        active = hud.enabled = rb.simulated = false;
        SkillBook.Drop(hero, transform.position, BookSkill.Anchor);
        StartCoroutine(Sink());
    }

    private IEnumerator Sink()
    {
        Pose(0);
        Spell(2, rb.position.x);
        // Reveal only the portion above the vortex as the shell sinks below the floor.
        var waterline = new GameObject("Regent waterline").AddComponent<SpriteMask>();
        waterline.transform.SetParent(transform, false);
        waterline.transform.position = new Vector3(rb.position.x, floorY + 4, 0);
        waterline.transform.localScale = new Vector3(14, 8, 1);
        var white = Texture2D.whiteTexture;
        var mask = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
            Vector2.one * .5f, white.width, 0, SpriteMeshType.FullRect);
        waterline.sprite = mask;
        body.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        for (float t = 0; t < 1; t += Time.deltaTime / 1.25f)
        {
            body.transform.localPosition = Vector3.down * (t * 3 + .05f);
            body.color = new Color(.6f, 1, .95f, 1 - t);
            effect.transform.localScale = new Vector3(1 + t, .55f * (1 - t), 1);
            yield return WorldClock.NextFrame;
        }
        Destroy(mask);
        Destroy(waterline.gameObject);
        gameObject.SetActive(false);
    }
}
