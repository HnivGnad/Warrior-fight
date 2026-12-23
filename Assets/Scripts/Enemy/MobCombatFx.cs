using UnityEngine;
using static UnityEngine.Mathf;

// One scene-local pixel layer for attacks, projectiles and damage reactions.
public sealed partial class MobCombatFx : MonoBehaviour
{
    public enum Tone { Bone, Ember, Gold, Frost, Venom, Leaf, Coral, Foam, Deep, Crimson, Thorn }
    public enum Move { Focus, Cut, Bash, Bite, Splash, Pinch, Thrust, Sweep, Guard, Impact, Trail,
        Hit, Recoil, Fragments, Spirit, Cinders, Leaves, Surge, Daze }
    private struct Stroke
    {
        public Move move;
        public Tone tone;
        public Vector2 point, direction;
        public float start, duration, size;
        public Collider2D owner;
        public Enemy stunned;
        public RectTransform overhead;
        public SpriteRenderer bossBody;
        public Entity_Health life;
        public Transform shot, followRoot;
        public Vector2 offset;
    }

    private static MobCombatFx active;
    private const int W = 480, H = 224, Ppu = 16;
    private readonly Stroke[] strokes = new Stroke[64];
    private readonly Color32[] pixels = new Color32[W * H];
    private int cursor;
    private SpriteRenderer layer;
    private Texture2D canvas;
    private Sprite sprite;
    private Transform hero;
    private Color32 dark, bright;
    private static readonly Color32 White = new(255,255,231,255);
    private static readonly Color32[] Edge = {
        new(111,123,172,255), new(207,66,30,255), new(179,92,38,255),
        new(52,130,182,255), new(83,156,28,255), new(24,141,99,255),
        new(205,57,57,255), new(36,137,201,255), new(34,98,187,255),
        new(164,25,61,255), new(106,45,179,255)
    };
    private static readonly Color32[] Core = {
        new(238,229,198,255), new(255,152,55,255), new(255,213,88,255),
        new(155,230,255,255), new(203,255,56,255), new(102,255,165,255),
        new(255,164,94,255), new(137,251,255,255), new(63,232,210,255),
        new(255,122,83,255), new(248,138,255,255)
    };

    public static void Play(Move move, Tone tone, Vector2 at, int side = 1,
        float size = 1, float seconds = .29f, Collider2D owner = null)
    {
        string sound = move switch {
            // Impact is also used for muzzle flashes and cosmetic particles.
            Move.Focus when tone != Tone.Frost && tone != Tone.Venom => "Warn",
            Move.Cut => "Slash", Move.Sweep => "Cleave",
            Move.Bash => "Block", Move.Pinch => "Pinch", Move.Bite => "Bite",
            Move.Splash when tone == Tone.Venom => "Slime",
            Move.Thrust when tone != Tone.Frost => "Thrust",
            Move.Guard => "Guard",
            _ => null
        };
        if (sound != null) GameAudio.Near(sound,at,move==Move.Focus ? .35f : .53f);
        Add(new Stroke { move = move, tone = tone, point = at, direction = Vector2.right * side,
            size = size * Ppu, duration = seconds, owner = owner });
    }

    public static void Dazed(Enemy enemy, float duration)
    {
        var life = enemy.GetComponent<Entity_Health>();
        var bar = life.healthBar;
        var canvas = bar ? bar.GetComponentInParent<Canvas>() : null;
        Add(new Stroke { move = Move.Daze, tone = Tone.Gold, duration = duration,
            stunned = enemy, life = life,
            overhead = canvas && canvas.rootCanvas.renderMode == RenderMode.WorldSpace
                ? (RectTransform)bar.transform : null,
            // Last Toll's sprite includes empty space above its head for the hammer.
            // Its collider follows the helmet during recovery.
            bossBody = enemy is HollowWarden warden ? warden.body :
                enemy is NautilusRegent regent ? regent.body : null,
            owner = enemy.GetComponent<Collider2D>() });
    }

