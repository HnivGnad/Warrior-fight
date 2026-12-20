using static MobCombatFx;
using UnityEngine;

public class Enemy_Health : Entity_Health {
    private Enemy enemy => GetComponent<Enemy>();

    protected override void UpdateHealthBar()
    {
        if (IsDead)
        {
            enemy.ReleaseRoot();
            if (TryGetComponent(out AnchorSnare snare)) snare.enabled = false;
        }
        base.UpdateHealthBar();
        if (healthBar == null)
            return;

        var panel = healthBar.GetComponentInParent<UI_MinHealthBar>(true);
        var barRoot = panel != null ? panel.gameObject : healthBar.gameObject;
        barRoot.SetActive(!IsDead);
    }

    public override bool TakeDamage(float damage, Transform damageDealer) =>
        ResolveHit(damage, damageDealer, Hit.Normal);

    // Shields absorb damage but do not prevent a bind or hook.
    private enum Hit { Normal, Grasp, Hook }
    public bool TryGrasp(float damage, Transform caster) => ResolveHit(damage, caster, Hit.Grasp);
    public bool TryHook(float damage, Transform caster) => ResolveHit(damage, caster, Hit.Hook);

    public bool TakeFinisher(float damage, Transform attacker) =>
        ResolveHit(damage, attacker, Hit.Normal, true);

    private bool ResolveHit(float damage, Transform damageDealer, Hit hit, bool finisher = false)
    {
        if (IsDead) return false;
        if (enemy is NautilusRegent regent)
        {
            if (regent.Guarding) return false;
            damage *= regent.DamageScale;
        }

        if (enemy is RuinsEnemy ruins && ruins.Guarding)
        {
            GameAudio.Near("Guard",transform.position);
            Play(Move.Impact, ruins.Palette, transform.position + Vector3.right * ruins.facingDir);
            return hit != Hit.Normal;
        }

        if (enemy is Enemy_Skeleton skeleton && skeleton.Blocks(damageDealer))
        {
            GameAudio.Near("Guard",transform.position);
            Play(Move.Impact, skeleton.Palette, transform.position + Vector3.right * skeleton.facingDir);
            return hit != Hit.Normal;
        }

        bool wasHit = base.TakeDamage(damage, damageDealer);

        if (wasHit == false)
            return false;

        if (damageDealer.TryGetComponent<Player>(out var attacker))
        {
            if (damage > 0 && hit != Hit.Hook) attacker.ConfirmHit(finisher);
            if (!IsDead && !enemy.MovementLocked) enemy.TryEnterBattleState(damageDealer);
        }

        return true;
    }
}
