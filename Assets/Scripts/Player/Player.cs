using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : Entity
{
    [SerializeField, Min(0)] private float regenPerSecond = 1f;
    private Entity_Health vitality;
    private float regenTimer;
    internal const int FirstHealSeconds = 3;
    // The normal one-second tick supplies the final second of the delay.
    internal void DelayPassiveRegen() => regenTimer = 1f - FirstHealSeconds;
    public PhoenixMantle Phoenix { get; private set; }
    public bool Empowered => Phoenix && Phoenix.Active;
    public float RegenPerSecond => regenPerSecond + (Empowered ? Evolution.Rank(EvolutionSkill.Phoenix) > 0 ? 7 : 5 : 0);
    public int StaminaRate => Empowered ? 30 : StaminaPerSecond;
    public float Power => Empowered ? 1.4f : 1f;

    // Distance from the launch point, recalculated as the camera tracks or zooms.
    internal static float ShotLimit(Camera camera, Vector2 origin, int facing)
    {
        float depth = camera.WorldToViewportPoint(origin).z;
        float edge = camera.ViewportToWorldPoint(new Vector3(facing > 0 ? 1 : 0, .5f, depth)).x;
        return (edge - origin.x) * facing;
    }

    public const int Capacity = 100;
    public const int DashCost = 30;
    public const int ManaPerSecond = 5;
    public const int StaminaPerSecond = 20;
    public float Mana { get; private set; } = Capacity;
    public float Stamina { get; private set; } = Capacity;

    public event Action<int> InsufficientMana;
    public event Action<int> InsufficientStamina;

    public bool TrySpendStaminaForDash()
    {
        if (vitality.IsDead) return false;
        if (Stamina < DashCost)
        {
            GameAudio.Play("Deny");
            InsufficientStamina?.Invoke(DashCost);
            return false;
        }
        Stamina -= DashCost;
        return true;
    }

    public bool TrySpendMana(int cost)
    {
        if (!CanCast || vitality.IsDead || cost <= 0) return false;
        if (Mana < cost)
        {
            GameAudio.Play("Deny");
            InsufficientMana?.Invoke(cost);
            return false;
        }
        Mana -= cost;
        if (Mana <= 0 && Empowered) Phoenix.End();
        return true;
    }

    [Header("Combat feedback")]
    [SerializeField, Range(0, .1f)] private float hitStop = .048f;
    [SerializeField, Range(0, .15f)] private float cameraKick = .075f;
    [SerializeField, Range(.35f, .85f)] private float airJumpRatio = .74f;
    private bool airJumpSpent;
    private float descentSpeed;
    private PlayerFeedback feedback;
    public PixelCombatFx CombatFx { get; private set; }
    private PlayerStatusPanel guide;

    public void ConfirmHit(bool finisher = false)
    {
        if (!WorldClock.Frozen) feedback.Impact(finisher ? hitStop * 1.5f : hitStop, cameraKick);
    }

    internal void ZenithImpact(bool blast, int direction) =>
        feedback.Shake(cameraKick * (blast ? 1.1f : .55f) * direction);

    public override void ReciveKnockback(Vector2 force, float duration)
    {
        base.ReciveKnockback(force, duration);
        feedback.Hurt();
    }

    public bool InHitStun => IsKnocked && !vitality.IsDead;

    public bool CanShowReaction(bool hurt, bool airJump)
    {
        if (vitality.IsDead) return false;
        if (hurt) return true;
        return airJump ? stateMachine.currentState == jumpState : CanCast;
    }

    public bool TryAirJump()
    {
        if (groundDetect || airJumpSpent || IsKnocked) return false;
        airJumpSpent = true;
        stateMachine.ChangeState(jumpState);
        feedback.AirJump();
        Phoenix.Flare(false);
        return true;
    }

    public float JumpSpeed => jumpForce * (Empowered ? 1.1f : airJumpSpent && !groundDetect ? airJumpRatio : 1f);

    protected override void Update()
    {
        if (GameMenu.Paused || (guide && guide.IsOpen)) return;
        if (!vitality.IsDead)
        {
            if (Empowered)
            {
                Mana = Mathf.Max(0, Mana - PhoenixMantle.Drain * Time.deltaTime);
                if (Mana <= 0) Phoenix.End();
                else if (vitality.HealthFraction < 1f) vitality.Heal(RegenPerSecond * Time.deltaTime);
            }
            else if (!Solar.Holding) Mana = Mathf.Min(Capacity, Mana + ManaPerSecond * Time.deltaTime);
            Stamina = Mathf.Min(Capacity, Stamina + StaminaRate * Time.deltaTime);
        }
        bool wasGrounded = groundDetect;
        float fallSpeed = rb.linearVelocityY;
        base.Update();
        if (groundDetect)
        {
            airJumpSpent = false;
            descentSpeed = Mathf.Max(descentSpeed, -fallSpeed);
            if (!wasGrounded && CanCast && descentSpeed > 1)
            {
                feedback.Land();
                CombatFx.TouchDown(descentSpeed);
            }
            descentSpeed = 0;
        }
        else descentSpeed = Mathf.Max(0, -fallSpeed);
        if (vitality.IsDead || vitality.HealthFraction >= 1f || regenPerSecond <= 0f)
        {
            regenTimer = 0;
            return;
        }
        if (Empowered)
        {
            regenTimer = Mathf.Min(0, regenTimer + Time.deltaTime);
            return;
        }
        regenTimer += Time.deltaTime;
        if (regenTimer >= 1f)
        {
            int ticks = Mathf.FloorToInt(regenTimer);
            regenTimer -= ticks;
            vitality.Heal(ticks * regenPerSecond);
        }
    }

    public static event Action OnPlayerDeath; 
    // One-way platforms can cross the torso without supporting the feet.
    // Only count solver contacts facing up, including contacts on sleeping bodies.
    protected override bool HasGroundSupport()
    {
        var support = new ContactFilter2D();
        support.SetLayerMask(whatIsGround);
        support.SetNormalAngle(45f, 135f);
        support.useTriggers = false;
        return rb.linearVelocityY <= .05f && rb.IsTouching(support);
    }

    private readonly ContactPoint2D[] supports = new ContactPoint2D[16];
    private readonly Collider2D[] ignoredPlatforms = new Collider2D[16];
    private int ignoredCount;
    private Collider2D feet;
    private float platformTop;

    public bool TryDropThrough()
    {
        if (!input.Player.HoldDown.IsPressed() || ignoredCount != 0) return false;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(whatIsGround);
        filter.SetNormalAngle(45f, 135f);
        filter.useTriggers = false;
        int count = rb.GetContacts(filter, supports);
        if (count == 0 || count == supports.Length) return false;
        feet = supports[0].otherCollider;
        platformTop = supports[0].point.y;
        // Reject the whole drop if even one foot is supported by solid terrain.
        for (int i = 0; i < count; i++)
        {
            var c = supports[i];
            if (c.otherCollider != feet || !c.collider.usedByEffector) return false;
            platformTop = Mathf.Max(platformTop, c.point.y);
        }
        for (int i = 0; i < count; i++)
        {
            var platform = supports[i].collider;
            if (Physics2D.GetIgnoreCollision(feet, platform)) continue;
            Physics2D.IgnoreCollision(feet, platform);
            ignoredPlatforms[ignoredCount++] = platform;
        }
        if (ignoredCount == 0) return false;
        rb.linearVelocityY = -5f;
        stateMachine.ChangeState(fallState);
        return true;
    }

    private void FixedUpdate()
    {
        // The village uses one composite collider for multiple ledges.
        if (ignoredCount > 0 && (feet.bounds.max.y < platformTop - 1.02f || rb.linearVelocityY >= 0))
            RestorePlatforms();
    }

    private void RestorePlatforms()
    {
        while (ignoredCount > 0)
        {
            var platform = ignoredPlatforms[--ignoredCount];
            if (feet && platform) Physics2D.IgnoreCollision(feet, platform, false);
            ignoredPlatforms[ignoredCount] = null;
        }
    }

    // A short step can stop the capsule below the upper wall probe. Check the
    // contact normal too, but never block input pointing away from the wall.
    public bool Blocked(float axis)
    {
        if (axis == 0) return false;
        if (wallDetect && axis * facingDir > 0) return true;
        var side = new ContactFilter2D();
        side.SetLayerMask(whatIsGround);
        side.useTriggers = false;
        if (axis > 0)
        {
            side.SetNormalAngle(150, 210);
            return rb.IsTouching(side);
        }
        side.SetNormalAngle(30, 330);
        side.useOutsideNormalAngle = true;
        return rb.IsTouching(side);
    }

    public bool IsJumpAttacking => stateMachine.currentState == jumpAttackState;
    public bool IsDashing => stateMachine?.currentState is Player_DashState;
    public bool IsCountering => stateMachine.currentState == counterAttackState;
    public bool CanCast => stateMachine.currentState is Player_GroundedState && groundDetect;

    internal void BeginEclipse()
    {
        stateMachine.ChangeState(new SolarEclipse.CastState(this, stateMachine, Solar));
    }

    public void CastAnchor(UndertowAnchor skill)
    {
        stateMachine.ChangeState(new UndertowAnchor.CastState(this, stateMachine, skill));
    }

    public void CastGrasp(WardensGrasp skill)
    {
        stateMachine.ChangeState(new WardensGrasp.CastState(this, stateMachine, skill));
    }

    public void CastBloodSlash(BloodSlash skill)
    {
        stateMachine.ChangeState(new BloodSlashState(this, stateMachine, skill));
    }

    [Header("Attack detail")]
    public Vector2[] attackVelocity;
    public float attackVelocityDuration = 0.1f;
    public int comboResetTime = 1;
    public Vector2 jumpAttackVelocity;

    [Header("Movement detail")]
    public float moveSpeed;
    private float tideSlowUntil;
    public float MovementSpeed => moveSpeed * (Empowered ? 1.2f : 1f) * (Time.time < tideSlowUntil ? .7f : 1f);
    public void ApplyTideSlow() => tideSlowUntil = Time.time + 1.5f;
    
    public float jumpForce = 5f;
    public Vector2 moveInput => input.Player.Movement.ReadValue<Vector2>();


    [Range(0, 1)]
    public float wallSlideSlowMultiplier;
    public float dashDuration { get; private set; } = 0.25f;
    public float dashSpeed => Empowered ? 18f : 15f;


    public SolarEclipse Solar { get; private set; }
    public EvolutionProgress Evolution { get; private set; }
    public PlayerSkillInput Skills { get; private set; }
    public DashTrail dashTrail { get; private set; }
    public PlayerInputSet input { get; private set; }
    public Player_IdleState idleState { get; private set; }
    public Player_MoveState moveState { get; private set; }
    public Player_JumpState jumpState { get; private set; }
    public Player_FallState fallState { get; private set; }
    public Player_WallSlideState wallSlideState { get; private set; }
    public Player_WallJumpState wallJumpState { get; private set; }
    public Player_DashState dashState { get; private set; }
    public Player_BasicAttackState basicAttackState { get; private set; }
    public Player_JumpAttackState jumpAttackState { get; private set; }
    public Player_DeathState deathState { get; private set; }
    public Player_CounterAttackState counterAttackState { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        Campaign.Arrive();
        Evolution = EvolutionProgress.Load();
        if (Campaign.Map >= 0) gameObject.AddComponent<MapObjective>();
        gameObject.AddComponent<GameAudio>();
        gameObject.AddComponent<GameMenu>();
        vitality = GetComponent<Entity_Health>();
        input = new PlayerInputSet();
        Solar = gameObject.AddComponent<SolarEclipse>();
        Solar.Initialize(this);
        Phoenix = gameObject.AddComponent<PhoenixMantle>();
        Phoenix.Initialize(this, vitality);
        Skills = new PlayerSkillInput(this);
        dashTrail = gameObject.AddComponent<DashTrail>();
        feedback = gameObject.AddComponent<PlayerFeedback>();
        CombatFx = gameObject.AddComponent<PixelCombatFx>();
        idleState = new Player_IdleState(this, stateMachine, "idle");
        moveState = new Player_MoveState(this, stateMachine, "move");
        jumpState = new Player_JumpState(this, stateMachine, "jumpFall");
        fallState = new Player_FallState(this, stateMachine, "jumpFall");
        wallSlideState = new Player_WallSlideState(this, stateMachine, "wallSlide");
        wallJumpState = new Player_WallJumpState(this, stateMachine, "jumpFall");
        dashState = new Player_DashState(this, stateMachine, "dash");
        basicAttackState = new Player_BasicAttackState(this, stateMachine, "basicAttack");
        jumpAttackState = new Player_JumpAttackState(this, stateMachine, "jumpAttack");
        deathState = new Player_DeathState(this, stateMachine, "death");   
        counterAttackState = new Player_CounterAttackState(this, stateMachine, "counterAttack");
    }
    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(idleState);
        if (!TryGetComponent(out guide)) guide = gameObject.AddComponent<PlayerStatusPanel>();
    }
    internal void ReturnToShore(Vector2[] banks, float penalty)
    {
        var nearest = banks[0];
        foreach (var bank in banks)
            if (Mathf.Abs(rb.position.x - bank.x) < Mathf.Abs(rb.position.x - nearest.x))
                nearest = bank;
        ReturnToShore(nearest, penalty);
    }

    internal void ReturnToShore(Vector2 surface, float penalty = .1f)
    {
        vitality.FallPenalty(penalty);
        if (vitality.IsDead) return;
        RestorePlatforms();
        CancelKnockback();
        Skills.ResetSequence();
        stateMachine.ChangeState(idleState);
        basicAttackState.ResetCombo();
        dashTrail.Clear();
        airJumpSpent = false;
        descentSpeed = 0;
        rb.linearVelocity = Vector2.zero;
        rb.position = surface + Vector2.up * 1.35f;
    }

    public void Respawn(Vector2 position)
    {
        RestorePlatforms();
        Skills.ResetSequence();
        regenTimer = 0;
        tideSlowUntil = 0;
        Mana = Stamina = Capacity;
        Phoenix.ResetForm();
        Solar.Clear();
        dashTrail.Clear();
        CombatFx.Clear();
        airJumpSpent = false;
        descentSpeed = 0;
        feedback.ResetFeedback();
        GetComponent<Entity_Health>().RestoreFullHealth();
        transform.position = position;
        rb.simulated = true;
        rb.position = position;
        rb.linearVelocity = Vector2.zero;
        anim.Rebind();
        stateMachine.ChangeState(idleState);
        basicAttackState.ResetCombo();
        input.Enable();
    }

    public override void EntityDeath() {
        base.EntityDeath();
        feedback.ResetFeedback();
        Phoenix.ResetForm();
        Solar.Clear();
        CombatFx.Clear();

        OnPlayerDeath?.Invoke();
        GameAudio.Play("Death");
        stateMachine.ChangeState(deathState);
    }
    private void OnEnable() => input.Enable();
    private void OnDisable()
    {
        RestorePlatforms();
        input.Disable();
        Phoenix?.ResetForm();
        Solar?.Clear();
        Skills.ResetSequence();
    }
    private void OnDestroy() => input?.Dispose();
}
