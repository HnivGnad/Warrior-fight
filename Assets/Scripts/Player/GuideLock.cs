using UnityEngine;

// Native pixel grids for the narrow list seal and the wider preview.
internal static class GuideLock
{
    public static Sprite Create(bool large)
    {
        int w = large ? 151 : 145, h = large ? 71 : 21;
        var pixels = new Color32[w * h];
        Color32 ink = new(7,14,27,255), iron = new(49,69,89,255), steel = new(93,119,138,255),
            rim = new(158,183,194,255), bronze = new(135,72,36,255), gold = new(226,150,57,255),
            light = new(255,221,133,255);
        void Dot(int x, int y, Color32 c)
        {
            x += w/2; y += h/2;
            if ((uint)x < w && (uint)y < h) pixels[y*w+x] = c;
        }
        for (int y = -h/2; y <= h/2; y++)
        for (int x = -w/2; x <= w/2; x++)
        {
            int a = Mathf.Abs(x), b = Mathf.Abs(y);
            if (large)
            {
                int d = a+b;
                Dot(x,y, d < 30 ? new Color32(27,44,62,255) : new Color32(15,28,45,255));
                if (d == 30 || d == 33 || a == 74 || b == 34) Dot(x,y,iron);
                if (a >= 67 && b >= 27 && a+b == 101) Dot(x,y,gold);
            }
            else if (a > 28 && a < 64 && b == 0) Dot(x,y,iron);
            if (Mathf.Abs(a-(large ? 52 : 25))+b <= (large ? 2 : 1)) Dot(x,y,steel);
        }
        // Alternating flat and edge-on links.
        for (int slope=-1; slope<=1; slope+=2)
        for (int i=-10;i<=10;i++)
        {
            if (!large && Mathf.Abs(i)>2) continue;
            int cx=i*6, cy=slope*i*3;
            for(int x=-5;x<=5;x++)
            for(int y=-4;y<=4;y++)
            {
                float u=Mathf.Abs(x*2+y*slope), v=Mathf.Abs(y*2-x*slope);
                if ((i&1)==0)
                {
                    if (u>10 || v>6 || u+v>13 || (u<6 && v<2)) continue;
                    Dot(cx+x,cy+y, u>8 || v>4 || u+v>11 ? ink : y*2-x*slope>1 ? steel : iron);
                }
                else if (u<=9 && v<=3)
                    Dot(cx+x,cy+y,v>2 ? ink : y*2-x*slope>0 ? steel : iron);
            }
        }
        int scale=large ? 2 : 1;
        string[] rows={
            "....#####....",
            "...#lllll#...",
            "..#lsrrrsr#..",
            "..#lr###rs#..",
            "..#sr#.#rs#..",
            "..#sr#.#rs#..",
            ".###########.",
            "#ggggggggggg#",
            "#gyyyyyyyyyb#",
            "#gyyyy#yyyyb#",
            "#gyyy###yyyb#",
            "#byyy###yyyb#",
            "#byyyy#yyyyb#",
            "#byyy###yyyb#",
            ".#bbbbbbbbb#.",
            "..#########.."
        };
        for(int y=0;y<rows.Length;y++)
        for(int x=0;x<13;x++)
        {
            char c=rows[y][x];
            if(c=='.') continue;
            var color=c switch { 'l'=>rim,'s'=>steel,'r'=>iron,'b'=>bronze,'g'=>light,'y'=>gold,_=>ink };
            for(int a=0;a<scale;a++)
            for(int b=0;b<scale;b++) Dot((x-6)*scale+a,(7-y)*scale+b,color);
        }
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        tex.SetPixels32(pixels);
        tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    public static void Release(Sprite sprite)
    {
        if (!sprite) return;
        Object.Destroy(sprite.texture);
        Object.Destroy(sprite);
    }
}
