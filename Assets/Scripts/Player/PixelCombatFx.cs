using System;
using UnityEngine;
using static UnityEngine.Mathf;

// A single point-filtered canvas for the player's short-lived combat accents.
// World coordinates stay fixed when the player turns. No gameplay RNG or hit tests.
public sealed partial class PixelCombatFx : MonoBehaviour
{
    private enum Kind { Flash, Charge, Crimson, Siphon, Thorn, Bind, Surf, Splash, Undertow,
        Step, Landing, Kick, AirRing, Wind, Parry, Evolved, Moon, JadePair, RootSeal, RootBloom, Leaves }
    private struct Stroke
    {
        public Kind kind;
        public Vector2 point;
        public Transform follow;
        public float start, life;
        public int side, variant;
    }

    private const int W = 512, H = 224, Ppu = 16;
    private readonly Stroke[] strokes = new Stroke[64];
    private readonly Color32[] pixels = new Color32[W * H];
    private int cursor;
    private bool dirty;
    private Texture2D canvas;
    private SpriteRenderer view;
    private Sprite sprite;
    private Vector2 origin;
    private Player hero;
    private static readonly Color32 White = new(255,255,236,255), Gold = new(255,207,79,255),
        Amber = new(255,116,42,255), Red = new(234,24,58,255), Wine = new(139,11,57,200),
        Pink = new(255,127,132,255), Green = new(54,195,118,255), Lime = new(196,255,130,255),
        Pine = new(19,91,85,255), Aqua = new(78,245,245,255), Blue = new(36,157,221,210);

