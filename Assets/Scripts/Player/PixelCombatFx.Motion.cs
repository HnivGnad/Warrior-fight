using UnityEngine;
using static UnityEngine.Mathf;

// Motion uses the same point-filtered canvas and clock as the weapon effects.
public sealed partial class PixelCombatFx
{
    private Collider2D body;
    private int lastFoot = -1;
    private int runDirection;
    private static readonly int RunState = Animator.StringToHash("PlayerMove");
    private static readonly Color32 Dust = new(158,128,112,225), Sand = new(255,222,161,245),
        Ice = new(174,231,255,245), Indigo = new(69,95,181,220);

    private Vector2 Feet => new(body.bounds.center.x, body.bounds.min.y);

    private void Footfalls()
    {
        var state = hero.anim.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash != RunState || !hero.CanCast || Abs(hero.rb.linearVelocityX)<.5f)
        {
            lastFoot = -1;
            return;
        }
        // Two contacts per run loop. A paused animator must not keep spawning dust.
        int foot = FloorToInt(state.normalizedTime * 2);
        // Wait for a foot contact after starting a run or changing direction.
        if (lastFoot < 0 || runDirection != hero.facingDir)
        {
            runDirection = hero.facingDir;
            lastFoot = foot;
            return;
        }
        if (foot == lastFoot) return;
        lastFoot = foot;
        GameAudio.Play(foot%2==0 ? "Step" : "StepAlt",.24f);
        Add(Kind.Step, Feet, .23f, -hero.facingDir);
    }

    public void TakeOff(bool airborne)
    {
        GameAudio.Play(airborne ? "Air" : "Jump",.5f);
        if (airborne) Add(Kind.AirRing, Feet, .36f, hero.facingDir);
        else Add(Kind.Kick, Feet, .32f, hero.facingDir);
    }

    public void TouchDown(float speed) =>
        Add(Kind.Landing, Feet, .34f, hero.facingDir, speed > 12 ? 1 : 0);

    public void DashStart(int direction)
    {
        Add(Kind.Wind, transform.position, hero.dashDuration, direction, follow: transform);
        GameAudio.Play("Dash",.51f);
        if (hero.groundDetect) Add(Kind.Step, Feet, .28f, -direction, 1);
    }

    public void Parry(bool success, float recovery)
    {
        GameAudio.Play(success ? "Parry" : "Ready", success ? .68f : .33f);
        Add(Kind.Parry, transform.position, success ? .5f : recovery,
            hero.facingDir, success ? 1 : 0, transform);
    }

    private void Puff(Vector2 p, int d, float t, float width, float height)
    {
        float front = 1-Pow(1-t,3);
        for (int i=0; i<10; i++)
        {
            float u = t*(1+i%4*.16f);
            if (u>=1) continue;
            float span = Repeat(i*.618034f+.09f,1);
            float x = d*(3+width*(.12f+.88f*span)*front);
            float y = height*4*u*(1-u)*(.18f+.82f*Repeat(i*.371f+.63f,1));
            Vector2 q = p + new Vector2(x,y);
            float size = (1-u)*(i%3+1);
            if (i%3==0)
            {
                Line(q-Vector2.right*size,q+Vector2.right*size,Dust);
                Line(q+Vector2.up,q+Vector2.up+Vector2.right*d*size,Sand);
            }
            else
            {
                Dot(q,Dust);
                Dot(q+Vector2.up,i%2==0 ? Sand : White);
            }
        }
        Vector2 tip = p+Vector2.right*d*(width*front+4);
        if (t<.62f) Line(tip,tip-Vector2.right*d*width*(.65f-t),Sand);
    }

    private void Lift(Vector2 p, float t, bool airborne)
    {
        float expand = 1-Pow(1-t,4);
        if (!airborne)
        {
            Puff(p,1,t,17,7);
            Puff(p,-1,t,17,7);
        }
        else
        {
            // Broken horizontal pressure rings stay at the second take-off point.
            for (int ring=0; ring<2; ring++)
            for (int i=0; i<120; i++)
            {
                float a = i*PI/60;
                if (i%30 < t*23+2) continue;
                Vector2 q = p + new Vector2((6+expand*(23-ring*8))*Cos(a),
                    (3+3*expand)*Sin(a)-ring*9*t);
                Dot(q+Vector2.down,Indigo);
                Dot(q,ring==0 ? Ice : Aqua);
                if (t<.38f && ring==0) Dot(q+Vector2.up,White);
                if (i%30==29) Star(q,2*(1-t),Ice);
            }
        }
        for (int i=-3;i<=3;i++)
        {
            if (i==0) continue;
            float h = (1-t)*(10-Abs(i)*2);
            Vector2 q = p + new Vector2(i*(3+2*t),t*(airborne ? -14 : 16));
            Line(q,q+new Vector2(i*(1-t),h),airborne ? Blue : Sand);
            Dot(q,White);
        }
    }

    private void Wind(Vector2 p, int d, float t)
    {
        if (!hero.dashTrail.Emitting) return;
        // One compact wake follows the leaning torso, even during an aerial dash.
        Vector2 back = p + (Feet - (Vector2)transform.position) * Ppu + new Vector2(-6 * d, 13);
        float stretch = Min(1, Min(t * 5, (1 - t) * 4));
        for (int i = -1; i <= 1; i++)
        {
            Vector2 head = back + new Vector2(i * d, i * 3);
            float length = (i == 0 ? 16 : 10 - i * 2) * stretch;
            if (length < 1) continue;
            Vector2 tail = head - Vector2.right * (d * length);
            Line(tail, head, Indigo);
            Line(Vector2.Lerp(tail, head, .45f), head, Ice);
            if (i == 0) Dot(head, White);
        }
    }

    private void Deflect(Vector2 p, int d, float t, bool success)
    {
        if (!hero.IsCountering) return;
        Vector2 contact = p+Vector2.right*d*15;
        float arc = success ? Min(1,t*2.5f) : t;
        for (int i=-36;i<=36;i++)
        {
            float a=i*.034f;
            Vector2 q=p+new Vector2(d*(15+arc*5)*Cos(a),17*Sin(a));
            if (Abs(i)>36*(1-arc*arc)) continue;
            Dot(q,success ? Gold : Ice);
            Dot(q-Vector2.right*d,success ? Amber : Indigo);
        }
        if (!success)
        {
            Star(contact,3*Sin(t*PI),Ice);
            return;
        }
        // The impact freezes with hit stop. The fan follows the recovery pose.
        Star(contact,10*Max(0,1-t*3),Gold);
        for (int i=0;i<18;i++)
        {
            float a=i*2.4f;
            float u=Min(1,t*(1+i%3*.28f));
            if (u>=1) continue;
            Vector2 ray=Polar(a);
            Vector2 tip=contact+ray*(1-Pow(1-u,3))*(12+i%5*4);
            Line(tip-ray*8*(1-u),tip,Amber);
            Line(tip-ray*4*(1-u),tip,Gold);
            Dot(tip,White);
        }
        if (t<.32f) return;
        float age=(t-.32f)/.68f;
        for (int i=0;i<=75;i++)
        {
            float f=i/75f;
            float u=Lerp(age*age,Min(1,age*3.5f),f);
            // Match the existing rising sword crescent, from the wrist to behind the head.
            float v=1-u;
            Vector2 q=p+new Vector2(d*(15*v*v+66*u*v-28*u*u),-11*v*v+34*u*v+21*u*u);
            Vector2 ray=(q-p).normalized;
            Line(q-ray*3*Sin(f*PI)*(1-age),q,Amber);
            Dot(q,Gold);
            if (age<.6f) Dot(q+ray,White);
        }
    }
}
