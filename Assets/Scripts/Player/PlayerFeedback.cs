using Unity.Cinemachine;
using UnityEngine;

public sealed class PlayerFeedback : MonoBehaviour
{
    private Player hero;
    private CombatShake shake;
    private SpriteRenderer view;
    private AnimationClip land, turn, hurt, airJump, active;
    private float started, nextImpact, resumeAt, previousScale;
    private bool stopped;
    private int facing;

    private void Awake()
    {
        hero = GetComponent<Player>();
        view = hero.anim.GetComponent<SpriteRenderer>();
        land = Resources.Load<AnimationClip>("WarriorMotion/Land");
        turn = Resources.Load<AnimationClip>("WarriorMotion/Turn");
        hurt = Resources.Load<AnimationClip>("WarriorMotion/Hurt");
        airJump = Resources.Load<AnimationClip>("WarriorMotion/AirJump");
        facing = hero.facingDir;
    }

    private void Start()
    {
        var cam = FindFirstObjectByType<CinemachineCamera>();
        if (cam && !cam.TryGetComponent(out shake)) shake = cam.gameObject.AddComponent<CombatShake>();
    }

    public void Impact(float stopSeconds, float strength)
    {
        // A cleave hitting several targets should produce just one pause.
        if (Time.timeScale <= 0 || stopped || Time.unscaledTime < nextImpact) return;
        nextImpact = Time.unscaledTime + .125f;
        if (shake && strength > 0) shake.Kick(hero.facingDir * strength);
        if (stopSeconds <= 0) return;
        previousScale = Time.timeScale;
        resumeAt = Time.unscaledTime + stopSeconds;
        stopped = true;
        Time.timeScale = 0;
    }

    private void Update()
    {
        if (stopped && Time.unscaledTime >= resumeAt) Resume();
    }

    internal void Resume()
    {
        if (stopped && Time.timeScale == 0) Time.timeScale = previousScale;
        stopped = false;
    }

    public void ResetFeedback()
    {
        Resume();
        active = null;
        nextImpact = 0;
        facing = hero.facingDir;
        if (shake) shake.Kick(0);
    }

    private void OnDisable() => ResetFeedback();

    public void Land() { GameAudio.Play("Land",.38f); Play(land); }
    public void AirJump() => Play(airJump);
    public void Hurt() => Play(hurt);

    private void Play(AnimationClip clip)
    {
        if (hurt && active == hurt && (hero.InHitStun || Time.time - started < hurt.length) && clip != hurt) return;
        active = clip;
        started = Time.time;
    }

    // Only sample the sprite track. Movement, hit events and collision stay with the state machine.
    private void LateUpdate()
    {
        if (facing != hero.facingDir && hero.CanCast)
        {
            Play(turn);
            hero.CombatFx.Skid();
        }
        facing = hero.facingDir;
        if (!active) return;
        float age = Time.time - started;
        if (active == hurt && hero.InHitStun) age = Mathf.Min(age, hurt.length * .65f);
        if (!view.enabled || age >= active.length || !hero.CanShowReaction(active == hurt, active == airJump))
        {
            active = null;
            return;
        }
        active.SampleAnimation(view.gameObject, age);
    }
}
