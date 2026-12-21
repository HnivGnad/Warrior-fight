using System.Collections;
using UnityEngine;

// One owner per enemy, including when a second cast lands during the recovery stun.
[DisallowMultipleComponent]
public sealed class AnchorSnare : MonoBehaviour
{
    private Enemy enemy;
    private Enemy_Health health;
    private Entity_Health caster;
    private float origin, side, initial, destination, releaseAt;
    private float animationSpeed, turnTime, reach;
    private RigidbodyInterpolation2D interpolation;
    private RigidbodyConstraints2D constraints;
    private bool reeling, released;

    public void Attach(Enemy unit, Enemy_Health hp, Player hero, float castOrigin, float slot)
    {
        if (!unit.AnchorStunned)
        {
            interpolation = unit.rb.interpolation;
            constraints = unit.rb.constraints;
            if (unit.anim) animationSpeed = unit.anim.speed;
        }
        enemy = unit;
        health = hp;
        caster = hero.GetComponent<Entity_Health>();
        origin = castOrigin;
        side = hero.facingDir;
        reeling = released = false;
        enabled = true;
        unit.AnchorStunned = true;
        unit.CancelKnockback();
        if (unit.TryGetComponent(out SpriteRecoil recoil)) recoil.enabled = false;
        unit.rb.linearVelocity = Vector2.zero;
        unit.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        // Floating wisps have no gravity to dissipate vertical contact impulses.
        if (unit.rb.gravityScale == 0)
            unit.rb.constraints |= RigidbodyConstraints2D.FreezePositionY;
        if (unit.anim) unit.anim.speed = 0;
        initial = Mathf.Max(0, (unit.rb.position.x - origin) * side);
        destination = Mathf.Min(initial, slot);
    }

    public void GroupWith(AnchorSnare other)
    {
        var a = GetComponent<Collider2D>();
        var b = other.GetComponent<Collider2D>();
        if (Physics2D.GetIgnoreCollision(a, b)) return;
        Physics2D.IgnoreCollision(a, b);
        StartCoroutine(RestoreContactWhenClear(other, a, b));
    }

    // The pair can still overlap when the stun ends. Restoring contact then
    // would make the physics solver push them apart in a single frame.
    private IEnumerator RestoreContactWhenClear(AnchorSnare other, Collider2D a, Collider2D b)
    {
        var first = health.healthBar ? health.healthBar.GetComponentInParent<UI_MinHealthBar>() : null;
        var second = other.health.healthBar ? other.health.healthBar.GetComponentInParent<UI_MinHealthBar>() : null;
        var tick = new WaitForFixedUpdate();
        while (a && b && a.isActiveAndEnabled && b.isActiveAndEnabled)
        {
            if (!isActiveAndEnabled && (!other || !other.isActiveAndEnabled) &&
                a.Distance(b).distance > Physics2D.defaultContactOffset * 2)
                break;
            if (first) first.MarkGrouped();
            if (second) second.MarkGrouped();
            yield return tick;
        }
        if (a && b) Physics2D.IgnoreCollision(a, b, false);
    }

    // The hook and every target share a clock. Interpolate each target from its
    // own starting position so their order is preserved as the gaps close.
    public static float Duration(float distance) => Mathf.Max(.28f, distance / 16f);

    private static float Progress(float distance, float elapsed) =>
        Mathf.SmoothStep(0, 1, elapsed / Duration(distance));

    public static float ReachAt(float distance, float elapsed) =>
        distance * (1 - Progress(distance, elapsed));

    public void Reel(float distance, float start)
    {
        reach = distance;
        turnTime = start;
        reeling = true;
    }

    public void Release(bool interrupted)
    {
        if (released || !enabled) return;
        released = true;
        if (interrupted) reeling = false;
        releaseAt = WorldClock.Now + 1;
    }

    private void FixedUpdate()
    {
        if (WorldClock.Frozen) return;
        if (!enemy || !enemy.AnchorStunned || !health || health.IsDead || !caster || caster.IsDead ||
            (released && WorldClock.Now >= releaseAt))
        {
            enabled = false;
            return;
        }

        var body = enemy.rb;
        if (!reeling)
        {
            body.linearVelocityX = 0;
            return;
        }

        float t = Progress(reach, Time.fixedTime - turnTime);
        float desired = Mathf.Lerp(initial, destination, t);
        float gap = (body.position.x - origin) * side - desired;
        // No outward correction or teleport when a wall interrupts the pull.
        if (gap > .001f)
        {
            float step = Mathf.Min(gap, 24f * Time.fixedDeltaTime);
            body.MovePosition(body.position - Vector2.right * (side * step));
        }
        else
        {
            body.linearVelocityX = 0;
            if (t >= 1) reeling = false;
        }
    }

    private void OnDisable()
    {
        if (!enemy || !enemy.AnchorStunned) return;
        enemy.AnchorStunned = false;
        if (enemy.rb)
        {
            enemy.rb.linearVelocityX = 0;
            enemy.rb.interpolation = interpolation;
            enemy.rb.constraints = constraints;
        }
        if (enemy.anim) enemy.anim.speed = animationSpeed;
    }
}
