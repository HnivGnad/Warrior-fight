using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class BossCombatFx
{
    private static readonly Color32[] Violet = {
        new(19,14,36,255),new(48,23,67,255),new(88,32,113,255),new(149,48,204,255),
        new(214,100,255,255),new(246,189,255,255),new(255,255,234,255)
    };

    private Sprite contactShadow;

    // A separate static sprite keeps the ground contact visible between casts
    // without uploading the whole effects texture while the Warden is idle.
    public void WardenShadow(SpriteRenderer body)
    {
        const int width=58, height=3;
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
        for(int x=0;x<width;x++)
        for(int y=0;y<height;y++)
        {
            float d=Abs((x+.5f)*2/width-1);
            tex.SetPixel(x,y,new Color32(17,11,32,(byte)(d*d+(height-1-y)*.34f<1?162:0)));
        }
        tex.Apply(false,true);
        contactShadow=Sprite.Create(tex,new Rect(0,0,width,height),new Vector2(.5f,1),Ppu,0,SpriteMeshType.FullRect);
        foot=new GameObject("Warden contact shadow").AddComponent<SpriteRenderer>();
        foot.transform.SetParent(transform,false);
        foot.sortingLayerID=body.sortingLayerID;
        foot.sortingOrder=body.sortingOrder-1;
        foot.sprite=contactShadow;
    }
    public void ThornBreak(Vector2 point) => Emit(Shape.Splinters,point,.43f,Ink.Blight,1.45f);
    public void ThornRush(Vector2 point,int dir) => Emit(Shape.Briar,point,.52f,Ink.Blight,1,dir);
    public void ThornWindup(Vector2 feet,int dir,float duration) =>
        Emit(Shape.Spines,feet,duration,Ink.Blight,1,dir);
    public void Rake(Vector2 feet,int dir,float reach,int swing=0)
    {
        Emit(Shape.Slash,feet,.32f,Ink.Blight,reach,dir,swing);
    }

    private void VioletGlow(Vector2 p,int w,int h,float strength)
    {
        int x=RoundToInt(p.x),y=RoundToInt(p.y);
        for(int j=-h;j<=h;j++)
        for(int i=-w;i<=w;i++)
        {
            if((uint)(x+i)>=W || (uint)(y+j)>=H) continue;
            float a=1-i*i/(float)(w*w)-j*j/(float)(h*h);
            if(a<=0) continue;
            ref Color32 pixel=ref buffer[(y+j)*W+x+i];
            byte alpha=(byte)(a*a*strength*135);
            if(pixel.a<alpha) pixel=new Color32(170,41,255,alpha);
        }
    }

    private void Glint(Vector2 p,int r)
    {
        for(int i=-r;i<=r;i++)
        {
            Color32 c=Violet[6-3*Abs(i)/Max(1,r)];
            Dot(p+Vector2.up*i,c);
            Dot(p+Vector2.right*(i*.65f),c);
        }
    }

    private void Splinter(Vector2 p,float t,float radius,int seed,float floor=-100)
    {
        if(t<0 || t>=1) return;
        float u=1-(1-t)*(1-t);
        for(int i=0;i<radius;i++)
        {
            if(t>.76f+.24f*Hash(seed,i)) continue;
            Vector2 ray=Ray(i*2.4f+seed);
            Vector2 q=p+ray*(u*radius*(.66f+.4f*Hash(i,seed+9)));
            q.y=Max(floor,q.y+t*t*9);
            Line(q,q+ray*((1-t)*(2+Hash(i,seed))),Violet[RoundToInt(5-3*t+Hash(i,seed+4))]);
        }
        if(t<.35f) Glint(p,RoundToInt(8-20*t));
    }

    private void Briar(Vector2 p,int dir,float height,int width)
    {
        for(int j=0;j<height;j++)
        {
            float t=j/height;
            float x=dir*(height*.32f*t*t+Sin(t*5)*width*t);
            float r=width*Pow(1-t,.84f);
            for(int i=-FloorToInt(r);i<=r;i++)
                Dot(p+new Vector2(x+i*dir,j),Violet[i<-.62f*r?0:i<0?1:i<.4f*r?2:i<r*.8f?3:5]);
        }
    }

    private SpriteRenderer foot;

    public void ShadowHeight(float height)
    {
        if (!foot) return;
        foot.transform.localPosition = Vector3.down * height;
        foot.transform.localScale = new Vector3(Lerp(1,.4f,height/4),1,1);
        foot.enabled = height < 4.6f;
    }

    public void HuntEyes(Vector2 p,float life) => Emit(Shape.Eyes,p,life,Ink.Blight,1);
    public void HuntMark(Vector2 p,float life,bool dark) => Emit(Shape.Target,p,life,Ink.Blight,1,dark?1:0);
    public void Leaves(Vector2 p,bool dark) => Emit(Shape.Leaves,p,.6f,Ink.Blight,1,dark?1:0);
    public void Snare(Vector2 p) => Emit(Shape.Snare,p,1.72f,Ink.Blight,1);

    private void Warning(Vector2 p,float t,bool dark)
    {
        Color32 c=dark?Violet[4]:new Color32(123,244,181,255);
        int size=RoundToInt(30-12*t);
        for(int d=-1;d<=1;d+=2)
        {
            for(int i=0;i<=size;i++)
            {
                if(i%4==0 || i>size-6) Dot(p+new Vector2(d*i,1),c);
                if(i>size-4) Dot(p+new Vector2(d*i,2+size-i),c);
            }
        }
        for(int j=0;j<11;j++)
        {
            float u=Repeat(t*1.36f+j*.381f,1);
            Dot(p+new Vector2(Cos(j*9)*size*(1-u*.4f),u*9),c);
        }
    }

    private void PredatorBeat(Beat b,Vector2 p,float t)
    {
        switch(b.shape)
        {
            case Shape.Target:
                Warning(p,t,b.direction==1);
                break;
            case Shape.Leaves:
                for(int j=0;j<29;j++)
                {
                    float u=t*(1.18f+.32f*Hash(j,1));
                    if(u>1) continue;
                    float x=Hash(j,2)*42*u*(2-u);
                    float y=Sin(u*PI)*(20+12*Hash(j,3));
                    Color32 c=b.direction==1?Violet[5-(int)(3*u)]:
                        j%2==0?new Color32(61,190,129,255):new Color32(175,226,125,255);
                    Vector2 q=p+new Vector2(x,y);
                    Line(q,q+new Vector2(2,Sin(j+u*10)*2),c);
                }
                break;
            case Shape.Eyes:
                VioletGlow(p,29,16,.85f);
                for(int d=-1;d<=1;d+=2)
                {
                    for(int j=0;j<7;j++)
                    {
                        Vector2 q=p+new Vector2(d*(2+j),Round(j*.48f));
                        Dot(q,j<4?Violet[6]:Violet[4]);
                        if(j<5) Dot(q+Vector2.down,Violet[5]);
                    }
                    for(int j=0;j<14;j++)
                        Dot(p+new Vector2(d*(7+j),2+j*.22f+Sin(t*9+j*.32f)),Violet[j<7?4:3]);
                }
                break;
            case Shape.Snare:
                float age=t*b.duration;
                if(age<.55f) Warning(p,age/.55f,true);
                else if(age<1.35f)
                {
                    float h=30*SmoothStep(.25f,1,(age-.55f)/.12f);
                    VioletGlow(p+Vector2.up*12,26,26,.52f);
                    Briar(p-Vector2.right*10,1,h,4);
                    Briar(p+Vector2.right*11,-1,h*.79f,5);
                    Briar(p,-1,h*.55f,4);
                }
                else Splinter(p+Vector2.up*17,(age-1.35f)/.37f,23,6,p.y);
                break;
        }
    }

    private void WardenBeat(Beat b,Vector2 p,float t)
    {
        int dir=b.direction;
        float age=t*b.duration;
        switch(b.shape)
        {
            case Shape.Target:
            case Shape.Eyes:
            case Shape.Snare:
            case Shape.Leaves:
                PredatorBeat(b,p,t);
                break;
            case Shape.Halo:
                VioletGlow(p+Vector2.up*31,65,63,.65f*Sin(PI*t));
                for(int d=-1;d<=1;d+=2)
                for(int j=0;j<3;j++)
                {
                    Vector2 root=p+Vector2.right*(d*(26+j*9));
                    float height=43-j*12;
                    float fade=(t-.53f-j*.055f-(d==1?.05f:0))/.3f;
                    if(fade<0) Briar(root,d,height*SmoothStep(0,1,t*2.3f),5);
                    else Splinter(root+Vector2.up*height*.55f,fade,18,j+d*5,p.y);
                }
                break;
            case Shape.Spines:
                Vector2 hand=p+new Vector2(dir*33,32);
                VioletGlow(hand,22,19,.7f);
                Glint(hand,3+RoundToInt(t*4));
                Glint(p+new Vector2(-dir*29,55),3+RoundToInt(2*Sin(age*26)));
                break;
            case Shape.Trail:
                // Only the latest sample has a bright core. Older samples shed motes.
                if(age<.055f)
                {
                    VioletGlow(p,24,12,.77f);
                    Line(p,p+Vector2.right*(dir*13),Violet[5]);
                }
                for(int j=0;j<4;j++)
                    Dot(p+new Vector2(-dir*t*5,Sin(j*13+p.x*.4f)*(2+t*7)),Violet[5-(int)(t*4)]);
                break;
            case Shape.Splinters:
                VioletGlow(p,24,18,1-t);
                Splinter(p,t,b.radius,RoundToInt(p.x));
                break;
            case Shape.Briar:
                VioletGlow(p,16,7,.7f*(1-t));
                if(t<.44f) Briar(p,-dir,9+5*Sin(p.x),3);
                else Splinter(p+Vector2.up*5,(t-.44f)/.56f,11,RoundToInt(p.x),p.y);
                break;
            case Shape.Slash:
                RakePixels(p,dir,b.radius,t,b.swing);
                break;
        }
    }

    private void RakePixels(Vector2 p,int dir,float reach,float t,int swing)
    {
        float head=InverseLerp(-.05f,.37f,t),fade=InverseLerp(.34f,.98f,t);
        VioletGlow(p+new Vector2(dir*reach*.7f,22),40,33,.52f*Sin(PI*t));
        for(int j=0;j<3;j++)
        for(int i=0;i<=150;i++)
        {
            float v=i/150f, s=swing==1?1-head*v:head*v;
            float theta=-1.03f+s*1.96f;
            Vector2 normal=new(dir*Cos(theta),-Sin(theta));
            Vector2 q=p+new Vector2(dir*7+normal.x*(reach-7-j*6),24+normal.y*(32-j*2)-j*2);
            if(q.y<p.y) continue;
            if(fade>.5f+.5f*Hash(i/8,j+1))
            {
                if(i%8==0 && fade<.96f) Dot(q+new Vector2(dir*12,10)*fade,Violet[4]);
                continue;
            }
            float r=(swing==2?3.6f:2.45f)*(1-t*.6f)*Pow(Max(0,Sin(PI*v)),.72f);
            for(float m=-r;m<r;m+=.6f)
            {
                Vector2 edge=q+normal*m;
                if(edge.y>=p.y) Dot(edge,Violet[m<-.4f*r?2:m<.13f*r?3:m<.64f*r?5:6]);
            }
        }
        if(t>.3f && swing!=1)
            Splinter(p+Vector2.right*(dir*reach*.73f),(t-.3f)/.7f,15,swing,p.y);
    }
}