    private void Stars(Vector2 p, float age, float remaining)
    {
        // Stagger the three stars in depth. Dim them together just before recovery.
        byte alpha = (byte)(255 * Clamp01(remaining * 5));
        for (int i = 0; i < 3; i++)
        {
            float a = age * 6 + i * 2 * PI / 3;
            Vector2 q = p + new Vector2(10 * Cos(a), 2.5f * Sin(a));
            int r = Sin(a) > 0 ? 2 : 1;
            Color32 gold = new(255,204,55,alpha);
            Color32 rim = new(90,45,18,alpha);
            for (int d = -r; d <= r; d++)
            {
                Dot(q + new Vector2(d,-1), rim);
                Dot(q + new Vector2(d,0), gold);
            }
            Line(q - Vector2.up * r,q + Vector2.up * r,gold);
            Dot(q, new Color32(255,255,218,alpha));
        }
    }

    public static void Track(Transform shot, Vector2 direction, Tone tone, bool feather = false)
    {
        GameAudio.Near(tone == Tone.Foam ? "Bubble" : "Arrow",shot.position);
        Add(new Stroke { move = Move.Trail, tone = tone, direction = direction,
            shot = shot, size = feather ? 1 : 0, duration = 2.3f });
        Play(Move.Impact, tone, shot.position, size: .52f, seconds: .2f);
    }

    public static void Interrupt(Collider2D body)
    {
        if (!active || !body) return;
        for (int i = 0; i < active.strokes.Length; i++)
            if (active.strokes[i].move != Move.Daze && active.strokes[i].owner == body) active.strokes[i] = default;
    }

    private static void Add(Stroke s)
    {
        if (!active)
        {
            var player = FindFirstObjectByType<Player>();
            if (!player) return;
            active = new GameObject("Enemy combat pixels").AddComponent<MobCombatFx>();
            active.hero = player.transform;
        }
        s.start = WorldClock.Now;
        active.strokes[active.cursor] = s;
        active.cursor = (active.cursor + 1) % active.strokes.Length;
        active.enabled = true;
    }

