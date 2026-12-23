using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class BossCombatFx
{
    private static readonly Color32[] Heat = {
        new(137,23,49,255), new(213,43,28,255), new(255,85,18,255),
        new(255,150,22,255), new(255,207,55,255), new(255,244,151,255), new(255,254,224,255)
    };

    private bool travelling;
    private Vector2 crest;
    private int heading;
    private float waveAge;
    private SpriteRenderer sword;
    private Sprite lastPose;
    private int pose;

    public void Kindle(Vector2 feet, int dir, float length) =>
        Emit(Shape.Kindle,feet,.7f,Ink.Fire,length,dir);

    public void Crown(Vector2 feet) => Emit(Shape.Crown,feet,1.4f,Ink.Fire,2.6f);
    public void Shatter(Vector2 feet,float range) => Emit(Shape.Shatter,feet,.56f,Ink.Fire,range);

    // Keep one continuous footprint, regardless of the number of frames in the dash.
    public void Scorch(Vector2 feet,int dir)
    {
        ref Beat last = ref beats[(cursor + beats.Length - 1) % beats.Length];
        if (last.shape != Shape.Scorch || WorldClock.Now - last.start >= last.duration)
        {
            Emit(Shape.Scorch,feet,.59f,Ink.Fire,0,dir);
            return;
        }
        last.radius = Abs(feet.x - last.point.x) * Ppu;
    }

    public void AdvanceFlame(Vector2 feet,int dir,float age)
    {
        if (!layer) Build();
        travelling = layer.enabled = true;
        crest = feet;
        heading = dir;
        waveAge = age;
    }

    public void StopFlame() => travelling = false;

    private static float Bell(float x) => Exp(-x*x);
    private static float Hash(int x,int y)
    {
        unchecked
        {
            uint u = (uint)(x * 374761393 + y * 668265263);
            u = (u ^ (u >> 13)) * 1274126177u;
            return ((u ^ (u >> 16)) & 65535) / 32767.5f - 1;
        }
    }

    private static float Noise(float x,float y)
    {
        int i = FloorToInt(x), j = FloorToInt(y);
        float a = SmoothStep(0,1,x-i), b = SmoothStep(0,1,y-j);
        return Lerp(Lerp(Hash(i,j),Hash(i+1,j),a), Lerp(Hash(i,j+1),Hash(i+1,j+1),a),b);
    }

    // Sample the envelope once per column. Advect the heat upward through it,
    // keeping the foot continuous while the upper edge breaks into embers.
    private float[] heights;
    private enum Flame { Wave, Slam, Charge, Ignite, Dash, Blade }
    private void Sheet(Flame kind,Vector2 p,int dir,int left,int right,float time,
        float power=1,float slope=0,float drift=0)
    {
        if (right<=left || power<=0) return;
        heights ??= new float[W];
        int span = Min(right-left,W-1);
        float peak=0;
        for (int j=0;j<=span;j++)
        {
            float i=left+j, k=Abs(i), u=k*55/right;
            float age=time-u*.16f;
            float h=kind switch
            {
                Flame.Wave => SmoothStep(0,1,InverseLerp(-10,0,i))*SmoothStep(0,1,InverseLerp(40,11,i))
                    *(8+19*Bell((i-5)/11)+5*Noise(i/7,time*.17f)),
                Flame.Slam => (11+15*Bell((u-29)/15)+4*Noise(i/11,time*.1f))
                    *InverseLerp(55,40,u)*InverseLerp(-1,2.5f,age)*InverseLerp(16,4,age),
                Flame.Dash => InverseLerp(0,10,i)*InverseLerp(right,right-10,i)
                    *InverseLerp(10,1,time-i*.07f)*(8+4*Noise(i/9,time*.14f)),
                Flame.Ignite => (12+30*Bell((k-19)/10))*InverseLerp(right,20,k),
                Flame.Charge => 21*InverseLerp(19,3,k),
                _ => 11*SmoothStep(0,1,InverseLerp(right,right*.32f,k))
            };
            heights[j]=h*power;
            peak=Max(peak,heights[j]);
        }
        if (peak<1) return;
        // A soft halo behind the sheet. Leave other attacks and warnings intact.
        float rx=span*.5f+10, ry=peak*.8f+6;
        Vector2 mid=p+new Vector2(dir*(left+right)*.5f,peak*.24f);
        for (int y=CeilToInt(-ry);y<=ry;y++)
        for (int x=CeilToInt(-rx);x<=rx;x++)
        {
            float a=1-x*x/(rx*rx)-y*y/(ry*ry);
            if (a<=0) continue;
            int px=RoundToInt(mid.x)+x, py=RoundToInt(mid.y)+y;
            if ((uint)px>=W || (uint)py>=H) continue;
            ref Color32 pixel=ref buffer[py*W+px];
            byte alpha=(byte)(a*a*75*Min(1,peak/10));
            if (pixel.a<alpha) pixel=new Color32(255,68,13,alpha);
        }
        for (int z=0;z<peak*1.55f;z++)
        {
            float b=z-1.48f*time;
            for(int j=0;j<=span;j++)
            {
                float x=left+j-drift*z;
                float a=x+2.3f*Noise(x/8,b/9)+Sin(b*.38f+x*.24f);
                float col=Lerp(x,a,z*.15f)-left;
                if(col<0 || col>=span) continue;
                int c=(int)col;
                float h=Lerp(heights[c],heights[c+1],col-c);
                if(h<.75f || z>h*1.7f) continue;
                float v=z/h;
                float q=Noise((a-time*.27f)/4.25f,b/8.5f), s=Noise((a+.32f*time)/2.85f,b/4.3f);
                float d=(1-v+(.16f+.30f*v)*q+(.1f+.16f*v)*s-.23f*Max(0,v-1))*Min(1,h/9+.1f);
                if(d>.045f) Dot(p+new Vector2(dir*(left+j),z-slope*(left+j)),Heat[Min(6,(int)(d*5.85f))]);
            }
        }
        for(int j=0;j<span*.23f;j++)
        {
            float f=Repeat(time*.049f+j*.381f,1);
            int c=RoundToInt(span*(.5f+.44f*Hash(j,7)));
            if(heights[c]<5) continue;
            float z=heights[c]*(.65f+.74f*f)+5*f;
            Dot(p+new Vector2(dir*(left+c+drift*z+2*Sin(j+time*.37f)),z-slope*(left+c)),Heat[(int)(5-4*f)]);
        }
    }

    private void Breaker(Vector2 p,int dir,float seconds) =>
        Sheet(Flame.Wave,p+Vector2.right*(dir*4),-dir,-12,44,seconds*30,1,0,.065f);

    private void ChargeFire(Vector2 p,int dir,float t,float range)
    {
        Sheet(Flame.Charge,p+Vector2.right*(dir*8),dir,-20,20,t*21,t);
        for(int x=0;x<range*SmoothStep(0,1,t);x++)
        {
            int phase=(x-FloorToInt(t*54)+54)%16;
            Vector2 q=p+new Vector2(x*dir,2);
            Dot(q+Vector2.down,Heat[1]);
            Dot(q,phase<5?Heat[5]:Heat[2]);
            if(phase<4) Dot(q+Vector2.up*(4-phase),Heat[4]);
        }
        for(int i=0;i<14;i++)
        {
            Vector2 v=Ray(i*3.3f+t*2);
            Dot(p+Vector2.up*28+v*(1-t)*(25+10*Sin(i*13)),Heat[(int)(2+3*t)]);
        }
    }

    private void Ascend(Vector2 p,float t) => Sheet(Flame.Ignite,p,1,-40,40,t*42,Sin(PI*t));

    private void Fissure(Vector2 p,float t,float radius) =>
        Sheet(Flame.Slam,p,1,-RoundToInt(radius),RoundToInt(radius),t*24);

    private void DashFire(Vector2 p,int dir,float t,float length) =>
        Sheet(Flame.Dash,p,dir,0,RoundToInt(length),t*17.7f);

    public void LightSword(SpriteRenderer renderer) => sword=renderer;

    private bool HasSwordFlame()
    {
        if (!sword || !sword.enabled || !sword.sprite) return false;
        if (sword.sprite != lastPose)
        {
            lastPose=sword.sprite;
            pose=lastPose.name switch {
                "Ash4" or "Ash4_0" => 4, "Ash5" or "Ash5_0" => 5, "Ash6" or "Ash6_0" => 6, _ => 0
            };
        }
        return pose!=0;
    }

    private void DrawSword(Vector2 center)
    {
        int dir=sword.transform.right.x<0 ? -1 : 1;
        Vector2 p=(Vector2)sword.bounds.center*Ppu-center+new Vector2(W/2,H/2);
        float scale=sword.bounds.size.x*Ppu/72;
        float t=WorldClock.Now*30;
        if (pose==4) Sheet(Flame.Blade,p+new Vector2(-dir*12,16)*scale,-dir,-8,8,t,.9f,.48f);
        if (pose==5) Sheet(Flame.Blade,p+new Vector2(dir*25,-5)*scale,-dir,-10,10,t,1,0,.12f);
        if (pose==6) Sheet(Flame.Blade,p+new Vector2(dir*17,-18)*scale,-dir,-7,7,t,.82f,-1);
    }

    public void SwordContact(Vector2 point, bool deflect) =>
        Emit(Shape.Clash, point, .34f, Ink.Steel, deflect ? 1.95f : 1.35f, deflect ? 1 : 0);

    private void DuelSparks(Vector2 p, float t, float radius, bool deflect)
    {
        float travel = 1 - (1-t)*(1-t);
        Color32 blue = new(95,195,255,255);
        if (t < .4f) Spark(p, radius * (.4f - t));
        if (deflect && t < .7f)
        {
            float r = radius * (.1f + .63f * travel);
            for (int i=0; i<120; i++)
            {
                float angle = i * PI / 60;
                if (t < .18f || Sin(angle*5+t) > .07f)
                    Dot(p + Ray(angle)*r, t<.28f ? White : blue);
            }
        }
        for(int i=0; i<(deflect ? 24 : 15); i++)
        {
            Vector2 dir = Ray(i * 2.399f);
            float speed = radius * (.45f + .55f * Pow(Sin(i*13),2));
            Vector2 q = p + dir * (speed * travel) + Vector2.down * (12*t*t);
            if(q.y < p.y-25 || t > .7f + .3f * Pow(Cos(i),2)) continue;
            Line(q,q-dir*(6*Pow(1-t,3)), t<.2f ? White : t<.56f ? highlightColor : blue);
        }
    }

    public void Thrust(Vector2 feet, int dir, Ink ink, float reach) =>
        Emit(Shape.Point, feet, .15f, ink, reach, dir);

    private void PointFlash(Vector2 feet, int dir, float radius, float t)
    {
        Vector2 tip = feet + new Vector2(dir * (radius - 3), 25);
        float length = 22 * (1 - t);
        Line(tip, tip - Vector2.right * (length * dir), White);
        Line(tip - Vector2.up, tip - Vector2.up - Vector2.right * (length * dir), highlightColor);
        if (t < .45f) Spark(tip, 4 * (1 - 2 * t));
    }
}
