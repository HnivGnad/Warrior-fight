using UnityEngine;
using System.Collections.Generic;

internal sealed class SkillTerrain
{
    public SkillTerrain(LayerMask mask) => ground.SetLayerMask(mask);
    // Grid cells are one world unit. Measure the continuous solid section
    // on this ray, not a TilemapCollider's bounds or individual tile widths.
    internal const float ThinWall = 1f;
    internal const float Pixel = 1f / 16f;
    internal readonly List<Collider2D> solids = new();
    internal readonly List<RaycastHit2D> terrain = new();
    internal ContactFilter2D ground;

    internal static bool PassThrough(Collider2D col) =>
        col.usedByEffector || col.isTrigger || col.bounds.size.y <= .5f;

    internal bool SolidAt(Vector2 point)
    {
        Physics2D.OverlapPoint(point, ground, solids);
        foreach (var col in solids)
            if (!PassThrough(col)) return true;
        return false;
    }

    internal float Reach(Vector2 from, Vector2 forward, float limit)
    {
        float cursor = 0;
        while (cursor < limit)
        {
            Physics2D.Raycast(from + forward * cursor, forward, ground, terrain, limit - cursor);
            bool found = false;
            foreach (var contact in terrain)
            {
                if (PassThrough(contact.collider)) continue;
                float entry = cursor + contact.distance;
                // Look past the screen edge too, so a clipped thick wall stays solid.
                float probe = entry + Pixel * .5f;
                while (SolidAt(from + forward * probe))
                {
                    if (probe - entry > ThinWall) return entry;
                    probe += Pixel;
                }
                cursor = probe;
                found = true;
                break;
            }
            if (!found) break;
        }
        return limit;
    }

}
