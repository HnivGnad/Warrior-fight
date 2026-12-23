using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class PixelCombatFx
{
    // Only the final forms have a radial hit. Render and query the same radius.
    internal void EvolutionBurst(EvolutionSkill skill, Vector2 center, float radius, float damage)
    {
        if (skill == EvolutionSkill.Blood) Add(Kind.Evolved, center, .52f, RoundToInt(radius * Ppu), (int)skill);
        var seen = new HashSet<Enemy_Health>();
        foreach (var col in Physics2D.OverlapCircleAll(center,radius,LayerMask.GetMask("Enemy")))
        {
            var hp = col.GetComponentInParent<Enemy_Health>();
            if (!hp || hp.IsDead || seen.Contains(hp)) continue;
            var point = col.ClosestPoint(center);
            bool blocked = false;
            foreach (var wall in Physics2D.LinecastAll(center,point,hero.whatIsGround))
                if (!wall.collider.usedByEffector && !wall.collider.isTrigger) { blocked = true; break; }
            if (blocked) continue;
            seen.Add(hp);
            hp.Ember(damage, hero);
        }
    }

    private void Evolved(Vector2 p, float t, float radius, EvolutionSkill skill)
    {
        if (skill == EvolutionSkill.Blood) { SplitMoon(p,t,radius); return; }
        bool tide = skill == EvolutionSkill.Anchor;
        var edge = tide ? new Color32(29,139,227,255) : new Color32(255,99,28,255);
        var core = tide ? Aqua : Gold;
        float reach = radius * (1 - Pow(1-t,4));
        int arms = tide ? 3 : 9;
        for (int i=0; i<arms; i++)
        {
            float a = 2*PI*i/arms + (tide ? t*6 : t);
            Vector2 prev = p;
            for(int j=0;j<=20;j++)
            {
                float f = j/20f;
                float angle = a + (tide ? 3 : .25f)*f*(1-t);
                float r = reach * (tide ? 1-f*.85f : 1-f*.65f);
                var q = p + new Vector2(Cos(angle),Sin(angle))*r;
                if(j>0)
                {
                    Line(prev,q,edge);
                    if(j<14 && t<.72f) Line(prev+Vector2.up,q+Vector2.up,core);
                }
                else Star(q,2*(1-t),core);
                prev=q;
            }
        }
        if (t<.3f) Star(p,6*(1-t*3),White);
    }
}
