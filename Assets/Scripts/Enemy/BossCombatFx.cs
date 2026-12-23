using UnityEngine;
using static UnityEngine.Mathf;

// World-space pixel accents. Damage, collision and attack timing remain owned by the boss.
public sealed partial class BossCombatFx : MonoBehaviour
{
    public enum Ink { Steel, Fire, Grove, Blight, Tide, Abyss }
    private enum Shape { Mark, Burst, Slash, Halo, Trail, Vortex, Guard, Refuge, FireWall, Kindle, Crown, Shatter, Scorch, Splinters, Briar, Spines, Target, Eyes, Snare, Leaves, Clash, Point }
    private struct Beat
    {
        public Shape shape;
        public Ink ink;
        public Vector2 point;
        public float start, duration, radius;
        public int direction, swing;
    }

    public Vector2? ArenaCenter { get; set; }
    private const int W = 640, H = 192, Ppu = 16;
    private readonly Beat[] beats = new Beat[64];
    private int cursor;
    private SpriteRenderer layer;
    private Texture2D texture;
    private Sprite sprite;
    private Color32[] buffer;
    private Color32 shade, highlightColor;
    private static readonly Color32 White = new(255,255,225,255);
    private static readonly Color32[] Shadows = {
        new(74,128,195,255),new(217,51,24,255),new(26,149,93,255),
        new(129,49,204,255),new(27,140,212,255),new(45,87,195,255)
    };
    private static readonly Color32[] Lights = {
        new(177,238,255,255),new(255,177,36,255),new(174,255,106,255),
        new(255,126,247,255),new(103,246,255,255),new(52,255,210,255)
    };

    public void Mark(Vector2 p, float radius, float seconds, Ink ink) => Emit(Shape.Mark,p,seconds,ink,radius);
    public void Burst(Vector2 p, float radius, Ink ink) => Emit(Shape.Burst,p,.52f,ink,radius);
    public void Slash(Vector2 p, int dir, Ink ink, float reach) => Emit(Shape.Slash,p,.22f,ink,reach,dir);
    public void Halo(Vector2 p, float seconds, Ink ink) => Emit(Shape.Halo,p,seconds,ink,2.35f);
    public void Guard(Vector2 p, int dir) => Emit(Shape.Guard,p,1.32f,Ink.Tide,2,dir);
    public void Vortex(Vector2 p) => Emit(Shape.Vortex,p,1.85f,Ink.Abyss,2.2f);

    public void Trail(Vector2 p, int dir, Ink ink)
    {
        // Each projectile has its own path. Sample once per half unit of travel.
        for (int i=0;i<beats.Length;i++)
        {
            ref var b = ref beats[i];
            if (b.shape == Shape.Trail && b.ink == ink && b.direction == dir &&
                WorldClock.Now - b.start < .08f && (b.point-p).sqrMagnitude < .25f) return;
        }
        Emit(Shape.Trail,p,.36f,ink,1,dir);
    }

    private void Emit(Shape shape, Vector2 p, float life, Ink ink, float radius, int dir=1, int swing=0)
    {
        if (shape != Shape.Clash && shape != Shape.Trail && shape != Shape.Refuge && shape != Shape.Scorch && shape != Shape.Briar && shape != Shape.Spines && shape != Shape.Splinters &&
            shape is not (Shape.Target or Shape.Eyes or Shape.Snare or Shape.Leaves))
            GameAudio.Near(shape switch {
                Shape.Crown => "Spirit", Shape.Kindle => "Warn", Shape.Shatter => "Boom",
                Shape.Mark => "Warn", Shape.Guard => "Guard",
                Shape.Point => "Cleave", Shape.Slash => ink == Ink.Blight ? "Claws" : "Cleave",
                Shape.Halo => "Spirit", Shape.Vortex => "Vortex",
                _ when ink is Ink.Grove or Ink.Blight => "Bark",
                _ when ink is Ink.Tide or Ink.Abyss => "Breaker",
                _ when ink == Ink.Fire => "Fire", _ => "Boom"
            },p,.7f);
        if (!layer) Build();
        beats[cursor] = new Beat { shape=shape, ink=ink, point=p, duration=life, start=WorldClock.Now,
            direction=dir, swing=swing, radius=radius*Ppu };
        cursor = (cursor+1)%beats.Length;
        layer.enabled = true;
    }

