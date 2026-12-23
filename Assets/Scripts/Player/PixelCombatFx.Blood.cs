using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class PixelCombatFx
{
    private static readonly Color32 Ruby = new(255,38,69,255), Claret = new(98,10,38,245);

    public void MoonSeal(Vector2 center,float seconds) => Add(Kind.Moon,center,seconds,1);

    private void Fang(Vector2 p,int side,float age,int rank)
    {
        float size = SmoothStep(.45f,1,age*12);
        if (rank == 3)
        {
            for (int sign=-1; sign<=1; sign+=2)
                for (int i=0;i<Min(35,age*240);i++)
                {
                    Vector2 q=p+new Vector2(-side*(5+i),sign*(8+5*Sin(i*.17f+age*17)));
                    Dot(q,Ruby);
                    if (i<18) Dot(q+Vector2.up,Wine);
                }
        }
        if (rank>=2 && age>=.08f)
            Crescent(p-Vector2.right*(side*19),side,age-.08f,16,-.42f,true);
        Crescent(p,side,age,RoundToInt(18*size),rank==1 ? .12f : .38f,false);
        for(int i=0;i<16;i++)
        {
            float u=Repeat(age*3.7f+i*.618f,1);
            float y=Sin(i*8.2f)*(13+4*u);
            float trail=10+u*35;
            if (trail>age*240 || u>.88f) continue;
            var q=p+new Vector2(-side*trail,y);
            Line(q,q+Vector2.right*side*3*(1-u),u<.4f ? Ruby : Wine);
        }
    }

    private void Crescent(Vector2 p,int side,float age,int height,float tilt,bool echo)
    {
        for (int y=-height;y<=height;y++)
        {
            float z=y/(float)height;
            var edge=p+new Vector2(side*RoundToInt(height*(tilt*z-.72f*z*z)),y);
            float fullness=1-z*z;
            int width=RoundToInt((echo?6:9)*fullness);
            for (int x=width;x>=0;x--)
            {
                Color32 c=x==0 ? Pink : x<=width*.26f ? White :
                    x<=width*.46f ? (echo ? Pink : Ruby) : x<=width*.75f ? Red : Claret;
                Dot(edge-Vector2.right*side*x,c);
            }
            if (y!=0 && Abs(y)!=height/2) continue;
            int length=RoundToInt((y==0?25:16)+4*Sin(y+age*41));
            for (int j=width;j<Min(length,age*240);j++)
            {
                var q=edge-new Vector2(side*j,Sin(j*.2f+y+age*19));
                Dot(q,j<length*.66f ? Ruby : Wine);
                if (j<length*.57f) Dot(q+Vector2.up,Red);
            }
        }
    }

    private void DrawMoon(Vector2 p,float t)
    {
        int r=RoundToInt(31*(1-Pow(1-t,3)));
        if (r<2) return;
        for (int y=-r;y<=r;y++)
        {
            int x=RoundToInt(Sqrt(r*r-y*y));
            var row=p+Vector2.up*y;
            Line(row-Vector2.right*x,row+Vector2.right*x,new Color32(51,8,37,137));
            int w=Min(x,RoundToInt((1-y/(float)r)*4));
            Line(row+Vector2.right*(x-w),row+Vector2.right*x,Ruby);
            Dot(row-Vector2.right*x,Red);
            Dot(row+Vector2.right*x,Pink);
        }
        for (int i=0;i<8;i++)
        {
            float a=i*PI/4+t;
            for (int j=0;j<20;j++) Dot(p+Polar(a+j*.025f)*(r+3),Red);
            if (i%2==0) Star(p+Polar(a)*(r+3),2,Pink);
        }
    }

    private void SplitMoon(Vector2 p,float t,float radius)
    {
        // Four tapered blades stop short of the centre, including their rims.
        float cut=Clamp01(t/.66f);
        for (int i=0;i<4 && cut<1;i++)
        {
            Vector2 ray=Polar(PI*.25f+i*PI*.5f);
            Vector2 normal=new(-ray.y,ray.x);
            float inner=5+15*cut*cut;
            float outer=radius*(1+.34f*Sin(cut*PI*.5f));
            for (int j=0;j<=64;j++)
            {
                float u=j/64f;
                var q=p+ray*Lerp(inner,outer,u);
                int width=RoundToInt((1-cut)*4*Pow(Max(0,Sin(PI*u)),.7f));
                for (int k=-width;k<=width;k++)
                {
                    int a=Abs(k);
                    Dot(q+normal*k,a==0 ? White : a==1 ? Pink : a==width ? Red : Ruby);
                }
            }
        }
        for(int i=0;i<24;i++)
        {
            float angle=i*PI/12+t*.5f;
            float r=radius+(1-Pow(1-t,3))*(11+7*Sin(i*19));
            if (t>.75f+.25f*Cos(i*13)) continue;
            for(int j=0;j<10*(1-t);j++)
                Dot(p+Polar(angle+.018f*j)*r,j<2 ? Pink : Red);
            var ray=Polar(angle);
            Line(p+ray*r,p+ray*(r+6*(1-t)),i%3==0 ? Pink : Ruby);
        }
    }
}
