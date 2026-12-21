using static MobCombatFx;
using UnityEngine;

public class Entity_Combat : MonoBehaviour
{
    private Entity_VFX vfx;
    public float damage = 10;

    [Header("target details")]
    [SerializeField] Transform targetCheck;
    [SerializeField] float targetRadius = 1;
    [SerializeField] LayerMask whatIsTarget;

    private void Awake()
    {
        vfx = GetComponent<Entity_VFX>();
    }
    public virtual void PerformAttack() => ResolveAttack(damage);

    protected void ResolveAttack(float hitDamage, int swing = 0)
    {


        TryGetComponent<Enemy_Skeleton>(out var skeleton);
        if (skeleton)
        {
            Interrupt(GetComponent<Collider2D>());
            skeleton.Swing(Mathf.Abs(targetCheck.position.x - transform.position.x) + targetRadius);
        }
        foreach (var target in GetDetectCollider())
        {
            IDamagable damagable = target.GetComponent<IDamagable>();

            if (damagable == null) continue;

            bool targetGotHit = swing > 0 && damagable is Enemy_Health enemy
                ? enemy.TakeBasicAttack(hitDamage, transform, swing)
                : damagable.TakeDamage(hitDamage, transform);

            if (targetGotHit)
            {
                if (skeleton) Play(Move.Impact, skeleton.Palette, target.bounds.center);
                vfx.CreateOnHitVfx(target.transform);
                if (TryGetComponent<Player>(out var hero)) hero.CombatFx.Flash(target.bounds.center, 0);
            }

        }
    }
    protected Collider2D[] GetDetectCollider()
    {
        return Physics2D.OverlapCircleAll(targetCheck.position, targetRadius, whatIsTarget);
    }
    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(targetCheck.position, targetRadius);
    }
}
