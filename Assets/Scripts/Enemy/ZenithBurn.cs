using UnityEngine;
using static UnityEngine.Mathf;

// Each victim owns a single, refreshable burn. Its clock starts ticking
// when the world resumes, but the damage bonus applies on contact.
[DefaultExecutionOrder(300)]
internal sealed class ZenithBurn : MonoBehaviour
{
    public const float DamageMultiplier = 1.25f;
    public const int Ticks = 4, TickDamage = 4;
    private const float PushSeconds = .26f;
    private SpriteRenderer indicator;
    private RectTransform overheadBar;
    private SpriteRenderer bossBody;
    private Sprite[] flames;
    private float ignitionTime;
    private Collider2D hitbox;
    private Enemy enemy;
    private Enemy_Health health;
    private float nextTick, pushStart, pushSpeed;
    private int remaining;

    private void Awake()
    {
        enemy = GetComponent<Enemy>();
        health = GetComponent<Enemy_Health>();
        hitbox = GetComponent<Collider2D>();
        if (health.healthBar && health.healthBar.GetComponentInParent<Canvas>() is Canvas canvas &&
            canvas.rootCanvas.renderMode == RenderMode.WorldSpace)
            overheadBar = (RectTransform)health.healthBar.transform;
        bossBody = enemy is HollowWarden warden ? warden.body :
            enemy is NautilusRegent regent ? regent.body : enemy is LastToll toll ? toll.body : null;
        indicator = new GameObject("Thiêu đốt").AddComponent<SpriteRenderer>();
        indicator.transform.SetParent(transform, false);
        if (overheadBar) indicator.transform.localScale = Vector3.one * .67f;
        indicator.sortingLayerName = "Player";
        indicator.sortingOrder = 12;
        flames = CreateFlames();
    }

    private void LateUpdate() => PlaceIndicator();

    private void PlaceIndicator()
    {
        // Follow grouped health bars. A boss with a screen-space HUD uses its head instead.
        Vector3 position;
        if (overheadBar)
            position = overheadBar.TransformPoint(overheadBar.rect.center) + Vector3.down * (enemy is FallenCaptain ? .49f : .41f);
        else
        {
            Bounds bounds = bossBody ? bossBody.bounds : hitbox.bounds;
            position = new Vector3(bounds.center.x, bounds.max.y + .42f, transform.position.z);
        }
        int frame = FloorToInt((Time.time - ignitionTime) * 8f) % flames.Length;
        indicator.sprite = flames[frame];
        indicator.transform.SetPositionAndRotation(position, Quaternion.identity);
    }

    private static Sprite[] CreateFlames()
    {
        // Hold the base still while the tip leans and the core rises.
        string[][] frames =
        {
            new[] { "...#...", "..#r#..", "..#or#.", ".#roo#.", "#rroo#.", "#ooyor#", "#oywyr#", ".#ryr#.", "..###.." },
            new[] { "....#..", "...#r#.", "..#or#.", ".#roo#.", "#royo#.", "#oyyor#", "#oywyr#", ".#ryr#.", "..###.." },
            new[] { ".......", "....#..", "..##r#.", ".#ror#.", "#royo#.", "#oywyr#", "#oywyr#", ".#ryr#.", "..###.." },
            new[] { ".......", "...#...", "..#r#..", ".#ro#..", "#royo#.", "#oyyor#", "#oywyr#", ".#ryr#.", "..###.." },
            new[] { "..#....", ".#r#...", ".#or#..", ".#oo#..", ".#oyor#", "#royyo#", "#rywyo#", ".#ryr#.", "..###.." },
            new[] { "...#...", "..#r#..", ".#or#..", ".#oo#..", ".#oor#.", "#royyo#", "#rywyo#", ".#ryr#.", "..###.." }
        };
        const int width = 7, height = 9;
        var texture = new Texture2D(width * frames.Length, height, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var sprites = new Sprite[frames.Length];
        var pixels = new Color32[width * height];
        for (int i = 0; i < frames.Length; i++)
        {
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[(height - y - 1) * width + x] = frames[i][y][x] switch
                {
                    '#' => new Color32(32, 13, 32, 255),
                    'r' => new Color32(215, 42, 26, 255),
                    'o' => new Color32(255, 105, 18, 255),
                    'y' => new Color32(255, 199, 46, 255),
                    'w' => new Color32(255, 249, 179, 255),
                    _ => default
                };
            texture.SetPixels32(i * width, 0, width, height, pixels);
        }
        texture.Apply(false, true);
        for (int i = 0; i < sprites.Length; i++)
            sprites[i] = Sprite.Create(texture, new Rect(i * width, 0, width, height),
                Vector2.one * .5f, 16, 0, SpriteMeshType.FullRect);
        return sprites;
    }

    private void OnEnable() => Player.OnPlayerDeath += Extinguish;
    private void Extinguish() => enabled = false;

    public void Ignite()
    {
        enabled = true;
        ignitionTime = Time.time;
        indicator.enabled = true;
        PlaceIndicator();
        remaining = Ticks;
        nextTick = WorldClock.Now + 1;
    }

    public void Repel(int direction)
    {
        if (!isActiveAndEnabled || health.IsDead || enemy.MovementLocked) return;
        if (!enemy.CounterStunned && !enemy.InterruptZenith()) return;
        enemy.CancelKnockback();
        enemy.Reeling = true;
        pushStart = WorldClock.Now;
        bool boss = enemy && enemy.IsBoss;
        pushSpeed = direction * (boss ? 4.5f : 9f);
        enemy.rb.linearVelocityX = 0;
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen || !enemy.Reeling) return;
        float elapsed = WorldClock.Now - pushStart;
        if (elapsed >= PushSeconds || enemy.IsRooted || enemy.AnchorStunned || health.IsDead)
        {
            StopPush();
            return;
        }

        // Ease out through physics. Do not push a walking enemy off a ledge.
        float speed = pushSpeed * (1 - Clamp01(elapsed / PushSeconds));
        Bounds bounds = hitbox.bounds;
        Vector2 edge = new(bounds.center.x + Sign(speed) * (bounds.extents.x + .08f + Abs(speed) * Time.fixedDeltaTime),
            bounds.min.y + .24f);
        bool supported = enemy.rb.gravityScale == 0 ||
            Physics2D.Raycast(edge, Vector2.down, .68f, enemy.whatIsGround);
        enemy.rb.linearVelocityX = supported ? speed : 0;
    }

    private void StopPush()
    {
        if (!enemy || !enemy.Reeling) return;
        enemy.Reeling = false;
        if (enemy.rb && enemy.rb.simulated) enemy.rb.linearVelocityX = 0;
    }

    private void Update()
    {
        if (health.IsDead) { Extinguish(); return; }
        if (WorldClock.Frozen || WorldClock.Now < nextTick) return;
        nextTick += 1;
        remaining--;
        // No new hit, knockback, lifesteal or recursive bonus from the burn.
        health.ReduceHp(TickDamage);
        if (remaining == 0 || health.IsDead) Extinguish();
    }

    private void OnDisable()
    {
        Player.OnPlayerDeath -= Extinguish;
        StopPush();
        if (indicator) indicator.enabled = false;
    }

    private void OnDestroy()
    {
        if (indicator) Destroy(indicator.gameObject);
        if (flames == null) return;
        Destroy(flames[0].texture);
        foreach (var sprite in flames) Destroy(sprite);
    }
}
