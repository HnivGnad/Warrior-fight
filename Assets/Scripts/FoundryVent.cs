using UnityEngine;

public sealed class FoundryVent : MonoBehaviour
{
    public Player hero;
    public SpriteRenderer flame;
    public Sprite[] frames;
    public float offset;
    public bool bellControlled;
    private float ringAt = float.NegativeInfinity;
    public void Ring() => ringAt = WorldClock.Now;
    public void Silence() => ringAt = float.NegativeInfinity;
    private SpriteRenderer grate;
    private Entity_Health life;
    private Collider2D body;
    private float start;
    private bool struck;

    void Start()
    {
        start = WorldClock.Now;
        grate = GetComponent<SpriteRenderer>();
        life = hero.GetComponent<Entity_Health>();
        body = hero.GetComponent<Collider2D>();
    }

    void Update()
    {
        if (GameMenu.Paused || WorldClock.Frozen || life.IsDead) return;
        float t = Mathf.Repeat(WorldClock.Now - start + offset, 4);
        if (bellControlled) t = WorldClock.Now - ringAt < 2 ? 2 + WorldClock.Now - ringAt : 0;
        bool active = t >= 3;
        float warning = Mathf.InverseLerp(2, 3, t);
        grate.color = Color.Lerp(new Color(.48f,.45f,.58f), Color.white, warning);
        flame.enabled = warning > 0;
        if (!active) struck = false;
        if (!flame.enabled) return;
        flame.sprite = frames[(int)(t * 13) % frames.Length];
        float height = active ? 2.45f * Mathf.Clamp01(Mathf.Min(t-3,4-t)*8) : warning * .55f;
        flame.transform.localScale = new Vector3(1.6f / flame.sprite.bounds.size.x, height / flame.sprite.bounds.size.y, 1);
        flame.transform.localPosition = Vector3.up * .335f;
        // The grate top is flush with the walkable surface.
        if (!active || struck || height < .25f) return;
        var heat = new Bounds(transform.position + Vector3.up * (.375f + height*.45f),
            new Vector3(1.22f, height*.9f, 3));
        if (!heat.Intersects(body.bounds)) return;
        struck = true;
        // Environmental heat cannot be dodged by the combat evasion stat.
        life.ReduceHp(18);
    }
}

