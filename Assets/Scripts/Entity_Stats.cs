using UnityEngine;

public class Entity_Stats : MonoBehaviour
{
    internal bool Empowered { get; private set; }

    internal void SetPhoenixStats(bool active)
    {
        Empowered = active;
        major.strength.PhoenixBonus = active ? 8 : 0;
        major.agiliti.PhoenixBonus = active ? 20 : 0;
        major.intelligence.PhoenixBonus = active ? 5 : 0;
        major.vitality.PhoenixBonus = active ? 20 : 0;
    }

    public Stat maxHealth;
    public Stat_MajorGroup major;
    public Stat_OffenseGroup offense;
    public Stat_DefenseGroup defense;


    public float GetPhysicalDamage()
    {
        float baseDamage = offense.damage.GetValue();
        float bonusDamage = major.strength.GetValue();
        float totalBaseDamage = baseDamage + bonusDamage;

        float baseCritChance = offense.critChance.GetValue();
        float bonusCritChance = major.agiliti.GetValue() * .3f; //Chance from agility: +0.3% per AGI
        float critChance = baseCritChance + bonusCritChance;

        float baseCritPower = offense.critPower.GetValue();
        float bonusCritPower = major.strength.GetValue(); //Chance from Strength: +0.3% per AGI
        float critPower = (baseCritPower + bonusCritPower) / 100; //Total crit power as multiplier 

        bool isCrit = Random.Range(0, 100) < critChance;
        float finalDamage = isCrit ? totalBaseDamage * critPower : totalBaseDamage;

        return finalDamage;

    }
    public float GetMaxHealth()
    {
        float baseHp = maxHealth.GetValue();
        float bonusHp = major.vitality.GetValue();

        float hp = baseHp + bonusHp;
        if (!TryGetComponent<Enemy>(out var enemy)) return hp;
        // The first duel is playable before the hero learns any spells.
        if (enemy is FallenCaptain) return hp;
        float baseEnemyHp = Mathf.Round(hp * (enemy.IsBoss ? 1.25f : 1.15f));
        return Mathf.Round(baseEnemyHp * Campaign.EnemyScaling(gameObject.scene).health);
    }
    public float GetEvasion()
    {
        // Player dodge rating converts separately from the flat agility bonus.
        float baseEvasion = defense.evasion.GetValue();
        if (TryGetComponent<Player>(out _)) baseEvasion *= .4f;
        float bonusEvasion = major.agiliti.GetValue() * .5f;

        float totalEvasion = baseEvasion + bonusEvasion;
        float evasionCap = 85f;

        float finalEvasion = Mathf.Clamp(totalEvasion, 0, evasionCap);

        return finalEvasion;
    }
}