    private void Awake()
    {
        canvas = new Texture2D(W,H,TextureFormat.RGBA32,false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        layer = gameObject.AddComponent<SpriteRenderer>();
        layer.sprite = sprite = Sprite.Create(canvas,new Rect(0,0,W,H),Vector2.one * .5f,Ppu,0,SpriteMeshType.FullRect);
        layer.sortingLayerName = "Player";
        layer.sortingOrder = 7;
        layer.enabled = false;
    }

    private void OnDestroy()
    {
        Destroy(sprite);
        Destroy(canvas);
    }

    private void LateUpdate()
    {
        if (!hero) { Destroy(gameObject); return; }
        if (Time.timeScale == 0) return;
        Vector2 center = (Vector2)hero.position * Ppu;
        center = new Vector2(Round(center.x),Round(center.y));
        transform.position = center / Ppu;
        System.Array.Clear(pixels,0,pixels.Length);
        bool visible = false;
        for (int i = 0; i < strokes.Length; i++)
        {
            ref Stroke s = ref strokes[i];
            if (s.duration <= 0) continue;
            float age = WorldClock.Now - s.start;
            bool attached = s.move == Move.Daze || s.move == Move.Focus || s.move == Move.Guard || s.move == Move.Recoil;
            if (s.move == Move.Daze && (!s.stunned || !s.stunned.CounterStunned || !s.life || s.life.IsDead))
            {
                s = default;
                continue;
            }
            if (age >= s.duration || (attached && (!s.owner || !s.owner.isActiveAndEnabled))
                || (s.move == Move.Trail && !s.shot))
            {
                s = default;
                continue;
            }
            visible = true;
            if (s.followRoot) s.point = (Vector2)s.followRoot.position+s.offset;
            Vector2 world = s.point;
            if (attached) world = s.owner.bounds.center;
            if (s.move == Move.Focus || s.move == Move.Guard) world += s.direction * s.size / Ppu;
            if (s.shot) world = s.shot.position;
            Vector2 p = world * Ppu - center + new Vector2(W/2,H/2);
            dark = Edge[(int)s.tone];
            bright = Core[(int)s.tone];
            float t = age / s.duration;
            float d = s.direction.x;
            switch (s.move)
            {
                case Move.Daze:
                    // Leave the space below the HP bar free for the burn marker.
                    float top = s.owner.bounds.max.y;
                    if (s.overhead && s.overhead.gameObject.activeInHierarchy)
                        top = Max(top, s.overhead.TransformPoint(s.overhead.rect.center).y);
                    if (s.bossBody) top = Max(top, s.bossBody.bounds.max.y);
                    p.y += (top - world.y) * Ppu + 8;
                    Stars(p, age, s.duration - age);
                    break;
                case Move.Hit: Contact(p,t,d,s.size); break;
                case Move.Recoil: Drift(p,(world-s.point)*Ppu,t,d); break;
                case Move.Fragments: case Move.Spirit: case Move.Cinders: case Move.Leaves: case Move.Surge:
                    Finish(p,t,s.size,s.move,d); break;
                case Move.Focus: Focus(p,t); break;
                case Move.Guard: Brace(p,t,d); break;
                case Move.Cut: Arc(p,t,d,s.size,1); break;
                case Move.Bite: Arc(p,t,d,s.size,3); break;
                case Move.Pinch:
                    Arc(p,t,d,s.size,1,true);
                    Arc(p,t,d,s.size,1,true,-1);
                    break;
                case Move.Bash: Rush(p,t,d,s.size,true); break;
                case Move.Thrust: Rush(p,t,d,s.size,false); break;
                case Move.Sweep: Sweep(p,t,s.size,d); break;
                case Move.Splash: Scatter(p,t,s.size,true); break;
                case Move.Impact: Scatter(p,t,s.size,false); break;
                case Move.Trail:
                    Trail(p,age,s.direction,s.tone == Tone.Foam);
                    if (s.size > 0) Feather(p,age);
                    break;
            }
        }
        layer.enabled = enabled = visible;
        if (!visible) return;
        canvas.SetPixels32(pixels);
        canvas.Apply(false,false);
    }

    private void Dot(Vector2 p, Color32 c)
    {
        int x = RoundToInt(p.x), y = RoundToInt(p.y);
        if ((uint)x < W && (uint)y < H) pixels[y*W+x] = c;
    }

    private void Line(Vector2 a, Vector2 b, Color32 c)
    {
        int n = Max(1,CeilToInt(Max(Abs(a.x-b.x),Abs(a.y-b.y))));
        for (int i=0; i<=n; i++) Dot(Vector2.Lerp(a,b,i/(float)n),c);
    }

    private void Star(Vector2 p, float r)
    {
        var x = Vector2.right*r;
        var y = Vector2.up*r;
        Line(p-x,p+x,dark);
        Line(p-y,p+y,bright);
        Line(p-x*.6f,p+x*.6f,bright);
        Dot(p,White);
    }

    private void Focus(Vector2 p, float t)
    {
        for (int i=0; i<6; i++)
        {
            float a = i*PI/3 + t*1.5f;
            Vector2 ray = new Vector2(Cos(a),Sin(a));
            Vector2 q = p + ray*(3+12*(1-t));
            Line(q,q+ray*3,dark);
            Dot(q,bright);
        }
        Star(p,1+5*t*t);
    }

    private void Brace(Vector2 p, float t, float d)
    {
        for (int i=-15; i<=15; i++)
        {
            Vector2 q = p + new Vector2(-d*i*i*.03f,i);
            Dot(q,dark);
            if (Abs(i)<13) Dot(q+Vector2.right*d,bright);
            if (i == RoundToInt(15-30*t)) Star(q,3);
        }
    }

    private void Arc(Vector2 p, float t, float d, float r, int count, bool pinch=false, int flip=1)
    {
        for (int j=0; j<count; j++)
        for (int i=0; i<=60; i++)
        {
            float f = i/60f;
            float u = Lerp(t*t,Min(1,.2f+4*t),f);
            float a = pinch ? 1.04f*(1-u) : 1.1f-2*u;
            Vector2 ray = new Vector2(d*Cos(a),flip*Sin(a)*.64f);
            Vector2 q = p + ray*(r-j*4);
            Line(q-ray*Sin(PI*f)*(count>1?2:4)*(1-t),q,dark);
            Dot(q,bright);
            if (t<.43f) Dot(q+ray,White);
            if (i==60 && j==0) Star(q,3*(1-t));
        }
    }

    private void Rush(Vector2 p, float t, float d, float r, bool bash)
    {
        Vector2 forward = Vector2.right*d;
        Vector2 tip = p + forward*r*Min(1,.45f+t*4);
        for (int i=-2; i<=2; i++)
        {
            Vector2 q = tip + new Vector2(-Abs(i)*d*4,i*(bash?6:3));
            Line(q-forward*r*(1-t)*.65f,q,dark);
            Line(q-forward*r*(1-t)*.34f,q,bright);
        }
        if (bash) Brace(tip,t,d);
        Star(tip,6*(1-t));
    }

    private void Sweep(Vector2 p, float t, float r, float d)
    {
        for (int i=0; i<=130; i++)
        {
            float a = i*.04f*(1-t*.7f)+t*6;
            Vector2 q = p+new Vector2(d*r*Cos(a),7*Sin(a));
            Line(q,q+Vector2.up*3*(1-t),dark);
            Dot(q,bright);
            if (i==130) Star(q,4*(1-t));
        }
    }

    private void Scatter(Vector2 p, float t, float r, bool floor)
    {
        for (int i=0; i<14; i++)
        {
            float a = i*2.4f;
            float u = Min(1,t*(1+i%3*.22f));
            if (u>=1) continue;
            Vector2 offset = floor ? new Vector2(Cos(a)*u, 3*u*(1-u)*Abs(Sin(a))) :
                new Vector2(Cos(a),Sin(a))*(1-Pow(1-u,3))*(.55f+i%4*.15f);
            Vector2 q = p+offset*r;
            Line(q-offset*8*(1-u),q,dark);
            Dot(q,bright);
            if (i%4==0) Star(q,2*(1-u));
        }
        if (!floor) Star(p,7*Max(0,1-3*t));
        else if (t < .72f) Line(p-Vector2.right*r*t,p+Vector2.right*r*t,bright);
    }

    private void Feather(Vector2 p, float age)
    {
        for (int i=0;i<17;i++)
        {
            float f=i/16f;
            var q = p + new Vector2(Round((3+Sin(age*12))*f*f),i-3);
            float span = Round(3*Sin(f*PI));
            if (i==7 || i==11) span *= .5f;
            Line(q-Vector2.right*span,q+Vector2.right*span,dark);
            Line(q,q+Vector2.right*span,bright);
            Dot(q,White);
        }
    }

    private void Trail(Vector2 p, float age, Vector2 dir, bool foam)
    {
        Vector2 normal = new Vector2(-dir.y,dir.x);
        float length = Min(34,age*(foam?88:160));
        for (int i=0; i<=length; i++)
        {
            float f = i/34f;
            Vector2 q = p-dir*i;
            if (foam)
            {
                float h = Sin(i*.23f+age*14)*(2+f*5);
                Dot(q+normal*h,bright);
                Dot(q-normal*h,dark);
                if (i%11==0) Star(q+Vector2.up*f*10,1);
            }
            else
            {
                if (i<24) Dot(q+Vector2.down,dark);
                if (i<18 || i%5<3) Dot(q,bright);
                if (i%8==0) Dot(q+normal*Sin(i+age*18)*6*f,White);
            }
        }
    }
}
