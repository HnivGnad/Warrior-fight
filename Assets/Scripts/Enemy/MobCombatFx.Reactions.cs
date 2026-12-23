using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class MobCombatFx
{
    private static Tone Palette(Entity unit) => unit switch
    {
        Player => Tone.Crimson,
        Enemy_Skeleton sk => sk.Palette,
        ForestEnemy forest => forest.Palette,
        RuinsEnemy ruins => ruins.Palette,
        FoundryEnemy forge => forge.Palette,
        FallenCaptain or LastToll => Tone.Ember,
        HollowWarden => Tone.Thorn,
        NautilusRegent => Tone.Foam,
        _ => Tone.Bone
    };

    private static bool Armored(Entity unit) =>
        unit is Enemy { IsBoss: true };

    public static void React(Entity unit, Vector2 force, float duration, bool heavy)
    {
        if (!unit || !unit.TryGetComponent(out Collider2D body)) return;
        var b = body.bounds;
        int d = force.x < 0 ? -1 : 1;
        Tone tone = Palette(unit);
        Vector2 point = (Vector2)b.center - Vector2.right*d*Min(1.2f,b.extents.x*.74f);
        if (unit is Enemy)
            GameAudio.Near(unit is Enemy_Skeleton ? "Bone" : "Hit", point, .53f);
        Play(Move.Hit, tone, point, d, heavy ? 1.75f : 1.08f, heavy ? .4f : .28f);
        if (Armored(unit) || unit is FoundryEnemy { kind: FoundryEnemy.Kind.Moth } || (unit is RuinsEnemy ruins && ruins.kind == RuinsEnemy.Kind.Wisp))
        {
            SpriteRecoil.Kick(unit,d,heavy ? 5 : 3);
            return;
        }
        // Read displacement instead of predicting the destination through walls.
        Play(Move.Recoil,tone,b.center,d,heavy ? 1.4f : 1,Min(.48f,duration),body);
    }

    public static void Stagger(Entity boss)
    {
        int d = -boss.facingDir;
        SpriteRecoil.Kick(boss,d,6);
        var b = boss.GetComponent<Collider2D>().bounds;
        GameAudio.Near("Block", b.center, .55f);
        Play(Move.Hit, Tone.Gold, b.center, d, 2.2f, .48f);
        Play(Move.Splash, Palette(boss), new Vector2(b.center.x,b.min.y), d, 1.8f, .4f);
    }

    public static void Defeat(Entity unit)
    {
        if (!unit || !unit.TryGetComponent(out Collider2D body)) return;
        Interrupt(body);
        var b = body.bounds;
        bool boss = Armored(unit);
        bool hero = unit is Player;
        Tone tone = Palette(unit);
        float seconds = boss ? 1.36f : hero ? 1.18f : unit is Enemy_Skeleton ? 1.05f : .72f;
        Move kind = unit is NautilusRegent ? Move.Surge :
            unit is HollowWarden ? Move.Leaves : unit is FallenCaptain or LastToll ? Move.Cinders :
            hero ? Move.Spirit : Move.Fragments;
        Vector2 anchor = new(b.center.x,b.min.y);
        if (unit is HollowWarden or NautilusRegent or LastToll) anchor = unit.rb.position;
        if (unit is FallenCaptain) anchor = unit.rb.position + Vector2.down*1.95f;
        Add(new Stroke { move = kind, tone = tone, duration = seconds,
            point = anchor, direction = Vector2.right * -unit.facingDir,
            size = Clamp(b.size.y,1.1f,4.6f)*Ppu,
            followRoot = unit.transform, offset = anchor-(Vector2)unit.transform.position });
    }

    private static Vector2 Polar(float a) => new(Cos(a),Sin(a));

    private void Contact(Vector2 p,float t,float d,float size)
    {
        float flash=Max(0,1-t*4);
        if (flash>0)
        {
            Vector2 axis=new Vector2(d*.55f,1)*size*flash;
            Line(p-axis,p+axis,bright);
            Star(p,flash*size*.42f);
        }
        for (int i=0;i<15;i++)
        {
            float u=t*(1+i%4*.18f);
            if (u>=1) continue;
            float a=Sin(i*1.93f)*1.24f;
            Vector2 ray=new(d*Cos(a)*(i%4==0 ? -.68f : 1),Sin(a));
            Vector2 q=p+ray*(.5f+.5f*Repeat(i*.618f,1))*size*(1-Pow(1-u,3));
            q.y-=u*u*6;
            Line(q-ray*(1-u)*8,q,dark);
            Line(q-ray*(1-u)*4,q,bright);
            if (i%4==0) Star(q,(1-u)*2);
            else Dot(q,White);
        }
    }

    private void Drift(Vector2 p,Vector2 delta,float t,float d)
    {
        if (delta.x*d<1 || delta.sqrMagnitude>80*80) return;
        for (int i=-2;i<=2;i++)
        {
            Vector2 tip=p+new Vector2(-d*(4+Abs(i)*3),i*4);
            Vector2 tail=tip-Vector2.ClampMagnitude(delta,19)*(1-t)*(.8f+Abs(i)*.24f);
            Line(tail,tip,dark);
            Line(Vector2.Lerp(tail,tip,.6f),tip,bright);
        }
    }

    private void Finish(Vector2 p,float t,float h,Move kind,float d)
    {
        bool water=kind==Move.Surge, leaf=kind==Move.Leaves;
        bool large=water || leaf || kind==Move.Cinders;
        bool spirit=kind==Move.Spirit;
        float radius=large ? 43 : spirit ? 23 : 18;
        float fall=large ? .45f : .22f;
        if (t<fall) Contact(p+Vector2.up*h*.55f,t/fall,d,radius*.82f);
        if (t<.09f) return;

        int count=large ? 46 : 21;
        for (int i=0;i<count;i++)
        {
            float u=(t-.09f-Repeat(i*.137f,1)*.26f)/(.5f+Repeat(i*.57f,1)*.15f);
            if (u<=0 || u>=1) continue;
            float x=Sin(i*1.83f), seed=Repeat(i*.473f,1);
            float drift=x*radius*(.24f+.84f*u)+Sin(i*.74f)*(large?9:3);
            float lift=h*(.15f+.55f*seed)*(1-u);
            if (kind==Move.Fragments)
            {
                drift+=d*8*u;
                lift+=4*u*(1-u)*(6+seed*16);
            }
            else
            {
                lift+=u*(large ? 72 : 54)*(.48f+seed*.52f);
                drift+=Sin(i+u*8)*(leaf ? 10 : 4);
            }
            Vector2 q=p+new Vector2(drift,lift);
            float r=(1-u)*(1.4f+2*seed);
            if (water)
            {
                for (int j=0;j<12;j++) Dot(q+Polar(j*PI/6)*r,j<5 ? bright : dark);
                Dot(q+Vector2.up*r,White);
            }
            else if (leaf || kind==Move.Fragments)
            {
                Vector2 v=Polar(i+u*7)*r;
                Line(q-v,q+v,dark);
                Line(q-v+Vector2.up,q+Vector2.up,bright);
            }
            else
            {
                Line(q-Vector2.up*r*2,q,dark);
                Dot(q,bright);
            }
            if (i%7==0) Star(q,r);
        }
        if (kind==Move.Fragments) return;
        float beat=water ? .16f : leaf ? .34f : spirit ? .54f : .49f;
        float a=(t-beat)/.37f;
        if (a<=0 || a>=1) return;
        // A broken ripple at the feet when the body collapses.
        for (int i=0;i<144;i++)
        {
            if (i%18<14*a) continue;
            Vector2 v=Polar(i*PI/72);
            Vector2 q=p+new Vector2(v.x*radius*1.4f*(1-Pow(1-a,3)),(1+v.y)*4*(1-a));
            Dot(q,dark);
            Dot(q+Vector2.up,bright);
            if (i%24==0) Star(q,3*(1-a));
        }
    }
}
