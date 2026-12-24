using UnityEngine;
using UnityEngine.UI;

public class Entity_Health : MonoBehaviour, IDamagable
{
    public Slider healthBar;
    private float EnemyDamageScale => 1.2f * Campaign.EnemyScaling(gameObject.scene).damage;
    private float nextDirectHit;

    protected Entity_VFX entity_VFX;
    protected Entity entity;
    private Entity_Stats stats;

    [SerializeField] protected bool isDead;
    [SerializeField] float currentHp;

    [Header("On Damage Knockback")]
    [SerializeField] private Vector2 knockbackPower = new Vector2(1.5f, 2.5f);
    [SerializeField] private Vector2 heavyKnockbackPower = new Vector2(3.5f, 3.5f);
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private float heavyKnockbackDuration = .5f;
    [Header("On Heavy Damage")]
    [SerializeField] private float heavyDamageThreshold = .3f;


    protected virtual void Awake() {
        entity_VFX = GetComponent<Entity_VFX>();
        entity = GetComponent<Entity>();
        stats = GetComponent<Entity_Stats>();
        healthBar = GetComponentInChildren<Slider>();

        currentHp = stats.GetMaxHealth();
        UpdateHealthBar();
    }

    public virtual bool TakeDamage(float damage, Transform damageDealer) =>
        ApplyDamage(damage, damageDealer, 0);

    protected bool ApplyDamage(float damage, Transform damageDealer, int swing) {
        // Reject contact before the evasion roll, hit effects and knockback.
        if (isDead || entity is Player target && (target.IsDashing || Time.time < nextDirectHit)) return false;

        if (AttackEvaded())
        {
            Debug.Log($"{gameObject.name} evaded the attack!");
            return false;
        }

        if (entity is Player)
        {
            nextDirectHit = Time.time + .42f;
            damage *= Campaign.Map == 0 ? 1f : EnemyDamageScale;
        }
        Vector2 knockback = CalculateKnockback(damage, damageDealer);
        float duration = CalculateDuration(damage);

        entity_VFX?.PlayOnDamageVFX();

        bool handled = swing > 0 && damage > 0 && damage < currentHp &&
            entity is Enemy enemy && enemy.HandleBasicSwing(swing);
        if (!handled && entity is not Enemy { MovementLocked: true } && !(entity is Player hero && hero.Solar && hero.Solar.Holding))
            entity?.ReciveKnockback(knockback, duration);

        if (damage > 0 && damage < currentHp)
            MobCombatFx.React(entity, knockback, duration, IsHeavyDamage(damage));
        ReduceHp(damage);

        return true;
    }
    private bool AttackEvaded() => Random.Range(0, 100) < stats.GetEvasion();
    

    public void EnemyDamageTick(float damage) => ReduceHp(damage * EnemyDamageScale);

    public void FallOutOfMap()
    {
        if (isDead || entity is not Player) return;
        currentHp = 0;
        Die();
        entity.rb.simulated = false;
        UpdateHealthBar();
    }

    public virtual void ReduceHp(float damage) {
        if (isDead) return;
        if (damage > 0 && entity is Player hurtPlayer)
        {
            // Poison and fire vents bypass ApplyDamage. Skip only ticks during the dash.
            if (hurtPlayer.IsDashing) return;
            hurtPlayer.DelayPassiveRegen();
            GameAudio.Near("Hurt",transform.position);
        }
        // Includes damage-over-time ticks that do not pass through TakeDamage.
        if (damage > 0 && entity is Player player && player.Solar && player.Solar.Charging)
        {
            damage *= SolarEclipse.DamageTaken;
            player.Solar.GuardHit();
        }
        if (entity is Player { Empowered: true }) damage *= .8f;
        ApplyHealthLoss(damage);
    }

    // A fall costs a fixed fraction even during a dash or a damage reduction buff.
    internal void FallPenalty(float penalty)
    {
        if (isDead || !(entity is Player player)) return;
        player.DelayPassiveRegen();
        GameAudio.Near("Hurt", transform.position);
        ApplyHealthLoss(stats.GetMaxHealth() * penalty);
    }

    private void ApplyHealthLoss(float damage)
    {
        currentHp -= damage;

        if (currentHp <= 0)
            Die();

        UpdateHealthBar();
    }

    public bool IsDead => isDead;
    public float CurrentHealth => Mathf.Max(0, currentHp);

    internal void SetEmpowered(bool active)
    {
        if (stats.Empowered == active) return;
        float fraction = HealthFraction;
        stats.SetPhoenixStats(active);
        currentHp = fraction * stats.GetMaxHealth();
        UpdateHealthBar();
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0)
            return;
        currentHp = Mathf.Min(currentHp + amount, stats.GetMaxHealth());
        UpdateHealthBar();
    }
    public float HealthFraction => Mathf.Clamp01(currentHp / stats.GetMaxHealth());

    public void RestoreFullHealth()
    {
        isDead = false;
        currentHp = stats.GetMaxHealth();
        UpdateHealthBar();
    }

    public event System.Action Died;

    private void Die() {
        isDead = true;
        if (entity is Enemy { IsBoss: false }) GameAudio.Near("Break",transform.position);
        Died?.Invoke();
        MobCombatFx.Defeat(entity);
        entity.EntityDeath();
    }

    protected virtual void UpdateHealthBar()
    {
        if (healthBar == null)
            return;
        healthBar.value = currentHp / stats.GetMaxHealth();
    }

    public Vector2 CalculateKnockback(float damage, Transform damageDealer) {
        int diretion = transform.position.x > damageDealer.position.x ? 1 : -1;

        Vector2 knockback = IsHeavyDamage(damage) ? heavyKnockbackPower : knockbackPower;
        knockback.x = knockback.x * diretion;

        return knockback;
    }
    private float CalculateDuration(float damage) => IsHeavyDamage(damage) ? heavyKnockbackDuration : knockbackDuration;
    private bool IsHeavyDamage(float damage) => damage / stats.GetMaxHealth() > heavyDamageThreshold;
}
