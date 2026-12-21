using System.Collections.Generic;
using UnityEngine;
using static ZenithPixels;

// One cast owns its ground marks until the last ember fades, even after
// the player recovers control. Aiming never moves an already released strike.
internal sealed class ZenithCast : System.IDisposable
{
    private readonly ZenithPixels art = new(FloorPadding);
    private readonly Vector2[] sites = new Vector2[3];
    private readonly HashSet<Enemy_Health> struck = new();
    private readonly HashSet<Enemy_Health> affected = new();
    private readonly Player hero;
    private readonly SpriteRenderer view, shade;
    private readonly Sprite solid;
    private Vector2 origin;
    private int direction, next, lastFrame;
    private float damage, start, range;
    private bool released;
    private const float ReleaseFrame = SolarEclipse.ChargeSeconds * Rate;

    public ZenithCast(Player player)
    {
        hero = player;
        ground.SetLayerMask(hero.whatIsGround);
        ground.useTriggers = false;
        solid = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
        shade = Layer("Eclipse sky", solid, 10);
        view = Layer("Thiên Phạt", art.Sprite, 11);
    }

    private SpriteRenderer Layer(string label, Sprite sprite, int order)
    {
        var layer = new GameObject(label).AddComponent<SpriteRenderer>();
        layer.transform.SetParent(hero.transform, false);
        layer.sortingLayerID = hero.anim.GetComponent<SpriteRenderer>().sortingLayerID;
        layer.sortingOrder = order;
        layer.sprite = sprite;
        layer.enabled = false;
        return layer;
    }

    public void Begin(Vector2 feet, int facing, Camera camera, float strength)
    {
        origin = feet;
        start = Time.time;
        damage = SolarEclipse.Damage(strength, 3);
        released = false;
        struck.Clear();
        affected.Clear();
        next = 0;
        view.enabled = shade.enabled = true;
        Aim(facing, camera);
    }

    // Grid cells are one world unit. Measure the continuous solid section
    // on this ray, not a TilemapCollider's bounds or individual tile widths.
    private const float ThinWall = 1f;
    private const float Pixel = 1f / 16f;
    private readonly List<Collider2D> solids = new();
    private readonly List<RaycastHit2D> terrain = new();
    private ContactFilter2D ground;

    private static bool PassThrough(Collider2D col) =>
        col.usedByEffector || col.isTrigger || col.bounds.size.y <= .5f;

    private bool SolidAt(Vector2 point)
    {
        Physics2D.OverlapPoint(point, ground, solids);
        foreach (var col in solids)
            if (!PassThrough(col)) return true;
        return false;
    }

    private float Reach(Vector2 from, Vector2 forward, float limit)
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

    private bool FindFloor(Vector2 forward, float distance, out Vector2 site)
    {
        site = default;
        // A projected mark can land inside a narrow pillar. Slide it to the
        // first clear pixel beyond the pillar before tracing down to the floor.
        while (distance < range && SolidAt(origin + forward * distance + Vector2.up))
            distance += Pixel;
        if (distance >= range) return false;
        Vector2 above = origin + forward * distance + Vector2.up;
        Physics2D.Raycast(above, Vector2.down, ground, terrain, 6.5f);
        // A one-way ledge never shadows the terrain below it. Over a pit,
        // keep the bridge itself as the last available impact surface.
        bool bridge = false;
        foreach (var hit in terrain)
        {
            if (hit.normal.y < .5f || hit.fraction <= 0) continue;
            site = hit.point;
            if (!PassThrough(hit.collider)) return true;
            bridge = true;
        }
        return bridge;
    }

    public void Aim(int facing, Camera camera)
    {
        direction = facing;
        lastFrame = -1;
        view.flipX = facing < 0;
        Vector2 forward = Vector2.right * facing;
        range = Mathf.Clamp(Player.ShotLimit(camera, origin, facing) - .35f, 0, 15.125f);
        range = Reach(origin + Vector2.up, forward, range);

        // Shrink the spacing in narrow rooms. Snap to actual walkable surfaces,
        // skipping empty pits rather than spawning invisible airborne damage.
        float span = Mathf.Max(0, range - Mathf.Min(1.6875f, range * .16f));
        for (int i = 0; i < sites.Length; i++)
        {
            float distance = span * (63 + i * 76) / 215;
            art.Valid[i] = range >= .4f && FindFloor(forward, distance, out sites[i]);
            // When a seal straddles a gap, prefer a nearby lip over open air.
            float search = Mathf.Min(SealRadius * Pixel, span * .16f);
            for (float offset = .25f; !art.Valid[i] && offset <= search; offset += .25f)
                art.Valid[i] = FindFloor(forward, distance + offset, out sites[i])
                    || FindFloor(forward, distance - offset, out sites[i]);
            if (!art.Valid[i]) continue;

            // The sprite rounds to whole pixels. Use the same centers for physics.
            Vector2 delta = sites[i] - origin;
            var grid = new Vector2(Mathf.Round(Mathf.Abs(delta.x) / Pixel), Mathf.Round(-delta.y / Pixel));
            art.Marks[i] = Feet + grid;
            sites[i] = origin + new Vector2(direction * grid.x, -grid.y) * Pixel;
        }
        float top = camera.ViewportToWorldPoint(new Vector3(.5f, 1, camera.WorldToViewportPoint(origin).z)).y;
        art.SunCenter = Feet + new Vector2(Mathf.Round(span * 139 / 215 / Pixel),
            -Mathf.Round(Mathf.Clamp((top - origin.y) / Pixel - 35, 50, 88)));
    }

