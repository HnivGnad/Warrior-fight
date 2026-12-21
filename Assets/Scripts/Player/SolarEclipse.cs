using System.Collections.Generic;
using UnityEngine;

public sealed class SolarEclipse : MonoBehaviour
{
    public int ManaCost => Unlocked ? Player.Capacity * (60 + 10 * Tier) / 100 : 0;
    public const float ChargeSeconds = 1.5f;
    public const float HealFraction = .20f;
    public const float DamageTaken = .5f;
    private const float Speed = 14.7f;
    private Camera gameplayCamera;
    private const float Recovery = .5f;
    private readonly List<Flight> flights = new();
    private Player hero;
    private Entity_Health health;
    private SpriteRenderer normal, stance, front, rear;
    private Sprite[] poses;
    private SolarPixels pixels;
    private ZenithCast zenith;
    internal SolarPixels Art => pixels ??= new SolarPixels();
    private Vector2 origin;
    private int facing;
    private float power, started, fired, guarded;
    private bool active, released;
    internal const string ShardKey = "WarriorFight.Run.EclipseShards";
    private int shards, castTier;
    public int Tier => (shards & 1) + ((shards >> 1) & 1) + ((shards >> 2) & 1);
    public bool Unlocked => shards != 0;
    public bool HasShard(BookSkill boss) => (shards & (1 << (int)boss)) != 0;
    public string Form => Tier switch { 1 => "Khuyết Nhật", 2 => "Song Nhật", 3 => "Thiên Phạt", _ => "Nhật Thực" };
    internal static float Damage(float power, int tier) => Mathf.Lerp(80, 140, power) * tier / 3f;
    internal static float RadiusScale(int tier) => tier == 1 ? .55f : tier == 2 ? .78f : 1f;

    internal void Collect(BookSkill boss, bool withBook)
    {
        if (HasShard(boss)) return;
        shards |= 1 << (int)boss;
        PlayerPrefs.SetInt(ShardKey, shards);
        PlayerPrefs.Save();
        SolarUnlock.Show(hero, withBook);
    }

    public bool Holding => active && !released;
    public bool Charging => Holding;

    public void Initialize(Player player)
    {
        hero = player;
        if (!PlayerPrefs.HasKey(ShardKey))
        {
            // Migrate pre-shard saves once, before any new books can be picked up.
            shards = PlayerPrefs.GetInt(BloodSlash.SaveKey) == 1 ? 1 : 0;
            if (PlayerPrefs.GetInt(WardensGrasp.SaveKey) == 1) shards |= 2;
            if (PlayerPrefs.GetInt(UndertowAnchor.Key) == 1) shards |= 4;
            PlayerPrefs.SetInt(ShardKey, shards);
            PlayerPrefs.Save();
        }
        else shards = PlayerPrefs.GetInt(ShardKey) & 7;
        health = GetComponent<Entity_Health>();
        normal = player.anim.GetComponent<SpriteRenderer>();
        var anchor = GetComponent<UndertowAnchor>();
        poses = anchor ? anchor.poses : null;
        if (poses == null || poses.Length < 4)
            poses = Resources.Load<GuideArt>("GuideArt")?.anchor;
    }

    public void TryCast()
    {
        if (!Unlocked || poses == null || poses.Length < 4 || active || !hero.CanCast || hero.InHitStun) return;
        if (!gameplayCamera) gameplayCamera = Camera.main;
        if (!gameplayCamera) return;
        float mana = hero.Mana;
        int cost = ManaCost;
        if (!hero.TrySpendMana(cost)) return;
        castTier = Tier;
        power = Mathf.InverseLerp(cost, Player.Capacity, mana);
        hero.BeginEclipse();
    }

    public void GuardHit()
    {
        guarded = Time.time;
        GameAudio.Play("Guard", .44f);
    }

    private SpriteRenderer Layer(string label, Sprite sprite, int order)
    {
        var layer = new GameObject(label).AddComponent<SpriteRenderer>();
        layer.transform.SetParent(transform, false);
        layer.transform.rotation = Quaternion.identity;
        layer.sprite = sprite;
        layer.sortingLayerID = normal.sortingLayerID;
        layer.sortingOrder = order;
        return layer;
    }

