using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class PixelCombatFx
{
    private static readonly Color32 Jade = new(67,229,144,255), Mint = new(145,255,206,255),
        Bark = new(79,47,32,255), Wood = new(159,99,49,255), Shade = new(5,29,36,255);

    public void JadePair(Vector2 at, int side, int index) => Add(Kind.JadePair,at,.79f,side,index);
    public void RootSeal(Transform foot, int rank, float gap) =>
        Add(Kind.RootSeal,foot.position,float.PositiveInfinity,RoundToInt(gap*Ppu),rank,foot);
    public void RootBloom(Vector2 foot) => Add(Kind.RootBloom,foot,.85f,1);
    public void ShedLeaves(Vector2 foot) => Add(Kind.Leaves,foot,.68f,1);

    private static float Sprout(float t)
    {
        float u = 1-Clamp01(t);
        return 1-u*u*u;
    }

    private void Leaf(Vector2 p, float dx, float h, Color32 c)
    {
        var tip = p+new Vector2(dx,h);
        Line(p,tip,c);
        Line(p+Vector2.up,tip,c);
        Line(p,Vector2.Lerp(p,tip,.55f),Pine);
    }

    private void Foliage(Vector2 p,float age,int count,float size)
    {
        for(int i=0;i<count;i++)
        {
            float t=(age-.06f*(1+Sin(i*7)))/(.49f+.14f*Cos(i*5));
            if(t<=0 || t>=1) continue;
            var v=p+new Vector2(Sin(i*17)*t*size,2+size*(.7f+.3f*Cos(i*13))*t*(2.7f-2.2f*t));
            if(i%3==0) Leaf(v,Cos(t*9+i)*5*(1-t),4*(1-t),Jade);
            else if(t<.55f) Star(v,1-t,i%2==0?Lime:Mint);
            else Dot(v,Green);
        }
    }

    // A tapered stem, lit along one edge. The tip unfurls before the base sheds leaves.
    private void Briar(Vector2 p,float dx,float height,float bend,float width,float growth,bool bronze)
    {
        int rows=RoundToInt(height*growth);
        if(rows<=0 || width<=.4f) return;
        var last=p;
        for(int i=0;i<=rows;i++)
        {
            float u=i/(float)rows;
            var v=p+new Vector2(growth*(dx*u+bend*4*u*(1-u)),i);
            float w=width*(1-u*u);
            var edge=Vector2.right*w;
            Line(v-edge-Vector2.right,v+edge+Vector2.right,Shade);
            Line(v-edge,v+edge,bronze?Bark:Pine);
            Line(v-edge,v,bronze?Wood:Green);
            Line(last,v-edge,bronze?Gold:Jade);
            last=v-edge;
            if(i==rows/2 && growth>.65f) Leaf(v,-Sign(bend)*5,5,Lime);
        }
        Dot(last,White);
    }

    private void JadeThorns(Vector2 p,int side,int index,float a)
    {
        float grow=Sprout(a/.16f), fade=Clamp01((a-.24f)/.21f);
        float h=18+5*Sin(index*2);
        if(fade<1)
        {
            Line(p+Vector2.left*10,p+Vector2.right*10,Pine);
            for(int i=-9;i<=9;i++)
                Dot(p+new Vector2(i,2+Sin(i*.33f-a*14)),a<.12f?Mint:Green);
            for(int k=-1;k<=1;k+=2)
                Briar(p+Vector2.right*k*2,k*6+side*3,h+k*3,-k*5,3*(1-fade),grow,k!=side);
        }
        Foliage(p,a-.13f,5,22);
    }

    private void DrawSeal(Vector2 p,int rank,int gap,float a)
    {
        float g=Sprout(a/.22f);
        for(int k=-1;k<=1;k+=2)
        {
            for(int i=0;i<gap;i++)
            {
                var stem=p+new Vector2(k*(4+Sin(i*.33f)*3),-i);
                Line(stem-Vector2.right,stem+Vector2.right,Bark);
                Dot(stem,Jade);
            }
            Briar(p+Vector2.right*13*k,-k*4,15,k*4,3,g,true);
            Leaf(p+new Vector2(12*k,6),8*k*g,5*g,Lime);
            if(rank>=2)
            {
                for(int j=0;j<=18*g;j++)
                {
                    var tip=p+new Vector2(k*(13+7*Sin(j*.15f)),j);
                    Line(tip-Vector2.right,tip+Vector2.right,Pine);
                    Dot(tip,Jade);
                    if(j%6==5) Leaf(tip,k*5,5,Lime);
                }
            }
            for(int i=0;i<=28*g;i++)
            {
                var v=p+new Vector2(k*(i-14),1+g*(4+3*Sin(i*.19f-1)));
                Line(v-Vector2.up*2,v+Vector2.up*2,Shade);
                Line(v-Vector2.up,v+Vector2.up,Pine);
                Dot(v,k<0?Jade:Lime);
            }
            var corner=p+new Vector2(k*4,8);
            Line(p+Vector2.up*3,corner,rank==3?Gold:Jade);
            Line(corner,p+Vector2.up*14,rank==3?Gold:Jade);
        }
        Star(p+Vector2.up*8,1+.6f*Sin(7*a),White);
        for(int i=0;i<6;i++)
        {
            float t=(a*.8f+i/6f)%1;
            Dot(p+new Vector2(Sin(i*7+a*2)*19,6+t*23),Mint);
        }
        Foliage(p,a,14,31);
        if(rank!=3 || a<.29f || a>1.28f) return;
        float z=Sprout((a-.29f)/.38f)*(1-Sprout((a-.95f)/.33f));
        var seal=p+Vector2.up*(39+8*z);
        for(int k=-1;k<=1;k+=2)
        {
            for(int j=0;j<7;j++)
            {
                float angle=.3f+j*.37f;
                Dot(p+new Vector2(k*30*Sin(angle)*z,23+30*Cos(angle)*z),Gold);
            }
            var corner=seal+Vector2.right*k*5*z;
            Line(seal-Vector2.up*9*z,corner,Gold);
            Line(corner,seal+Vector2.up*9*z,Gold);
            Line(seal-Vector2.up*10*z,seal+Vector2.right*k*11*z,Mint);
        }
        Star(seal,2*z,White);
    }

    private void DrawBloom(Vector2 p,float a)
    {
        float g=Sprout(a/.2f), fade=Sprout((a-.36f)/.44f);
        for(int k=-1;k<=1;k+=2)
            for(int j=0;j<3;j++)
                Briar(p+Vector2.right*k*9,k*(16+j*11),49-j*11,k*(14-j*7),(6-j)*(1-fade),g,j==1);
        Foliage(p,a,30,56);
        if(a<.13f) Star(p+Vector2.up*12,14*(1-a/.13f),White);
    }
}