    private void Awake()
    {
        hero = GetComponent<Player>();
        body = GetComponent<Collider2D>();
        canvas = new Texture2D(W,H,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        sprite = Sprite.Create(canvas, new Rect(0,0,W,H), new Vector2(.5f,.5f), Ppu, 0, SpriteMeshType.FullRect);
        view = new GameObject("Combat accents").AddComponent<SpriteRenderer>();
        view.transform.SetParent(transform, false);
        view.sortingLayerName = "Player";
        view.sortingOrder = 9;
        view.sprite = sprite;
        view.enabled = false;
    }

    private void OnDestroy()
    {
        Destroy(sprite);
        Destroy(canvas);
    }

    public void Clear()
    {
        lastFoot = -1;
        Array.Clear(strokes,0,strokes.Length);
        view.enabled = false;
    }

    private void Add(Kind kind, Vector2 point, float life, int side, int variant = 0, Transform follow = null)
    {
        dirty = true;
        strokes[cursor] = new Stroke { kind = kind, point = point, life = life, start = Time.time,
            side = side, variant = variant, follow = follow };
        cursor = (cursor + 1) % strokes.Length;
    }

    public void Flash(Vector2 at, int palette) => Add(Kind.Flash,at,.33f,hero.facingDir,palette);
    public void Charge(Transform at) => Add(Kind.Charge,at.position,.28f,hero.facingDir,0,at);
    public void Crimson(Transform at, int side, int rank) => Add(Kind.Crimson,at.position,float.PositiveInfinity,side,rank,at);
    public void Siphon(Vector2 at) => Add(Kind.Siphon,at,.52f,hero.facingDir);
    public void Thorn(Vector2 at, int side) => Add(Kind.Thorn,at,.52f,side);
    public void Bind(Transform at, float duration) => Add(Kind.Bind,at.position,duration,1,0,at);
    public void Undertow(Collider2D body, float duration)
    {
        // Some rigs pivot at the hips, others at the floor. Follow the interpolated
        // transform with a fixed pixel offset from the actual base of this collider.
        float bottom = body.bounds.min.y - body.attachedRigidbody.position.y;
        Add(Kind.Undertow, body.transform.position, duration, hero.facingDir,
            RoundToInt(bottom * Ppu), body.transform);
    }
    public void Surf(Vector2 at, int side) => Add(Kind.Surf,at,.31f,side);
    public void Splash(Vector2 at, int side) => Add(Kind.Splash,at,.42f,side);

    private void LateUpdate()
    {
        Footfalls();
        bool glint = SwordFrame();
        if (glint || hadGlint) dirty = true;
        hadGlint = glint;
        if (!dirty && (!view.enabled || Time.timeScale == 0)) return;
        dirty = false;
        origin = (Vector2)transform.position;
        origin = new Vector2(Round(origin.x * Ppu),Round(origin.y * Ppu));
        bool visible = glint;
        if (glint)
        {
            Array.Clear(pixels,0,pixels.Length);
            Vector2 p = bladePoint * Ppu - origin + new Vector2(W/2,H/2);
            Star(p, glintSize, Gold);
        }
        foreach (var stroke in strokes)
        {
            float age = Time.time - stroke.start;
            if (age >= stroke.life || ((stroke.kind == Kind.Crimson || stroke.kind == Kind.RootSeal) && !stroke.follow)) continue;
            if (!visible) Array.Clear(pixels,0,pixels.Length);
            visible = true;
            Vector2 pos = stroke.follow ? (Vector2)stroke.follow.position : stroke.point;
            Vector2 p = pos * Ppu - origin + new Vector2(W/2,H/2);
            float t = age / stroke.life;
            int d = stroke.side;
            switch (stroke.kind)
            {
                case Kind.Evolved: Evolved(p,t,d,(EvolutionSkill)stroke.variant); break;
                case Kind.Step: Puff(p,d,t,stroke.variant==1 ? 22 : 12,stroke.variant==1 ? 9 : 5); break;
                case Kind.Kick: Lift(p,t,false); break;
                case Kind.AirRing: Lift(p,t,true); break;
                case Kind.Landing:
                    for (int side=-1;side<=1;side+=2)
                        Puff(p,side,t,20+stroke.variant*10,7+stroke.variant*4);
                    break;
                case Kind.Wind: Wind(p,d,t); break;
                case Kind.Parry: Deflect(p,d,t,stroke.variant==1); break;
                case Kind.Flash: Burst(p,d,t,stroke.variant); break;
                case Kind.Charge: if (stroke.follow) Gather(p,t); break;
                case Kind.Crimson:
                    if (stroke.variant == 0) Blood(p,d,age);
                    else Fang(p,d,age,stroke.variant);
                    break;
                case Kind.Moon: DrawMoon(p,t); break;
                case Kind.Siphon: Drain(p,t); break;
                case Kind.JadePair: JadeThorns(p,d,stroke.variant,age); break;
                case Kind.RootSeal: DrawSeal(p,stroke.variant,d,age); break;
                case Kind.RootBloom: DrawBloom(p,age); break;
                case Kind.Leaves: Foliage(p,age,22,30); break;
                case Kind.Thorn: Vine(p,d,t); break;
                case Kind.Bind: if (stroke.follow) Coil(p,age,t); break;
                case Kind.Undertow: if (stroke.follow) Whirlpool(p + Vector2.up * stroke.variant,t); break;
                case Kind.Surf: Spray(p,d,t,false); break;
                case Kind.Splash: Spray(p,d,t,true); break;
            }
        }
        view.enabled = visible;
        if (!visible) return;
        view.transform.SetPositionAndRotation(origin / Ppu,Quaternion.identity);
        canvas.SetPixels32(pixels);
        canvas.Apply(false,false);
    }

    private void Dot(Vector2 p, Color32 color)
    {
        int x = RoundToInt(p.x), y = RoundToInt(p.y);
        if ((uint)x < W && (uint)y < H) pixels[y * W + x] = color;
    }

    private void Line(Vector2 a, Vector2 b, Color32 c)
    {
        Vector2 delta = b-a;
        int steps = Max(1,CeilToInt(Max(Abs(delta.x),Abs(delta.y))));
        for (int i=0;i<=steps;i++) Dot(a + delta * (i/(float)steps),c);
    }

    private void Star(Vector2 p, float r, Color32 c)
    {
        Vector2 x = Vector2.right * r, y = Vector2.up * r * 1.35f;
        Line(p-x,p+x,c);
        Line(p-y,p+y,c);
        Dot(p,White);
    }

    private static Vector2 Polar(float a) => new(Cos(a),Sin(a));

    // The Warrior sheet already paints a different crescent for each attack.
    // Attach one glint to that exact sprite, including hit stop, turns and interruptions.
    private SpriteRenderer warrior;
    private Sprite sampled;
    private Vector2 bladePoint, tipPixel;
    private int glintSize;
    private bool hadGlint;

    private bool SwordFrame()
    {
        if (!hero.anim.GetBool("basicAttack")) return false;
        if (!warrior) warrior = hero.anim.GetComponent<SpriteRenderer>();
        if (!warrior.enabled || !warrior.sprite) return false;
        if (sampled != warrior.sprite)
        {
            sampled = warrior.sprite;
            // Coordinates in the source frame, measured from its top-left corner.
            glintSize = 2;
            switch (sampled.name)
            {
                case "Warrior_Sheet-Effect_19": tipPixel = new(57, 18); break;
                case "Warrior_Sheet-Effect_20": tipPixel = new(61, 27); glintSize = 1; break;
                case "Warrior_Sheet-Effect_23": tipPixel = new(43, 9); break;
                case "Warrior_Sheet-Effect_24": tipPixel = new(20, 3); glintSize = 1; break;
                case "Warrior_Sheet-Effect_79": tipPixel = new(65, 21); glintSize = 3; break;
                case "Warrior_Sheet-Effect_80": tipPixel = new(64, 33); break;
                case "Warrior_Sheet-Effect_81": tipPixel = new(55, 39); glintSize = 1; break;
                default: glintSize = 0; break;
            }
        }
        if (glintSize == 0) return false;
        var local = new Vector2(tipPixel.x + .5f, sampled.rect.height - tipPixel.y - .5f) - sampled.pivot;
        if (warrior.flipX) local.x = -local.x;
        bladePoint = warrior.transform.TransformPoint(local / sampled.pixelsPerUnit);
        return true;
    }

    private void Burst(Vector2 p, int d, float t, int palette)
    {
        Color32 bright = palette == 1 ? Pink : palette == 2 ? Aqua : Gold;
        Color32 dark = palette == 1 ? Red : palette == 2 ? Blue : Amber;
        for (int i=0;i<13;i++)
        {
            Vector2 ray = Polar(i*2.4f);
            ray.x = ray.x*1.2f+.32f*d;
            Vector2 tip = p + ray*(4+(1-Pow(1-t,3))*(12+i%5*3)) - Vector2.up*(10*t*t);
            if (t < .67f + (i%4)*.11f)
                Line(tip,tip-ray*(1-t)*8,t<.42f ? bright : dark);
            if (t<.29f) Line(p,p+ray*(1-t*3)*(i%2==0 ? 14 : 6),White);
        }
        if (t<.45f) Star(p,8*(1-t*2),bright);
    }

    private void Gather(Vector2 p, float t)
    {
        for (int i=0;i<9;i++)
        {
            var ray = Polar(i*2.4f+t*1.8f);
            var tip = p+ray*(1-t)*(15+i);
            Line(tip,tip+ray*3,Red);
            Dot(tip,Pink);
        }
        Star(p,1+t*4,Pink);
    }

    private void Blood(Vector2 p, int d, float age)
    {
        float reach = Min(1,age*8);
        for (int i=0;i<42;i++)
        {
            float u=i/41f;
            var edge=p+new Vector2(d*(16-11*Pow(2*u-1,2)),u*34-17);
            float side = u*2-1;

            Dot(edge,White);
            Dot(edge-Vector2.right*d,Pink);
            if (i == 0 || i%10!=0) continue;
            for (int j=0;j<reach*(39-Abs(side)*20);j++)
            {
                var trail=edge+new Vector2(-d*j,Sin(j*.23f+age*29+i)*j*.08f);
                if (j<15 || (j+i)%5!=0) Dot(trail,j<9 ? Red : Wine);
                if (j<7) Dot(trail+Vector2.up,Red);
            }
        }
    }

    private void Drain(Vector2 p, float t)
    {
        for (int i=0;i<3;i++)
        {
            float u=Clamp01(t*1.28f-i*.13f);
            Vector2 orb=Vector2.Lerp(p,new Vector2(W/2,H/2),u)+Vector2.up*Sin(PI*u)*(i==0 ? -9 : 8+i*6);
            Line(orb+(p-orb).normalized*4, orb, Wine);
            Star(orb,2.6f,Red);
            Dot(orb+Vector2.up,Pink);
        }
    }

    private void Vine(Vector2 p,int d,float t)
    {
        float seed = Sin((p.x + origin.x) * .57f);
        float h = (15 + 5*seed)*Sin(PI*Pow(t,.68f));
        Vector2 last = p;
        for (int j=1;j<=18;j++)
        {
            float u=j/18f;
            var tip=p+new Vector2(d*(u*(6+seed*5)+Sin(u*(6+seed*2))*4)*h/17,u*h);
            Line(last,tip,Pine);
            Dot(tip+Vector2.left,Green);
            if (j==9 || j==14)
            {
                var leaf=tip+new Vector2((j==9 ? -d:d)*h*.4f,h*.21f);
                Line(tip,leaf,Green);
                Line(tip+Vector2.up,leaf,Lime);
            }
            last=tip;
        }
        Star(last,1,Lime);
        for (int i=0;i<5;i++)
            Dot(p+new Vector2(Sin(i*5+t*3)*11, (t*(21+i*3)+i*9)%27),i%2==0?Lime:Green);
    }

    private void Coil(Vector2 p,float age,float t)
    {
        float h=Min(1, Min(age*4,(1-t)*8))*22;
        for (int i=0;i<2;i++)
        for (int j=0;j<=34;j++)
        {
            float u=j/34f, a=u*5+i*PI+age*2;
            if (Sin(a)<0) continue;
            var v=p+new Vector2(Cos(a)*(14-u*5),u*h);
            Dot(v,Pine);
            Dot(v+Vector2.up,Green);
            if (j%11==0) Star(v,1.4f,Lime);
        }
    }

    private void Whirlpool(Vector2 p,float t)
    {
        // Broken arcs at the feet travel with a snagged enemy.
        for (int j=0;j<54;j++)
        {
            float u=j/54f, a=u*10+16*t;
            if (Sin(a)<-.45f) continue;
            float radius=(8+9*u)*Sin(PI*Pow(t,.68f));
            var drop=p+new Vector2(Cos(a)*radius, Sin(a)*3+2+u*10);
            Dot(drop,Blue);
            Dot(drop+Vector2.up, j%5==0 ? White : Aqua);
        }
    }

    private void Spray(Vector2 p,int d,float t,bool burst)
    {
        int count=burst ? 22:6;
        for (int i=0;i<count;i++)
        {
            float vx=burst ? Sin(i*2.4f)*34 : -d*(7+i*2);
            float peak=burst ? 10+i%7*4 : 3+i%4*2;
            var tip=p+new Vector2(vx*t,peak*4*t*(1-t));
            var v=new Vector2(vx,peak*4*(1-2*t)).normalized;
            Line(tip-v*(1-t)*4,tip,i%2==0?Blue:Aqua);
            Dot(tip,White);
        }
        float width=(burst?40:16)*t;
        for (int i=-1;i<=1;i+=2)
        {
            var rim=p+new Vector2(i*width,1);
            Line(rim,rim-Vector2.right*i*8*(1-t),Aqua);
        }
    }
}