    private void Begin()
    {
        if (!front)
        {
            front = Layer("Eclipse rays", Art.Front, 11);
            rear = Layer("Eclipse seal", Art.Rear, 1);
            stance = Layer("Eclipse stance", poses[0], 6);
        }
        origin = new Vector2(hero.rb.position.x, GetComponent<Collider2D>().bounds.min.y);
        facing = hero.facingDir;
        started = Time.time;
        guarded = float.NegativeInfinity;
        active = true;
        released = false;
        normal.enabled = false;
        stance.enabled = true;
        front.enabled = rear.enabled = castTier < 3;
        if (castTier == 3)
        {
            zenith ??= new ZenithCast(hero);
            zenith.Begin(origin, facing, gameplayCamera, power);
        }
        hero.Skills.ResetSequence();
        GameAudio.Play("SolarCharge", .65f);
    }

    private void Aim()
    {
        var keys = hero.input.Player;
        bool left = keys.HoldLeft.WasPressedThisFrame();
        bool right = keys.HoldRight.WasPressedThisFrame();
        if (left != right)
        {
            facing = left ? -1 : 1;
            hero.HandleFlip(facing);
            if (castTier == 3) zenith.Aim(facing, gameplayCamera);
        }
        if (Time.time - started < ChargeSeconds) return;
        health.Heal(GetComponent<Entity_Stats>().GetMaxHealth() * HealFraction);
        GameAudio.Play("SolarReady", .48f);
        hero.Skills.ResetSequence();
        released = true;
        fired = Time.time;
        if (castTier == 3)
        {
            zenith.Release();
            return;
        }
        var shot = flights.Find(f => !f.Active);
        if (shot == null)
        {
            shot = new Flight(this);
            flights.Add(shot);
        }
        shot.Launch(origin, facing, power, castTier);
        GameAudio.Play("SolarFire", .82f, 1.06f - power * .16f + (3 - castTier) * .09f);
    }

    // A previous shot may still be travelling when mana has regenerated.
    private sealed class Flight
    {
        private readonly HashSet<Enemy_Health> struck = new();
        private readonly SolarPixels art = new();
        private readonly SpriteRenderer view;
        private readonly Player hero;
        private Vector2 start;
        private int facing, tier;
        private float power, fired, limit, distance, contact, contactX;
        private bool flying;
        public bool Active => view.enabled;

        public Flight(SolarEclipse skill)
        {
            hero = skill.hero;
            view = skill.Layer("Solar projectile", art.Front, 11);
        }

        public void Launch(Vector2 origin, int direction, float strength, int rank)
        {
            start = origin + Vector2.up;
            facing = direction;
            tier = rank;
            power = strength;
            fired = Time.time;
            distance = contactX = 0;
            contact = float.NegativeInfinity;
            struck.Clear();
            view.flipX = facing < 0;
            flying = view.enabled = true;
        }

        private void Travel(float elapsed)
        {
            Vector2 dir = Vector2.right * facing;
            Vector2 from = start + Vector2.up * .06f + dir * distance;
            float step = Mathf.Min(limit, 1 + elapsed * Speed) - distance;
            if (step <= 0) return;
            int terrain = hero.whatIsGround;
            float diameter = Mathf.Lerp(1.36f, 2f, power) * RadiusScale(tier);
            foreach (var hit in Physics2D.BoxCastAll(from, new Vector2(.08f, diameter), 0, dir, step,
                         terrain | LayerMask.GetMask("Enemy")))
            {
                if ((terrain & (1 << hit.collider.gameObject.layer)) != 0)
                {
                    if (hit.collider.isTrigger || hit.collider.usedByEffector) continue;
                    step = hit.distance;
                    flying = false;
                    Impact(distance + step);
                    break;
                }
                if (!hit.collider.TryGetComponent<Enemy_Health>(out var enemy) || enemy.IsDead || !struck.Add(enemy)) continue;
                if (enemy.TakeDamage(Damage(power, tier), hero.transform))
                    Impact(distance + hit.distance);
            }
            distance += step;
        }

