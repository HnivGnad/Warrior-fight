using UnityEngine;
using static MobCombatFx;

public sealed class ForgeShot : MonoBehaviour
{
    private SpriteRenderer view;
    private Sprite[] frames;
    private Vector2 direction;
    private float damage, start;
    private LayerMask ground;
    private bool wave;
    public LastToll Owner { get; private set; }

    // Ignore one-way ledges for targeting and airborne shots.
    private static RaycastHit2D Cast(Vector2 origin, Vector2 delta, float radius, int mask) =>
        EnemyProjectileCast.First(origin, delta.normalized, delta.magnitude, radius, mask, solidOnly: true);

    public static bool Blocked(Vector2 from, Vector2 to, LayerMask mask) =>
        Cast(from, to-from, .02f, mask);

    public static void Fire(Sprite[] frames, Vector2 at, Vector2 direction, float damage, LayerMask ground, bool wave, LastToll owner = null)
    {
        var shot = new GameObject(wave ? "Forge shockwave" : "Cinder").AddComponent<ForgeShot>();
        shot.transform.position = at;
        shot.frames = frames;
        shot.Owner = owner;
        shot.wave = wave;
        shot.ground = ground;
        shot.direction = direction;
        shot.damage = damage;
        shot.start = WorldClock.Now;
        // Existing flame frames use a bottom pivot. Keep the root at the cast center.
        shot.view = new GameObject("Flame").AddComponent<SpriteRenderer>();
        shot.view.transform.SetParent(shot.transform, false);
        shot.view.sortingLayerName = "Enemy";
        shot.view.sortingOrder = 4;
        shot.view.sprite = frames[0];
        if (wave)
        {
            shot.view.transform.localPosition = Vector3.down * .25f;
            shot.view.transform.localScale = new Vector3(1.22f,.78f,1);
            shot.view.transform.localRotation = Quaternion.Euler(0,0,22*direction.x);
        }
        else
        {
            shot.transform.up = -direction;
            shot.view.enabled = !owner;
            shot.view.transform.localScale = new Vector3(.68f,.61f,1);
            shot.view.transform.localPosition = Vector3.down * .25f;
            Track(shot.transform, direction, Tone.Ember, owner != null);
        }
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        float age = WorldClock.Now - start;
        if (age > (Owner ? 2.8f : wave ? .72f : 1.85f)) { Destroy(gameObject); return; }
        view.sprite = frames[(int)(age*16) % frames.Length];
        Vector2 from = transform.position;
        Vector2 step = direction * ((Owner ? 9 : wave ? 7.5f : 5.4f) * Time.fixedDeltaTime);
        if (wave && !Physics2D.Raycast(from+step,Vector2.down,.45f,ground))
        {
            Destroy(gameObject);
            return;
        }
        if (wave && (int)(age*18) != (int)((age-Time.fixedDeltaTime)*18))
            Play(Move.Splash,Tone.Ember,from + Vector2.down*.24f,(int)direction.x,.52f,.18f);
        var hit = Cast(from,step,.2f,ground.value | LayerMask.GetMask("Player"));
        Vector2 end = from + (hit ? direction * hit.distance : step);
        if (!BloodSlashFront.Intercept(from,end,new Vector2(.2f,.2f),Owner != null))
        {
            if (!hit) { transform.position = end; return; }
            if (hit.collider.TryGetComponent<Player>(out var player))
                player.GetComponent<Entity_Health>().TakeDamage(damage,transform);
        }
        Play(Move.Impact,Tone.Ember,end);
        Destroy(gameObject);
    }
}
