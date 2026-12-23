public sealed class PlayerSkillInput
{
    private const double MaxGap = .35;
    private enum Direction { None, Left, Right, Down, Up }
    private enum Command { Single, Phoenix, Grasp, Eclipse, AnchorLeft, AnchorRight }

    private readonly Player hero;
    private readonly PlayerInputSet.PlayerActions actions;
    private readonly BloodSlash slash;
    private readonly WardensGrasp grasp;
    private readonly UndertowAnchor anchor;
    private Direction last;
    private double lastTime;
    private int lastHorizontal;
    private bool reversed, solarSequence;
    private Command command;
    private int castFacing;
    private int dashInput;

    public int ConsumeDashInput()
    {
        // All callbacks have run now, including a direction pressed in the same input event as I.
        int direction = dashInput;
        if (actions.HoldLeft.WasPressedThisFrame() || actions.HoldRight.WasPressedThisFrame())
        {
            direction = lastHorizontal;
            ResetSequence();
        }
        dashInput = 0;
        return direction;
    }

    public PlayerSkillInput(Player player)
    {
        hero = player;
        actions = player.input.Player;
        slash = player.GetComponent<BloodSlash>();
        grasp = player.GetComponent<WardensGrasp>();
        anchor = player.GetComponent<UndertowAnchor>();

        // Event times preserve press order even if a render frame contains several inputs.
        actions.HoldLeft.performed += ctx => Record(Direction.Left, ctx.time);
        actions.HoldRight.performed += ctx => Record(Direction.Right, ctx.time);
        actions.Movement.performed += ctx =>
        {
            if (ctx.control is UnityEngine.InputSystem.Controls.KeyControl key &&
                key.keyCode == UnityEngine.InputSystem.Key.W && key.isPressed)
                Record(Direction.Up, ctx.time);
        };
        actions.HoldDown.performed += ctx => Record(Direction.Down, ctx.time);
        actions.Shoot.performed += ctx => Finish(ctx.time);
        actions.Attack.performed += _ => ResetSequence();
        actions.CounterAttack.performed += _ => ResetSequence();
        actions.Dash.performed += ctx => RecordDash(ctx.time);
        actions.Jump.performed += _ => ResetSequence();
    }

    private void Record(Direction direction, double time)
    {
        solarSequence = direction == Direction.Down && last == Direction.Up && time - lastTime <= MaxGap;
        reversed = time - lastTime <= MaxGap &&
            ((last == Direction.Left && direction == Direction.Right) ||
             (last == Direction.Right && direction == Direction.Left));
        if (direction is Direction.Left or Direction.Right) lastHorizontal = direction == Direction.Left ? -1 : 1;
        last = direction;
        lastTime = time;
    }

    private void RecordDash(double time)
    {
        // Snapshot direction on I, before consuming the combo buffer.
        bool left = actions.HoldLeft.IsPressed();
        bool right = actions.HoldRight.IsPressed();
        bool tapped = (last == Direction.Left || last == Direction.Right) && time - lastTime <= MaxGap;
        dashInput = left != right ? (right ? 1 : -1) : (left || tapped ? lastHorizontal : 0);
        ResetSequence();
    }

    private void Finish(double time)
    {
        command = Command.Single;
        if (time - lastTime <= MaxGap)
        {
            if (last == Direction.Down) command = solarSequence ? Command.Eclipse : Command.Grasp;
            else if (last == Direction.Up && hero.Phoenix.Unlocked) command = Command.Phoenix;
            else if (reversed) command = last == Direction.Right ? Command.AnchorRight : Command.AnchorLeft;
        }
        last = Direction.None;
        reversed = false;
    }

    public void ResetSequence()
    {
        last = Direction.None;
        reversed = solarSequence = false;
        command = Command.Single;
    }

    public int FaceAttack()
    {
        bool left = actions.HoldLeft.IsPressed();
        bool right = actions.HoldRight.IsPressed();
        if (castFacing != 0) hero.HandleFlip(castFacing);
        else if (left && right) hero.HandleFlip(lastHorizontal);
        else if (left || right) hero.HandleFlip(right ? 1 : -1);
        return hero.facingDir;
    }

    public void TrySkill()
    {
        if (!actions.Shoot.WasPressedThisFrame()) return;
        var selected = command;
        command = Command.Single;
        switch (selected)
        {
            case Command.AnchorLeft:
            case Command.AnchorRight:
                // CastState.Enter resolves facing synchronously, even after the keys are released.
                castFacing = selected == Command.AnchorRight ? 1 : -1;
                if (anchor && anchor.isActiveAndEnabled) anchor.TryCast();
                castFacing = 0;
                break;
            case Command.Phoenix:
                hero.Phoenix.Toggle();
                break;
            case Command.Eclipse:
                hero.Solar.TryCast();
                break;
            case Command.Grasp:
                if (grasp && grasp.isActiveAndEnabled) grasp.TryCast();
                break;
            default:
                if (slash && slash.isActiveAndEnabled) slash.TryCast();
                break;
        }
    }
}