    private void Build()
    {
        buffer = new Color32[W*H];
        texture = new Texture2D(W,H,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
        layer = new GameObject("Boss accents").AddComponent<SpriteRenderer>();
        // Keep the same pixel density even on scaled bosses such as the Captain.
        layer.transform.SetParent(transform, true);
        layer.sortingLayerName = "Enemy";
        layer.sortingOrder = 9;
        layer.sprite = sprite = Sprite.Create(texture,new Rect(0,0,W,H),new Vector2(.5f,.5f),Ppu,0,SpriteMeshType.FullRect);
    }

    public void Clear()
    {
        StopFlame();
        System.Array.Clear(beats,0,beats.Length);
        if (layer) layer.enabled=false;
    }

    private void OnDisable() => Clear();
    private void OnDestroy()
    {
        if (contactShadow)
        {
            Destroy(contactShadow.texture);
            Destroy(contactShadow);
        }
        if (sprite) Destroy(sprite);
        if (texture) Destroy(texture);
    }

    private void LateUpdate()
    {
        if (!layer || Time.timeScale==0) return;
        bool blade = HasSwordFlame();
        if (!layer.enabled && !blade) return;
        Vector2 center = (ArenaCenter ?? (Vector2)transform.position) * Ppu;
        center = new Vector2(Round(center.x), Round(center.y)+28);
        layer.transform.SetPositionAndRotation(center/Ppu,Quaternion.identity);
        System.Array.Clear(buffer,0,buffer.Length);
        bool active=false;
        foreach (var b in beats)
        {
            float age=WorldClock.Now-b.start;
            if (age>=b.duration) continue;
            active=true;
            shade=Shadows[(int)b.ink];
            highlightColor=Lights[(int)b.ink];
            Vector2 p=b.point*Ppu-center+new Vector2(W/2,H/2);
            float t=age/b.duration;
            if (b.ink == Ink.Blight)
            {
                WardenBeat(b,p,t);
                continue;
            }
            switch (b.shape)
            {
                case Shape.Point: PointFlash(p,b.direction,b.radius,t); break;
                case Shape.Clash: DuelSparks(p,t,b.radius,b.direction==1); break;
                case Shape.Kindle: ChargeFire(p,b.direction,t,b.radius); break;
                case Shape.Crown: Ascend(p,t); break;
                case Shape.Shatter: Fissure(p,t,b.radius); break;
                case Shape.Scorch: DashFire(p,b.direction,t,b.radius); break;
                case Shape.Refuge: Shelter(p,t,b.radius); break;
                case Shape.FireWall: Wall(p,t,b.radius); break;
                case Shape.Mark: MarkFloor(p,t,b.radius); break;
                case Shape.Burst: Erupt(p,t,b.radius,b.ink); break;
                case Shape.Halo: TransformRing(p,t); break;
                case Shape.Slash: Arc(p,t,b.radius,b.direction,b.ink==Ink.Blight); break;
                case Shape.Guard: Shield(p,t,b.direction); break;
                case Shape.Trail: Wake(p,t,b.direction,b.ink); break;
                case Shape.Vortex: Spiral(p,t,b.radius); break;
            }
        }
        if (travelling)
        {
            Breaker(crest*Ppu-center+new Vector2(W/2,H/2),heading,waveAge);
            active=true;
        }
        if (blade) DrawSword(center);
        active |= blade;
        layer.enabled=active;
        if (!active) return;
        texture.SetPixels32(buffer);
        texture.Apply(false,false);
    }

    private void Dot(Vector2 p, Color32 color)
    {
        int x=RoundToInt(p.x), y=RoundToInt(p.y);
        if ((uint)x<W && (uint)y<H) buffer[y*W+x]=color;
    }

    private void Line(Vector2 a, Vector2 b, Color32 color)
    {
        Vector2 delta=b-a;
        int count=Max(1,CeilToInt(Max(Abs(delta.x),Abs(delta.y))));
        for (int i=0;i<=count;i++) Dot(a+delta*(i/(float)count),color);
    }

    private static Vector2 Ray(float a) => new(Cos(a),Sin(a));

    private void Spark(Vector2 p,float r)
    {
        Vector2 u=Vector2.up*r, v=Vector2.right*r*.7f;
        Line(p-u,p+u,highlightColor);
        Line(p-v,p+v,highlightColor);
        Dot(p,White);
    }

    public void Refuge(Vector2 center, float radius, float duration) =>
        Emit(Shape.Refuge,center,duration,Ink.Grove,radius);

    public void FireWall(float left,float right,float floor) =>
        Emit(Shape.FireWall,new Vector2((left+right)*.5f,floor),.72f,Ink.Fire,(right-left)*.5f);

    private void Shelter(Vector2 p,float t,float radius)
    {
        MarkFloor(p,t,radius);
        for (int d=-1;d<=1;d+=2)
        {
            var edge=p+Vector2.right*d*radius;
            for(int y=0;y<66;y+=7)
                Line(edge+Vector2.up*y,edge+Vector2.up*(y+3),highlightColor);
            for(int j=0;j<2;j++)
            {
                Vector2 v=p+Vector2.up*(48+Sin(t*16)*2+j*5);
                Line(v,v+new Vector2(d*6,5),highlightColor);
                Line(v+Vector2.up,v+new Vector2(d*6,6),White);
            }
        }
    }

    private void Wall(Vector2 p,float t,float radius)
    {
        float power=Min(1,t*7)*Min(1,(1-t)*1.7f);
        for(int x=-(int)radius;x<radius;x++)
        {
            float w=x+p.x;
            float h=power*(49+16*Sin(w*.31f+t*12)+8*Sin(w*.81f-t*18)+9*Cos(w*.16f+t*10));
            var a=p+Vector2.right*x;
            Line(a,a+Vector2.up*h,shade);
            Line(a,a+Vector2.up*(h*.63f),highlightColor);
            Line(a,a+Vector2.up*(h*.22f),White);
            if(x%5==0) Dot(a+Vector2.up*(h+Repeat(w*33+t*60,23)),highlightColor);
        }
    }

    private void MarkFloor(Vector2 p,float t,float radius)
    {
        Line(p-Vector2.right*radius,p+Vector2.right*radius,shade);
        for(int d=-1;d<=1;d+=2)
        {
            Vector2 edge=p+Vector2.right*d*radius;
            Vector2 tip=p+Vector2.right*d*radius*t;
            Line(p+Vector2.up,tip+Vector2.up,highlightColor);
            Line(edge,edge+new Vector2(-d*4,5),highlightColor);
            Spark(tip+Vector2.up,2+2*t);
            for(int j=0;j<7;j++)
            {
                float f=Repeat(t*1.6f+j*.41f,1);
                Dot(p+new Vector2(d*radius*(j+1)/8,2+f*f*14),f<.6f?highlightColor:shade);
            }
        }
    }

    private void Erupt(Vector2 p,float t,float radius,Ink ink)
    {
        float front=1-Pow(1-t,4);
        for(int i=0;i<29;i++)
        {
            float x=Sin(i*7.43f), height=(.3f+.7f*Abs(Sin(i*1.43f)))*Min(radius+17,45);
            float a=Clamp01(t*(1+(i%4)*.16f));
            if(a>=1) continue;
            Vector2 q=p+new Vector2(x*radius*front,4*a*(1-a)*height);
            Vector2 tail=q-new Vector2(x*5,(1-2*a)*11)*(1-a);
            tail.y=Max(p.y,tail.y);
            Line(tail,q,shade);
            Line((tail+q)*.5f,q,highlightColor);
            if(i%6==0) Spark(q,2*(1-a));
            else Dot(q,White);
            if(ink==Ink.Grove && i%3==0) Line(q,q+new Vector2(4,3),highlightColor);
        }
        for(int d=-1;d<=1;d+=2)
        {
            var tip=p+Vector2.right*d*front*radius;
            Line(tip,tip-Vector2.right*d*(1-t)*radius,highlightColor);
            Spark(tip,4*(1-t));
        }
    }

    private void Arc(Vector2 p, float t, float reach, int dir, bool claws)
    {
        // Strike fires on contact. Start at the blade and follow through toward the floor.
        float head = Lerp(.66f, 1f, 1 - Pow(1 - Clamp01(t * 2.7f), 2));
        float tail = SmoothStep(0, .98f, t);
        float fade = 1 - SmoothStep(0, 1, (t - .28f) / .72f);
        float height = Min(31, reach * .66f);
        Vector2 pivot = p + new Vector2(dir * reach * .19f, -2);
        int count = claws ? 3 : 1;
        for (int i = 0; i < count; i++)
        {
            float rx = reach * .81f - i * 6;
            float ry = height - i * 2;
            float start = 1.46f - i * .13f;
            float sweep = 2.38f - i * .08f;
            float thickness = (claws ? 2.6f : 4.6f) * (.4f + .6f * fade);

            // Sample each pixel once so curves stay continuous and both tips taper.
            for (int y = -CeilToInt(ry); y <= ry; y++)
            for (int x = 0; x <= rx; x++)
            {
                float u = x / rx, v = y / ry;
                float d = u * u + v * v;
                if (d > 1 || d < .24f) continue;
                float progress = (start - Atan2(v, u)) / sweep;
                float f = (progress - tail) / (head - tail);
                if (f <= 0 || f >= 1) continue;

                float depth = (1 - Sqrt(d)) * ry;
                float width = thickness * Sin(PI * f) * (.65f + .7f * f);

                Vector2 point = pivot + new Vector2(dir * x, y);
                if (depth < width)
                {
                    float edge = depth / width;
                    Color32 color = edge < .27f && f > .22f ? White :
                        edge < .62f ? highlightColor : shade;
                    color.a = (byte)(255 * fade * (1 - edge * edge * .78f));
                    Dot(point, color);
                }
                else if (!claws && f > .24f && f < .84f &&
                    Abs(depth - width - 2.2f) < .62f * Sin((f - .24f) * PI / .6f))
                {
                    Color32 glint = highlightColor;
                    glint.a = (byte)(160 * fade);
                    Dot(point, glint);
                }
            }
        }
    }

    private void TransformRing(Vector2 p,float t)
    {
        float r=15+25*Sin(t*PI);
        for(int i=0;i<42;i++)
        {
            float f=Repeat(i*.381f+t,1);
            Vector2 q=p+new Vector2(Cos(f*8+i*2.4f)*r, f*78);
            Line(q-Vector2.up*Min(5,f*78),q,shade);
            Dot(q,highlightColor);
            if (i%6==0) Spark(q,3);
        }
        for(int i=0;i<160;i++)
        {
            float a=i*PI/80+t*5;
            Vector2 q=p+new Vector2(r*Cos(a),r*.22f*Sin(a)+5+45*t*t);
            if(i%10<7) Dot(q,highlightColor);
            if(i%40==0) Spark(q,4);
        }
    }

    private void Shield(Vector2 p,float t,int d)
    {
        for(int i=0;i<=76;i++)
        {
            float a=i/76f*2.4f-1.2f;
            Vector2 q=p+new Vector2(d*31*Cos(a),32*Sin(a));
            Dot(q,highlightColor);
            if (i%8<5) Dot(q+Vector2.right*d*3,shade);
            if(i==(int)(t*76)) Spark(q,5);
        }
    }

    private void Wake(Vector2 p,float t,int d,Ink ink)
    {
        for(int j=0;j<6;j++)
        {
            float v=Sin(j*2.4f+Floor(p.x/8)*.7f);
            float height=ink==Ink.Fire ? (11+j*5)*t : ink==Ink.Tide ? 4*t*(1-t)*(6+j*3)*(1+v*.45f) : v*(4+14*t);
            Vector2 tip=p+new Vector2(-d*(5+j*3)*t,height);
            Line(tip,tip+new Vector2(d*7,-height*.32f)*(1-t),shade);
            Dot(tip,highlightColor);
            if(j==1) Spark(tip,2*(1-t));
            if(ink==Ink.Tide && j==0)
            {
                for(int i=0;i<14;i++)
                {
                    float f=i/14f;
                    float a=f*PI*1.42f;
                    Vector2 curl=tip+new Vector2(d*Cos(a),Sin(a)+1)*8*(1-t);
                    Dot(curl,f<.5f ? highlightColor : White);
                }
            }
        }
    }

    private void Spiral(Vector2 p,float t,float radius)
    {
        for(int i=0;i<150;i++)
        {
            float f=i/150f, r=radius*f*SmoothStep(.22f,1,t*2);
            for(int side=-1;side<=1;side+=2)
            {
                float a=f*8+t*14;
                Vector2 q=p+new Vector2(side*r*Cos(a),10+side*r*.26f*Sin(a));
                Dot(q,shade);
                if(i%11<8) Dot(q+Vector2.up,highlightColor);
                if(i%42==0) Spark(q,2);
            }
        }
    }
}
