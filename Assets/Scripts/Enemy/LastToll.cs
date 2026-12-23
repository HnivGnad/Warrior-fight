using UnityEngine;
using UnityEngine.UI;
using static BossCombatFx.Ink;

public sealed class LastToll : Enemy, ICounterable
{
    public SpriteRenderer body;
    public Sprite[] guardian, phoenix, flames;
    public Text title;
    public Canvas hud;
    public FoundryVent[] vents;
    public float entrance = 106.5f, left = 106, right = 140;
    public bool Awakened { get; private set; }
    public override bool InCombat => active && life && !life.IsDead;
    public bool CanBeCountered => InCombat && move == Move.Swing && stage == Stage.Warn;

    enum Stage { Wait, Approach, Warn, Dive, Recover, Molt, Dead }
    enum Move { Swing, Quake, Knell, Dive, Rain, Inferno, Final }
    static readonly Move[] First = { Move.Swing, Move.Quake, Move.Knell };
    static readonly Move[] Second = { Move.Dive, Move.Rain, Move.Inferno, Move.Final };
    private Stage stage;
    private Move move;
    private Enemy_Health life;
    private Entity_Health victim;
    private Collider2D target;
    private BossCombatFx fx;
    private Vector2 home, launch;
    private bool active;
    private int turn;
    private float start, duration, mark, safe, previous;
    private float Floor => home.y;
    private float HeroX => target.bounds.center.x;
    private float X => rb.position.x;
    private float Now => WorldClock.Now;
    private const float Refuge = 2.5f;

    protected override void Start()
    {
        fx = gameObject.AddComponent<BossCombatFx>();
        target = FindFirstObjectByType<Player>().GetComponent<Collider2D>();
        victim = target.GetComponent<Entity_Health>();
        life = GetComponent<Enemy_Health>();
        home = rb.position;
        fx.ArenaCenter = new Vector2((left+right)*.5f, Floor);
        hud.enabled = false;
        HandleFlip(-1);
        Pose(0);
    }

    private void Pose(int n) => body.sprite = (Awakened ? phoenix : guardian)[n];
    private void Set(Stage next, float seconds, int frame)
    {
        stage = next;
        start = Now;
        duration = seconds;
        Pose(frame);
    }

    protected override void OnDrawGizmos() { }
    public override void ReciveKnockback(Vector2 force, float duration) { }

    public override void TryEnterBattleState(Transform attacker)
    {
        if (active || life.IsDead || HeroX < entrance || HeroX > right || rb.position.y > Floor + .06f) return;
        active = hud.enabled = true;
        previous = Now;
        NamePhase();
        Set(Stage.Wait,.55f,0);
    }

    private void NamePhase() => title.text = Awakened ?
        "THE LAST TOLL   /   II   ASHEN PHOENIX" : "THE LAST TOLL   /   I   BELL GUARDIAN";

    private void Cancel()
    {
        fx.Clear();
        foreach (var vent in vents) vent.Silence();
        foreach (var shot in FindObjectsByType<ForgeShot>(FindObjectsSortMode.None))
            if (shot.Owner == this) Destroy(shot.gameObject);
        body.color = Color.white;
        rb.linearVelocity = Vector2.zero;
    }

    private void Disengage()
    {
        Cancel();
        active = hud.enabled = false;
        HandleFlip(-1);
        Set(Stage.Wait,0,0);
    }

    protected override void HandlePlayerDeath()
    {
        if (!life || life.IsDead) return;
        Awakened = false;
        turn = 0;
        life.RestoreFullHealth();
        Disengage();
        rb.position = home;
    }

    public override void EntityDeath()
    {
        Cancel();
        active = hud.enabled = rb.simulated = false;
        Set(Stage.Dead,1.25f,5);
        if (target) SkillBook.Drop(target.GetComponent<Player>(), transform.position, BookSkill.Phoenix);
        fx.Burst(rb.position,3,Fire);
    }

    public override bool HandleBasicSwing(int swing)
    {
        if (!CanBeCountered) return false;
        if (swing == 1) { fx.Clear(); Warn(); }
        return true;
    }

    public void HandleCounter()
    {
        if (!CanBeCountered) return;
        fx.Clear();
        // A parried swing skips Strike(), which normally advances the rotation.
        turn++;
        Set(Stage.Recover,BeginCounterStun(),4);
    }

    internal override bool InterruptZenith()
    {
        if (stage is Stage.Molt or Stage.Dive or Stage.Dead || (stage == Stage.Warn && !CanBeCountered))
            return false;
        Cancel();
        turn = 0;
        Set(Stage.Recover,.48f,0);
        return true;
    }

