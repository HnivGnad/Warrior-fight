using UnityEngine;

public class Player_Combat : Entity_Combat
{
    [SerializeField, Min(1f)] private float finisherMultiplier = 1.5f;

    public override void PerformAttack()
    {
        if (TryGetComponent<BloodSlash>(out var skill) && skill.IsCasting)
            skill.Release();
        else
        {
            // Release on the contact frame shared with the damage check.
            var hero = GetComponent<Player>();
            if (!hero.IsJumpAttacking) hero.basicAttackState.MarkReleased();
            int swing = hero.IsJumpAttacking ? 0 : hero.anim.GetInteger("basicAttackIndex");
            GameAudio.Play(swing switch {
                0 => "Boom", 2 => "Backhand", 3 => "Cleave", _ => "Slash"
            }, .67f);
            bool finisher = swing == 3;
            if (hero.Empowered && swing > 0) hero.Phoenix.Fire(swing, damage);
            ResolveAttack(finisher ? damage * finisherMultiplier : damage, swing);
        }
    }

    [Header("Counter attack details")]
    [SerializeField] private float counterRecovery = 0.25f;
    public bool CounterAttackPerformed()
    {
        bool hasPerformedCounter = false;

        foreach(var target in GetDetectCollider())
        {
            ICounterable counterable = target.GetComponent<ICounterable>();

            if(counterable == null)
                continue;

            if (counterable.CanBeCountered)
            {
                counterable.HandleCounter();
                hasPerformedCounter = true;
            }

        }

        return hasPerformedCounter;
    }

    public float GetCounterRecoveryDuration() => counterRecovery;
}
