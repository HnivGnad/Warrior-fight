using System.Collections.Generic;
using UnityEngine;

// Projectile damage uses manual casts, so a trigger alone would miss these hits.
public sealed class BloodSlashFront : MonoBehaviour
{
    private static readonly List<BloodSlashFront> active = new();
    private Vector2 previous, current;
    private Player owner;

    public void Launch(Player player, Vector2 origin)
    {
        owner = player;
        previous = current = origin;
        active.Add(this);
    }

    private void OnDisable() => active.Remove(this);

    public void Advance(Vector2 point)
    {
        previous = current;
        current = point;
    }

    // Sweep both paths: arrows move in FixedUpdate, waves in render frames.
    public static bool Intercept(Vector2 from, Vector2 to, Vector2 halfSize, bool boss)
    {
        BloodSlashFront first = null;
        float nearest = float.PositiveInfinity;
        Vector2 path = to - from;
        float length = path.magnitude;
        var ray = new Ray(from, path.normalized);
        foreach (var front in active)
        {
            if (!front.owner) continue;
            Vector2 size = new Vector2(.12f + Mathf.Abs(front.current.x - front.previous.x), 2.25f);
            var area = new Bounds((front.previous + front.current) * .5f, size + 2 * halfSize);
            area.Expand(Vector3.forward);
            float distance = 0;
            if (!area.Contains(from) && (length == 0 || !area.IntersectRay(ray, out distance) || distance > length))
                continue;
            if (distance >= nearest) continue;
            nearest = distance;
            first = front;
        }
        if (!first) return false;
        Vector2 point = ray.GetPoint(nearest);
        first.owner.CombatFx.Flash(point, 1);
        if (boss)
        {
            first.enabled = false;
            GameAudio.Near("Guard", point, .52f);
        }
        return true;
    }
}
