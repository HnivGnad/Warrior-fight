using static MobCombatFx;
using UnityEngine;

public class SkeletonArrow : MonoBehaviour
{
    private const float Speed = 10f;
    private Vector2 direction;
    private Tone tone;
    private float damage;
    private int hitMask;
    private float expires;

    public static void Fire(Sprite sprite, Vector2 origin, int facing, float damage, LayerMask ground, Tone tone = Tone.Ember)
    {
        var arrow = new GameObject("Skeleton Arrow").AddComponent<SkeletonArrow>();
        arrow.direction = Vector2.right * Mathf.Sign(facing);
        arrow.damage = damage;
        arrow.hitMask = ground.value | LayerMask.GetMask("Player");
        arrow.transform.position = origin;
        arrow.transform.right = arrow.direction;
        var view = arrow.gameObject.AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.sortingLayerName = "Enemy";
        view.sortingOrder = 2;
        arrow.tone = tone;
        Track(arrow.transform, arrow.direction, tone);
        arrow.expires = WorldClock.Now + 2f;
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        if (WorldClock.Now >= expires) { Destroy(gameObject); return; }
        float travel = Speed * Time.fixedDeltaTime;
        var hit = EnemyProjectileCast.First(transform.position, direction, travel, 0, hitMask);
        Vector2 start = transform.position;
        Vector2 end = start + direction * (hit ? hit.distance : travel);
        if (BloodSlashFront.Intercept(start, end, new Vector2(.32f, .07f), false))
        {
            enabled = false;
            Play(Move.Impact, tone, end);
            GameAudio.Near("ArrowStick", end, .35f, false);
            Destroy(gameObject);
            return;
        }
        if (!hit)
        {
            transform.position += (Vector3)direction * travel;
            return;
        }

        if (hit.collider.TryGetComponent<Player>(out var player))
            player.GetComponent<Entity_Health>().TakeDamage(damage, transform);
        else GameAudio.Near("ArrowStick", hit.point, .36f, false);
        Play(Move.Impact, tone, hit.point);
        Destroy(gameObject);
    }
}
