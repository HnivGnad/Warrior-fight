using UnityEngine;

public class Player_BasicAttackState : PlayerState
{
    private readonly int[] clipStates;
    private float attackVelocityTimer;
    private float lastTimeAttack;
    private float originalSpeed;
    private bool queued, released;
    public bool CanContinue => comboIndex > 0 && Time.time <= lastTimeAttack + player.comboResetTime;

    // A dash during wind-up retries this swing. Once the damage event fires,
    // the next press should advance even if the recovery animation was cut short.
    public int FollowUpIndex
    {
        get
        {
            int next = comboIndex + (released || triggerCall ? 1 : 0);
            return next < clipStates.Length ? next : -1;
        }
    }

    public void MarkReleased()
    {
        released = true;
        anim.speed = originalSpeed * (player.Empowered ? 1.2f : 1f);
    }

    public void ResumeAfterDash(int index)
    {
        if (index < 0 || index >= clipStates.Length) return;
        comboIndex = index;
        lastTimeAttack = Time.time;
    }
    private int comboIndex;
    public int attackDir;

    public Player_BasicAttackState(Player player, StateMachine machine, string stateName)
        : base(player, machine, stateName)
    {
        clipStates = new int[Mathf.Min(3, player.attackVelocity.Length)];
        for (int i = 0; i < clipStates.Length; i++)
            clipStates[i] = Animator.StringToHash($"Base Layer.basicAttack.PlayerBasicAttack_{i + 1}");
    }

    public void ResetCombo()
    {
        comboIndex = 0;
        queued = false;
    }

    public override void Enter()
    {
        base.Enter();
        originalSpeed = anim.speed;
        if (Time.time > lastTimeAttack + player.comboResetTime) ResetCombo();
        BeginSwing();
    }

    private void BeginSwing()
    {
        released = queued = triggerCall = false;
        attackDir = player.Skills.FaceAttack();
        anim.SetInteger("basicAttackIndex", comboIndex + 1);
        anim.speed = originalSpeed * (player.Empowered ? 1.2f : 1f);
        if (player.Empowered)
        {
            player.Phoenix.Prepare();
            // Match the two light swings, then leave room for the finisher anticipation.
            if (comboIndex == 1) anim.speed = originalSpeed * .45f;
            if (comboIndex == 2) anim.speed = originalSpeed * .36f;
        }
        anim.Play(clipStates[comboIndex], 0, 0);
        attackVelocityTimer = player.attackVelocityDuration;
        var velocity = player.attackVelocity[comboIndex];
        player.SetVelocity(velocity.x * attackDir, velocity.y);
    }

    public override void Update()
    {
        base.Update();
        if (stateMachine.currentState != this) return;
        attackVelocityTimer -= Time.deltaTime;
        if (attackVelocityTimer <= 0) player.SetVelocity(0, rb.linearVelocityY);
        if (input.Player.Attack.WasPressedThisFrame() && comboIndex + 1 < clipStates.Length)
            queued = true;
        if (!triggerCall) return;

        // Advance directly at the clip's recovery marker, without a pending coroutine.
        if (queued)
        {
            comboIndex++;
            BeginSwing();
        }
        else stateMachine.ChangeState(player.idleState);
    }

    public override void Exit()
    {
        anim.speed = originalSpeed;
        base.Exit();
        if (!triggerCall || ++comboIndex >= clipStates.Length) ResetCombo();
        lastTimeAttack = Time.time;
    }
}