    public void Release()
    {
        WorldClock.Freeze(hero);
        released = true;
        start = Time.time;
    }

    public void Tick(Camera camera)
    {
        if (!view.enabled) return;
        if (!camera) { Stop(); return; }
        float frame = (Time.time - start) * Rate + (released ? ReleaseFrame : 0);
        if (frame >= End && next > 3) { Stop(); return; }

        shade.transform.rotation = view.transform.rotation = Quaternion.identity;
        Vector3 center = camera.transform.position;
        shade.transform.position = new Vector3(center.x, center.y, hero.transform.position.z);
        shade.transform.localScale = new Vector3(camera.orthographicSize * camera.aspect * 2.1f, camera.orthographicSize * 2.1f, 1);
        shade.color = new Color(.046f, .024f, .106f, Darkness(frame));
        view.transform.position = origin + new Vector2(direction * (Width / 2 - Feet.x - .5f), Feet.y - Height / 2 + .5f - FloorPadding / 2) / 16;

        // Consume every elapsed event, including frames skipped by hit stop.
        while (released && next < 3 && frame >= FirstStrike + Interval * next)
        {
            if (art.Valid[next])
            {
                hero.ZenithImpact(false, direction);
                GameAudio.Play("ZenithRay", .73f, .9f + next * .12f);
                Hit(next, false);
            }
            next++;
        }
        if (released && next == 3 && frame >= Blast)
        {
            struck.Clear();
            if (art.Valid[0] || art.Valid[1] || art.Valid[2])
            {
                hero.ZenithImpact(true, direction);
                GameAudio.Play("ZenithBlast", .9f);
            }
            for (int i = 0; i < sites.Length; i++)
                if (art.Valid[i]) Hit(i, true);
            next++;
            WorldClock.Resume();
            // Frozen positions are authoritative until both damage passes finish.
            foreach (var target in affected)
                if (target && !target.IsDead) target.RepelAfterZenith(direction);
            affected.Clear();
        }
        int index = Mathf.FloorToInt(frame);
        if (lastFrame == index) return;
        lastFrame = index;
        art.Draw(index);
    }

    private void Hit(int i, bool blast)
    {
        Vector2 site = sites[i];
        int mask = LayerMask.GetMask("Enemy");
        float x = (site.x - origin.x) * direction;
        float radius = (blast ? BlastRadius : SealRadius) / 16f;
        float left = Mathf.Max(0, x - radius), right = Mathf.Min(range, x + radius);
        Vector2 center = new(origin.x + direction * (left + right) * .5f, site.y + .25f);
        // The luminous ground ring and the airborne part of the attack share
        // one damage allowance per enemy, even if several seals overlap.
        foreach (var col in Physics2D.OverlapBoxAll(center, new Vector2(right - left, .5f), 0, mask))
            Damage(col, blast);

        if (blast)
        {
            // Taper the flame above the broad base, matching the pixel silhouette.
            for (int band = 0; band < 5; band++)
            {
                float width = 2 * radius * (1 - Mathf.Pow((band + .5f) / 5, 1 / 1.65f));
                float height = FlameHeight / 80f;
                center = site + Vector2.up * ((band + .5f) * height);
                foreach (var col in Physics2D.OverlapBoxAll(center, new Vector2(width, height), 0, mask))
                    Damage(col, true);
            }
        }
        else
        {
            Vector2 sun = origin + new Vector2(direction * (art.SunCenter.x - Feet.x), Feet.y - art.SunCenter.y) / 16;
            Vector2 beam = sun - site;
            float angle = Vector2.SignedAngle(Vector2.up, beam);
            foreach (var col in Physics2D.OverlapBoxAll((sun + site) * .5f,
                new Vector2(BeamWidth / 16f, beam.magnitude), angle, mask))
                Damage(col, false);
        }
    }

    private void Damage(Collider2D col, bool blast)
    {
        var target = col.GetComponentInParent<Enemy_Health>();
        if (!target || target.IsDead || struck.Contains(target)) return;
        float a = (col.bounds.min.x - origin.x) * direction;
        float b = (col.bounds.max.x - origin.x) * direction;
        if (Mathf.Min(a, b) >= range || Mathf.Max(a, b) <= 0) return;
        struck.Add(target);
        if (!target.TakeZenith(damage * (blast ? .6f : .4f), hero)) return;
        affected.Add(target);
        hero.CombatFx.Flash(col.bounds.center, 0);
    }

    public void Stop()
    {
        if (released) WorldClock.Resume();
        affected.Clear();
        released = false;
        view.enabled = shade.enabled = false;
    }

    public void Dispose()
    {
        if (released) WorldClock.Resume();
        art.Dispose();
        Object.Destroy(solid);
    }
}
