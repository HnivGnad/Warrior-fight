using static MobCombatFx;
using UnityEngine;

public class TideBubble : MonoBehaviour
{
    private Vector2 direction;
    private float damage;
    private int hitMask;
    private float expires;

    public static void Fire(Sprite sprite, Vector2 origin, Vector2 direction, float damage, LayerMask ground)
    {
        var shot = new GameObject("Tide Bubble").AddComponent<TideBubble>();
        shot.transform.position = origin;
        shot.direction = direction;
        shot.damage = damage;
        shot.hitMask = ground.value | LayerMask.GetMask("Player");
        var view = shot.gameObject.AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.sortingLayerName = "Enemy";
        view.sortingOrder = 3;
        Track(shot.transform, direction, Tone.Foam);
        shot.expires = WorldClock.Now + 2.2f;
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        if (WorldClock.Now >= expires) { Destroy(gameObject); return; }
        float step = 5.5f * Time.fixedDeltaTime;
        var hit = EnemyProjectileCast.First(transform.position, direction, step, .26f, hitMask);
        Vector2 start = transform.position;
        Vector2 end = start + direction * (hit ? hit.distance : step);
        if (BloodSlashFront.Intercept(start, end, new Vector2(.26f, .26f), false))
        {
            enabled = false;
            Play(Move.Impact, Tone.Foam, end);
            GameAudio.Near("Splash", end, .35f, false);
            Destroy(gameObject);
            return;
        }
        if (!hit)
        {
            transform.position += (Vector3)direction * step;
            return;
        }

        if (hit.collider.TryGetComponent<Player>(out var hero)
            && hero.GetComponent<Entity_Health>().TakeDamage(damage, transform))
            hero.ApplyTideSlow();
        GameAudio.Near("Splash", hit.point, .35f, false);
        Play(Move.Impact, Tone.Foam, hit.point);
        Destroy(gameObject);
    }
}