    protected override void Update()
    {
        if (WorldClock.Frozen || Time.timeScale == 0 || Reeling) return;
        float t = Now-start;
        float dt = Mathf.Min(.05f,Now-previous);
        previous = Now;
        if (stage == Stage.Dead)
        {
            body.color = new Color(1,.8f,.45f,Mathf.Clamp01(1-t/duration));
            if (t >= duration) gameObject.SetActive(false);
            return;
        }
        if (victim.IsDead) return;
        if (active && (HeroX < entrance-3 || HeroX > right+3)) Disengage();
        if (!active)
        {
            TryEnterBattleState(target.transform);
            if (!active) Pose(WalkHome(home, 3.2f) ? (int)(Now * 5) % 2 : 0);
            return;
        }
        if (CounterStunned) return;
        if (!Awakened && life.HealthFraction <= .5f)
        {
            Cancel();
            turn = 0;
            Set(Stage.Molt,1.45f,5);
            Awakened = true;
            NamePhase();
            fx.Halo(rb.position+Vector2.up*2,1.3f,Fire);
            GameAudio.Near("Break",rb.position);
            return;
        }
        switch (stage)
        {
            case Stage.Molt:
                if (t > .55f) Pose(t < 1.08f ? 1 : 0);
                if (t >= duration) Set(Stage.Wait,.32f,0);
                break;
            case Stage.Wait:
                if (t < duration) return;
                var sequence = Awakened ? Second : First;
                move = sequence[turn % sequence.Length];
                Set(Stage.Approach,4.5f,0);
                break;
            case Stage.Approach:
                HandleFlip(HeroX-X);
                if (move == Move.Swing && Mathf.Abs(HeroX-X) > 3 && t < duration)
                {
                    rb.position = Ground(X + facingDir*3.6f*dt*MovementScale);
                    Pose((int)(t*5)%2);
                    return;
                }
                if (move == Move.Swing && Mathf.Abs(HeroX-X)>3.6f) { move=Move.Quake; turn++; }
                Warn();
                break;
            case Stage.Warn:
                if (move == Move.Dive)
                {
                    float lift = Mathf.SmoothStep(0,4.5f,Mathf.Clamp01(t/.72f));
                    rb.position = new Vector2(X,Floor+lift);
                    Pose(t < .25f ? 1 : (int)(t*7)%2+2);
                }
                if (t >= duration) Strike();
                break;
            case Stage.Dive:
                float u = Mathf.Clamp01(t/duration);
                rb.position = Vector2.Lerp(launch,Ground(mark),u*u);
                if (u >= 1)
                {
                    fx.Burst(Ground(mark),2.4f,Fire);
                    Hit(mark,2.4f,2.5f,36);
                    Set(Stage.Recover,.85f,5);
                }
                break;
            case Stage.Recover:
                if (t >= duration) Set(Stage.Wait,.35f,0);
                else if (t > .36f) Pose(0);
                break;
        }
    }

    private Vector2 Ground(float x) => new(Mathf.Clamp(x,left+1.6f,right-1.6f),Floor);

    private void Warn()
    {
        mark = Ground(HeroX).x;
        Set(Stage.Warn,move switch {
            Move.Swing => .65f, Move.Dive => 1.18f, Move.Final => 2, _ => .95f
        }, Awakened ? 1 : move == Move.Knell ? 5 : 2);
        if (move is Move.Final or Move.Knell) GameAudio.Play("Toll",.85f,move == Move.Final ? .82f : 1);
        else GameAudio.Near("Warn",rb.position);
        switch (move)
        {
            case Move.Swing:
                fx.Mark(new Vector2(X+facingDir*1.7f,Floor),2,duration,Fire);
                break;
            case Move.Dive:
                fx.Mark(Ground(mark),2.4f,duration+.33f,Fire);
                break;
            case Move.Knell:
                foreach (var vent in vents) vent.Ring();
                break;
            case Move.Rain:
                for (int i=-2;i<=2;i++) fx.Mark(new Vector2(mark+i*2,Floor),.45f,1.7f,Fire);
                break;
            case Move.Final:
                safe = Mathf.Clamp(mark + (mark < (left+right)/2 ? 4 : -4),left+4,right-4);
                fx.Refuge(new Vector2(safe,Floor),Refuge,duration);
                MarkDanger(left,safe-Refuge);
                MarkDanger(safe+Refuge,right);
                break;
            default:
                fx.Mark(rb.position,1.7f,duration,Fire);
                break;
        }
    }

    private void MarkDanger(float a,float b)
    {
        fx.Mark(new Vector2((a+b)*.5f,Floor),(b-a)*.5f,duration,Fire);
    }

    private void Hit(float center,float radius,float height,float damage)
    {
        if (Mathf.Abs(HeroX-center) <= radius && target.bounds.min.y < Floor+height)
            victim.TakeDamage(damage,transform);
    }

    private void Strike()
    {
        turn++;
        Set(Stage.Recover,.88f,Awakened ? 5 : 4);
        switch (move)
        {
            case Move.Swing:
                Pose(3);
                fx.Slash(rb.position+Vector2.up*1.74f,facingDir,Fire,3.6f);
                Hit(X+1.7f*facingDir,2,2.9f,25);
                break;
            case Move.Quake:
            case Move.Inferno:
                fx.Burst(rb.position,1.65f,Fire);
                for(int side=-1;side<=1;side+=2)
                    ForgeShot.Fire(flames,rb.position+Vector2.up*.25f,Vector2.right*side,
                        Awakened ? 38 : 30,whatIsGround,true,this);
                break;
            case Move.Knell:
                Pose(5);
                fx.Halo(rb.position+Vector2.up*2,.65f,Fire);
                GameAudio.Near("Breaker",rb.position);
                break;
            case Move.Dive:
                launch = rb.position;
                Set(Stage.Dive,.33f,4);
                break;
            case Move.Rain:
                for(int i=-2;i<=2;i++)
                    ForgeShot.Fire(flames,new Vector2(mark+i*2,Floor+8),Vector2.down,30,whatIsGround,false,this);
                break;
            case Move.Final:
                fx.FireWall(left,safe-Refuge,Floor);
                fx.FireWall(safe+Refuge,right,Floor);
                if (Mathf.Abs(HeroX-safe)>Refuge) Hit((left+right)*.5f,(right-left)*.5f,12,45);
                break;
        }
    }
}
