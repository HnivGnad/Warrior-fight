using static MobCombatFx;
using UnityEngine;

public class Enemy_Health : Entity_Health {
    private ZenithBurn burn;
    private Enemy enemy => GetComponent<Enemy>();

    protected override void UpdateHealthBar()
    {
        if (IsDead)
        {
            if (burn) burn.enabled = false;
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
    private enum Hit { Normal, Grasp, Hook, Zenith, Ember }

    internal bool TakeZenith(float damage, Player caster)
    {
        if (!ResolveHit(damage, caster.transform, Hit.Zenith)) return false;
        if (!IsDead)
        {
            if (!burn) burn = gameObject.AddComponent<ZenithBurn>();
            burn.Ignite();
        }
        return true;
    }

    internal void RepelAfterZenith(int direction)
    {
        if (burn) burn.Repel(direction);
    }

    internal bool Ember(float damage, Player caster) => ResolveHit(damage, caster.transform, Hit.Ember);

    public bool TryGrasp(float damage, Transform caster) => ResolveHit(damage, caster, Hit.Grasp);
    public bool TryHook(float damage, Transform caster) => ResolveHit(damage, caster, Hit.Hook);

    public bool TakeBasicAttack(float damage, Transform attacker, int swing) =>
        ResolveHit(damage, attacker, Hit.Normal, swing);

    private bool ResolveHit(float damage, Transform damageDealer, Hit hit, int swing = 0)
    {
        if (IsDead) return false;
        if (damageDealer.TryGetComponent<Player>(out var source)) damage *= source.Power;
        if (hit != Hit.Zenith && burn && burn.isActiveAndEnabled && damageDealer.TryGetComponent<Player>(out _))
            damage *= ZenithBurn.DamageMultiplier;
        if (swing > 0 && enemy is FallenCaptain captain && captain.BlocksBlade(damageDealer)) return false;
        if (enemy is LastToll toll)
        {
            if (!toll.InCombat) return false;
            if (!toll.Awakened) damage *= .8f;
        }
        if (enemy is NautilusRegent regent)
        {
            if (regent.Guarding) return false;
            damage *= regent.DamageScale;
        }

        if (enemy is RuinsEnemy ruins && ruins.Guarding)
        {
            GameAudio.Near("Guard",transform.position);
            Play(Move.Impact, ruins.Palette, transform.position + Vector3.right * ruins.facingDir);
            return hit is Hit.Grasp or Hit.Hook;
        }

        if (enemy is Enemy_Skeleton skeleton && skeleton.Blocks(damageDealer))
        {
            GameAudio.Near("Guard",transform.position);
            Play(Move.Impact, skeleton.Palette, transform.position + Vector3.right * skeleton.facingDir);
            return hit is Hit.Grasp or Hit.Hook;
        }

        // Periodic heat must not knock targets out of the field or trigger hit stop.
        if (hit == Hit.Ember)
        {
            ReduceHp(damage);
            if (!IsDead && !enemy.MovementLocked) enemy.TryEnterBattleState(damageDealer);
            return true;
        }

        bool wasHit = ApplyDamage(damage, damageDealer, swing);

        if (wasHit == false)
            return false;

        if (damageDealer.TryGetComponent<Player>(out var attacker))
        {
            if (damage > 0 && hit != Hit.Hook) attacker.ConfirmHit(swing == 3);
            if (!IsDead && !enemy.MovementLocked) enemy.TryEnterBattleState(damageDealer);
        }

        return true;
    }
}
