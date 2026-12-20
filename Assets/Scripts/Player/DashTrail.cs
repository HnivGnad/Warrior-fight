using UnityEngine;

// Snapshot the animated sprite after the Animator updates. No colliders or gameplay timers.
public sealed class DashTrail : MonoBehaviour
{
    private const float Lifetime = .13f;
    private const float Spacing = .59f;
    private readonly SpriteRenderer[] ghosts = new SpriteRenderer[3];
    private readonly Vector3[] positions = new Vector3[3];
    private readonly Quaternion[] rotations = new Quaternion[3];
    private readonly float[] born = new float[3];
    private SpriteRenderer source;
    private int cursor;
    public bool Emitting { get; private set; }
    private Player hero;
    private float lastX;
    private int travel;

    private void Awake()
    {
        hero = GetComponent<Player>();
        source = GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>();
        for (int i = 0; i < ghosts.Length; i++)
        {
            var ghost = new GameObject("Dash echo").AddComponent<SpriteRenderer>();
            ghost.transform.SetParent(transform, false);
            ghost.sortingLayerID = source.sortingLayerID;
            ghost.sortingOrder = source.sortingOrder - 1;
            ghost.sharedMaterial = source.sharedMaterial;
            ghost.enabled = false;
            ghosts[i] = ghost;
        }
    }

    public void Begin(int direction)
    {
        Clear();
        lastX = transform.position.x;
        travel = direction;
        hero.CombatFx.DashStart(direction);
        Emitting = true;
    }

    public void End() => Emitting = false;

    public void Clear()
    {
        Emitting = false;
        foreach (var ghost in ghosts) ghost.enabled = false;
    }

    private void OnDisable() => Clear();

    private void LateUpdate()
    {
        if (Emitting && source.enabled && (transform.position.x - lastX) * travel >= Spacing)
        {
            var ghost = ghosts[cursor];
            ghost.sprite = source.sprite;
            ghost.flipX = source.flipX;
            ghost.flipY = source.flipY;
            ghost.transform.localScale = source.transform.localScale;
            // Stamp the pose at the last crossed position, never on top of the hero.
            positions[cursor] = source.transform.position + Vector3.right * (lastX - transform.position.x);
            lastX = transform.position.x;
            rotations[cursor] = source.transform.rotation;
            born[cursor] = Time.time;
            ghost.enabled = true;
            cursor = (cursor + 1) % ghosts.Length;
        }
        for (int i = 0; i < ghosts.Length; i++)
        {
            var ghost = ghosts[i];
            if (!ghost.enabled) continue;
            float fade = 1 - (Time.time - born[i]) / Lifetime;
            float behind = (source.transform.position.x - positions[i].x) * travel;
            if (fade <= 0 || behind < 0 || behind > 2.15f) ghost.enabled = false;
            else
            {
                ghost.transform.SetPositionAndRotation(positions[i], rotations[i]);
                ghost.color = new Color(.55f, .88f, 1f, .41f * fade);
            }
        }
    }
}
