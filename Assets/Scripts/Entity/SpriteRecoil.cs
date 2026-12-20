using UnityEngine;

// Only offset the visual child. AI, hitboxes, spell origins and patrol limits stay fixed.
[DefaultExecutionOrder(250)]
public sealed class SpriteRecoil : MonoBehaviour
{
    private Transform visual;
    private Vector3 rest, applied;
    private float start;
    private int displacement;

    public static void Kick(Entity unit, int side, int pixels)
    {
        if (unit is Enemy { MovementLocked: true }) return;
        SpriteRenderer sprite = unit is HollowWarden w ? w.body :
            unit is NautilusRegent r ? r.body : unit.GetComponentInChildren<SpriteRenderer>();
        if (!sprite || sprite.transform == unit.transform) return;
        if (!unit.TryGetComponent(out SpriteRecoil recoil))
            recoil = unit.gameObject.AddComponent<SpriteRecoil>();
        recoil.visual = sprite.transform;
        recoil.start = Time.time;
        recoil.displacement = side * pixels;
        recoil.enabled = true;
    }

    private void Restore()
    {
        // A pose change may already have put the sprite back, at a different offset.
        if (visual && visual.localPosition == applied) visual.localPosition = rest;
    }

    private void OnDisable() => Restore();

    private void LateUpdate()
    {
        if (!visual) { enabled = false; return; }
        Restore();
        float t = (Time.time - start) / .21f;
        if (t >= 1) { enabled = false; return; }
        rest = visual.localPosition;
        float spring = Mathf.Cos(5*t)*(1-t)*(1-t);
        float dx = Mathf.Round(displacement*spring)/16f;
        visual.position += Vector3.right*dx;
        applied = visual.localPosition;
    }
}
