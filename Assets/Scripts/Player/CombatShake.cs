using Unity.Cinemachine;
using UnityEngine;

// Add a decaying correction to the live camera, never to its follow target.
public sealed class CombatShake : CinemachineExtension
{
    private float until, impulse;
    private const float Duration = .115f;

    public void Kick(float strength)
    {
        until = Time.time + Duration;
        impulse = strength;
    }

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
        CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Finalize || Time.time >= until) return;
        // The camera updates on physics ticks. Preserve the kick through hit stop.
        float t = Mathf.Clamp01(1 - (until - Time.time) / Duration);
        float amplitude = impulse * (1 - t) * (1 - t);
        state.PositionCorrection += new Vector3(Mathf.Cos(12 * t), .55f * Mathf.Sin(16 * t)) * amplitude;
    }
}