        private void Impact(float x)
        {
            contactX = x;
            contact = Time.time;
            GameAudio.Play("SolarBurst", .62f);
        }

        public void Tick(Camera camera)
        {
            if (!Active) return;
            float elapsed = Time.time - fired;
            if (flying && Time.timeScale > 0)
            {
                if (!camera) { Stop(); return; }
                limit = Player.ShotLimit(camera, start, facing);
                Travel(elapsed);
                if (distance >= limit - .001f) flying = false;
            }
            if (!flying && Time.time - contact >= .8f)
            {
                view.enabled = false;
                return;
            }

            // Keep the head and trail inside the texture, using pixel-aligned world offsets.
            float shift = Mathf.Max(0, Mathf.Floor((distance - 12) * 16) / 16);
            view.transform.rotation = Quaternion.identity;
            view.transform.position = start + Vector2.right * (facing * (shift + SolarPixels.Offset / 16f));
            art.Draw(-1, elapsed, power, distance - shift, flying, Time.time - contact,
                contactX - shift, float.PositiveInfinity, tier);
        }

        public void Stop() => view.enabled = false;
        public void Dispose() => art.Dispose();
    }

    private void LateUpdate()
    {
        if (health.IsDead) { Clear(); return; }
        zenith?.Tick(gameplayCamera);
        foreach (var shot in flights) shot.Tick(gameplayCamera);
        if (!active) return;
        float age = Time.time - started;
        float flight = released ? Time.time - fired : -1;
        if (flight >= .7f)
        {
            EndCast();
            return;
        }
        stance.transform.rotation = front.transform.rotation = rear.transform.rotation = Quaternion.identity;
        stance.sprite = poses[released ? (flight < .33f ? 1 : 3) : (age < .16f ? 3 : 0)];
        stance.flipX = front.flipX = rear.flipX = facing < 0;
        stance.transform.position = origin;
        if (castTier == 3) return;
        front.transform.position = rear.transform.position = origin + Vector2.up + Vector2.right * (facing * SolarPixels.Offset / 16f);
        pixels.Draw(age, flight, power, 0, false, float.PositiveInfinity, 0, Time.time - guarded, castTier);
    }

    public void Clear()
    {
        zenith?.Stop();
        foreach (var shot in flights) shot.Stop();
        EndCast();
    }

    private void EndCast()
    {
        if (!active) return;
        if (!released) zenith?.Stop();
        if (stance.enabled) normal.enabled = true;
        front.enabled = rear.enabled = stance.enabled = false;
        active = false;
    }

    private void OnDestroy()
    {
        foreach (var shot in flights) shot.Dispose();
        zenith?.Dispose();
        pixels?.Dispose();
    }

    public sealed class CastState : PlayerState
    {
        private readonly SolarEclipse skill;
        private RigidbodyConstraints2D saved;
        private const float AttackBuffer = .12f;
        private float attackUntil = float.NegativeInfinity;
        public CastState(Player hero, StateMachine machine, SolarEclipse solar) : base(hero, machine, "idle")
        {
            skill = solar;
        }
        public override void Enter()
        {
            base.Enter();
            saved = rb.constraints;
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
            skill.Begin();
        }
        public override void Update()
        {
            // Skip PlayerState's dash handling until the cast has finished.
            if (!skill.active) { stateMachine.ChangeState(player.idleState); return; }
            // A tap just before the freeze should land on release, never during the charge.
            if (skill.castTier == 3 && input.Player.Attack.WasPressedThisFrame())
                attackUntil = Time.time + AttackBuffer;
            if (!skill.released) skill.Aim();
            if (!skill.released) return;

            if (skill.castTier == 3 && Time.time <= attackUntil && player.groundDetect)
                stateMachine.ChangeState(player.basicAttackState);
            else if (skill.castTier == 3 || Time.time - skill.fired >= Recovery)
                stateMachine.ChangeState(player.idleState);
        }
        public override void Exit()
        {
            rb.constraints = saved;
            skill.normal.enabled = true;
            skill.stance.enabled = false;
            if (!skill.released) skill.EndCast();
            player.Skills.ResetSequence();
            base.Exit();
        }
    }
}