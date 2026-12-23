using System.Collections.Generic;
using UnityEngine;

internal static class EnemyProjectileCast
{
    private static readonly List<RaycastHit2D> hits = new(16);

    // Check the full step so a wall behind a dashing player still stops the shot.
    internal static RaycastHit2D First(Vector2 origin, Vector2 direction, float distance,
        float radius, int mask, bool solidOnly = false)
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(mask);
        filter.useTriggers = !solidOnly && Physics2D.queriesHitTriggers;
        if (radius > 0)
            Physics2D.CircleCast(origin, radius, direction, filter, hits, distance);
        else
            Physics2D.Raycast(origin, direction, filter, hits, distance);

        foreach (var hit in hits)
        {
            var collider = hit.collider;
            if (solidOnly && collider.usedByEffector) continue;
            if (collider.TryGetComponent<Player>(out var hero) && hero.IsDashing) continue;
            return hit;
        }
        return default;
    }
}
