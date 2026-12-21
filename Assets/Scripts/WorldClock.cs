using System.Collections.Generic;
using UnityEngine;

// Scaled world time excludes Thiên Phạt. The player, camera, UI and spell
// continue on Unity time, so pause menus still suspend the entire game.
internal static class WorldClock
{
    private static float pausedAt, skipped;
    public static bool Frozen { get; private set; }
    public static float Now => (Frozen ? pausedAt : Time.time) - skipped;
    public static readonly WaitUntil NextFrame = new(() => !Frozen);

    public sealed class Delay : CustomYieldInstruction
    {
        private readonly float end;
        public Delay(float seconds) => end = Now + seconds;
        public override bool keepWaiting => Frozen || Now < end;
    }

    private static readonly List<(Enemy enemy, RigidbodyConstraints2D constraints,
        Vector2 velocity, float spin)> bodies = new();
    private static readonly List<(Animator animator, float speed)> animations = new();
    private static readonly List<ParticleSystem> particles = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Frozen = false;
        skipped = 0;
        bodies.Clear();
        animations.Clear();
        particles.Clear();
    }

    public static void Freeze(Player player)
    {
        if (Frozen) return;
        pausedAt = Time.time;
        Frozen = true;
        // Keep colliders live for melee, beams and explosions.
        foreach (var enemy in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            var body = enemy.rb;
            if (!body || !body.simulated || enemy.IsRooted) continue;
            bodies.Add((enemy, body.constraints, body.linearVelocity, body.angularVelocity));
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
            body.constraints = RigidbodyConstraints2D.FreezeAll;
        }
        foreach (var animator in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
        {
            if (animator.speed == 0 || animator.transform.IsChildOf(player.transform) || animator.GetComponentInParent<Canvas>()) continue;
            animations.Add((animator, animator.speed));
            animator.speed = 0;
        }
        foreach (var system in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
        {
            if (!system.isPlaying || system.transform.IsChildOf(player.transform)) continue;
            particles.Add(system);
            system.Pause(false);
        }
    }

    public static void Resume()
    {
        if (!Frozen) return;
        skipped += Time.time - pausedAt;
        Frozen = false;
        foreach (var (enemy, constraints, velocity, spin) in bodies)
        {
            if (!enemy || !enemy.rb) continue;
            var body = enemy.rb;
            body.constraints = constraints;
            if (!body.simulated || (enemy.TryGetComponent<Enemy_Health>(out var hp) && hp.IsDead)) continue;
            body.linearVelocity = velocity;
            body.angularVelocity = spin;
        }
        foreach (var (animator, speed) in animations)
            if (animator) animator.speed = speed;
        foreach (var system in particles)
            if (system && system.isPaused) system.Play(false);
        bodies.Clear();
        animations.Clear();
        particles.Clear();
    }
}
