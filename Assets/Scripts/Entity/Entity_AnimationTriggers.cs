using UnityEngine;

public class Entity_AnimationTriggers : MonoBehaviour
{
    private Entity entity;
    private Entity_Combat entity_Combat;
    protected virtual void Awake()
    {
        entity = GetComponentInParent<Entity>();
        entity_Combat = GetComponentInParent<Entity_Combat>();
    }
    private void CurrentStateTrigger()
    {
        entity.CurrentStateAnimationTrigger();
    }
    private void AttackTrigger() {
        if (entity is Enemy_Skeleton skeleton) skeleton.ReleaseAttack();
        else entity_Combat.PerformAttack();
    }
}
