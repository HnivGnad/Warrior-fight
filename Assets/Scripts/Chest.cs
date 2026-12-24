using UnityEngine;

public class Chest : MonoBehaviour, IDamagable
{
    private bool opened;
    private Player recipient;
    private SpriteRenderer clasp;
    private static Sprite gilding;
    private static readonly int OpenState = Animator.StringToHash("chestOpen");

    // Each spot is on a reachable ledge before the exit.
    private static readonly Vector2[] Ledges = {
        new(64.5f, -1), new(99.5f, 2), new(76.5f, -.5f), new(105, 2), new(37.5f, -2), new(103, 3), new(84.5f, 1.6f)
    };

    internal static void PlaceEvolutionChest(Player hero)
    {
        int map = Campaign.Map;
        if (map < 0 || map >= Ledges.Length || hero.Evolution.Claimed(map)) return;
        var chest = Instantiate(Resources.Load<Chest>("EvolutionChest"),
            Ledges[map] + Vector2.up * .65f, Quaternion.identity);
        chest.recipient = hero;
        var view = chest.anim.GetComponent<SpriteRenderer>();
        view.color = new Color(1f, .88f, .64f);
        chest.clasp = new GameObject("Gilded lock").AddComponent<SpriteRenderer>();
        chest.clasp.transform.SetParent(view.transform, false);
        chest.clasp.sortingLayerID = view.sortingLayerID;
        chest.clasp.sortingOrder = view.sortingOrder + 1;
        chest.clasp.sprite = LockSprite();
    }

    // Coordinates match the 37 x 22 closed chest, including the angled right panel.
    private static Sprite LockSprite()
    {
        if (gilding) return gilding;
        var tex = new Texture2D(37, 22, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        tex.SetPixels32(new Color32[37 * 22]);
        Color32 bronze = new(158, 76, 28, 255), gold = new(255, 190, 55, 255);
        Color32 light = new(255, 244, 171, 255), ink = new(43, 22, 34, 255);
        for (int x = 1; x < 33; x++)
        {
            tex.SetPixel(x, 12, x < 23 ? gold : bronze);
            tex.SetPixel(x, 2, x < 23 ? bronze : ink);
        }
        foreach (int x in new[] { 2, 20 })
        {
            for (int y = 3; y <= 14; y++) tex.SetPixel(x, y, bronze);
            foreach (int y in new[] { 3, 11, 13 }) tex.SetPixel(x, y, light);
        }
        for (int y = -4; y <= 4; y++)
        for (int x = -4; x <= 4; x++)
        {
            int d = Mathf.Abs(x) + Mathf.Abs(y);
            if (d > 4) continue;
            tex.SetPixel(12 + x, 10 + y, d switch {
                4 or 2 => ink, 3 => y > 0 ? light : gold,
                1 => new Color32(54, 238, 203, 255), _ => light
            });
        }
        tex.Apply(false, true);
        return gilding = Sprite.Create(tex, new Rect(0, 0, 37, 22), Vector2.one * .5f, 32, 0, SpriteMeshType.FullRect);
    }

    private System.Collections.IEnumerator DropShard(int map)
    {
        var lid = anim;
        while (true)
        {
            var state = lid.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash == OpenState && state.normalizedTime >= 1f && !WorldClock.Frozen) break;
            yield return null;
        }
        var gem = new GameObject("Evolution shard").AddComponent<SpriteRenderer>();
        gem.transform.SetParent(transform, false);
        gem.transform.localScale = Vector3.one * .38f;
        gem.sprite = recipient.Solar.Art.Shard();
        gem.sortingLayerName = "Player";
        gem.sortingOrder = 11;

        var body = recipient.GetComponent<Collider2D>();
        var health = recipient.GetComponent<Entity_Health>();
        var bounds = GetComponent<Collider2D>().bounds;
        Vector3 origin = bounds.center + Vector3.up * .3f;
        float side = body.bounds.center.x < origin.x ? -1 : 1;
        Vector3 rest = new(origin.x, bounds.max.y + .55f, origin.z);
        // Only drop beside the chest when the same ledge continues underneath.
        var landing = Physics2D.Raycast(origin + Vector3.right * (side * 1.34f),
            Vector2.down, 1.2f, recipient.whatIsGround);
        if (landing && !landing.collider.isTrigger && landing.normal.y > .5f &&
            Mathf.Abs(landing.point.y - bounds.min.y) < .25f)
            rest = new Vector3(landing.point.x, landing.point.y + .64f, origin.z);

        float start = WorldClock.Now;
        const float flight = .56f;
        while (recipient && !health.IsDead)
        {
            float age = WorldClock.Now - start;
            float t = Mathf.Clamp01(age / flight);
            gem.transform.position = Vector3.Lerp(origin, rest, t) + Vector3.up *
                (t < 1 ? 4 * t * (1 - t) * 1.72f : .09f * Mathf.Sin((age - flight) * 4));
            if (t >= 1 && !WorldClock.Frozen && Time.timeScale > 0 && recipient.rb.simulated &&
                body.bounds.SqrDistance(gem.transform.position) <= .65f * .65f)
            {
                if (recipient.Evolution.Claim(map))
                {
                    GameAudio.Play("Select");
                    recipient.GetComponent<PlayerStatusPanel>().ShardFound();
                }
                break;
            }
            yield return null;
        }
        Destroy(gem.gameObject);
    }

    private Animator anim => GetComponentInChildren<Animator>();

    private Entity_VFX fx => GetComponent<Entity_VFX>();

    private void Awake()
    {
        // The lid animates, but the chest is scenery, never a physics obstacle.
        var body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        var bounds = GetComponent<Collider2D>().bounds;
        var floor = Physics2D.Raycast(bounds.center, Vector2.down, bounds.extents.y + 1f, LayerMask.GetMask("Ground"));
        if (floor && floor.normal.y > .5f)
            transform.position += Vector3.up * (floor.point.y - bounds.min.y);
    }

    public bool TakeDamage(float damage, Transform damageDealer)
    {
        if (opened)
            return false;

        if (recipient && (damageDealer != recipient.transform || recipient.GetComponent<Entity_Health>().IsDead ||
            recipient.Evolution.Claimed(Campaign.Map))) return false;
        opened = true;
        GameAudio.Play("Chest");
        anim.SetBool(OpenState, true);
        if (recipient)
        {
            clasp.enabled = false;
            StartCoroutine(DropShard(Campaign.Map));
        }
        fx.PlayOnDamageVFX();

        return true;
    }

}
