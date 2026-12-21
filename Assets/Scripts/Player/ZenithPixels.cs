using UnityEngine;
using static UnityEngine.Mathf;

// Draw at 16 pixels per unit in both the world and the handbook.
// Coordinates are measured downwards from the top left of the drawing surface.
internal sealed class ZenithPixels : System.IDisposable
{
    public const int Width = 320, Height = 180;
    public const int FirstStrike = 56, Interval = 9, Blast = 86, End = 120;
    public const float Rate = 25;
    public const int FloorPadding = 64, SealRadius = 27, BlastRadius = 32;
    public const int BeamWidth = 17, FlameHeight = 94;
    public static readonly Vector2 Feet = new Vector2(56, 128);
    public readonly Vector2[] Marks = { new(119, 128), new(195, 128), new(271, 128) };
    public readonly bool[] Valid = { true, true, true };
    public Vector2 SunCenter = new(195, 40);
    public Sprite Sprite
    {
        get;
    }
    private readonly Texture2D tex;
    private readonly Color32[] pix;
    private readonly int rows;
    public ZenithPixels(int padding = 0)
    {
        rows = Height + padding;
        pix = new Color32[Width * rows];
        tex = new Texture2D(Width, rows, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        Sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, Width, rows), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
    }
    public void Dispose()
    {
        Object.Destroy(Sprite);
        Object.Destroy(tex);
    }
    private static readonly Color32 black = Rgb(12, 6, 27), red = Rgb(230, 48, 43), ember = Rgb(255, 101, 28), gold = Rgb(255, 190, 49), ivory = Rgb(255, 250, 187), white = Rgb(255, 255, 241);
    static Color32 Rgb(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);
    static Color32 Alpha(Color32 c, float t)
    {
        c.a = (byte)(255 * Clamp01(t));
        return c;
    }

    static float Ease(float t) => SmoothStep(0, 1, Clamp01(t));

    static Vector2 Polar(float r, float a) => new Vector2(r * Cos(a), r * Sin(a));
    void Dot(Vector2 p, Color32 c, int n = 0)
    {
        int x = RoundToInt(p.x), y = rows - 1 - RoundToInt(p.y);
        for (int i = x - n; i <= x + n; i++) for (int j = y - n; j <= y + n; j++) if (i >= 0 && i < Width && j >= 0 && j < rows) pix[j * Width + i] = c;
    }
    void Line(Vector2 a, Vector2 b, Color32 c, int n = 0)
    {
        int m = Max(1, CeilToInt((a - b).magnitude * 1.35f));
        for (int i = 0; i <= m; i++) Dot(Vector2.Lerp(a, b, i / (float)m), c, n);
    }
    void Ring(Vector2 p, float r, Color32 c, float asp = 1, float a = 0, float len = 6.29f)
    {
        int m = Max(2, CeilToInt(r * len * 1.6f));
        for (int i = 0; i <= m; i++)
        {
            var d = Polar(r, a + len * i / m);
            Dot(p + new Vector2(d.x, d.y * asp), c);
        }
    }
    void Disk(Vector2 p, int r, Color32 c)
    {
        for (int y = -r; y <= r; y++)
        {
            int s = (int)Sqrt(r * r - y * y);
            Line(p + new Vector2(-s, y), p + new Vector2(s, y), c);
        }
    }
    void Star(Vector2 p, float size, Color32 c)
    {
        Line(p - new Vector2(size, 0), p + new Vector2(size, 0), c);
        Line(p - new Vector2(0, size * 1.45f), p + new Vector2(0, size * 1.45f), c);
        if (size > 4) Dot(p, white, 1);
    }
    void Sun(float t, float pulse)
    {
        Vector2 o = SunCenter;
        float q = Ease((t - 6) / 28) * Ease((109 - t) / 16);
        if (q == 0) return;
        float r = 20 * q + 2 * pulse;
        for (int i = 0; i < 64; i++)
        {
            float a = i * PI / 32 + t * .009f;
            float l = (4 + Pow(.5f + .5f * Sin(i * 7.3f + t * .32f), 3) * 10 + (i % 8 == 0 ? 8 : 0)) * q;
            Line(o + Polar(r + 1, a), o + Polar(r + l, a - .07f), i % 4 == 0 ? gold : i % 3 == 0 ? red : ember);
        }
        for (int j = 0; j < 3; j++)
        {
            float a = t * .061f + j * 2 * PI / 3;
            Ring(o, r + 6, gold, 1, a, 1.65f);
            Star(o + Polar(r + 6, a), 2, ivory);
        }
        for (int j = -1; j <= 1; j += 2)
        {
            Line(o + new Vector2(j * r, 0), o + new Vector2(j * r * 4, 0), gold);
            Line(o + new Vector2(j * r, 2), o + new Vector2(j * r * 2, 2), red);
            Star(o + new Vector2(j * r * 2.45f, 0), 3, ivory);
        }
        Disk(o, RoundToInt(r + 2), ember);
        Disk(o, RoundToInt(r + 1), ivory);
        Disk(o + new Vector2(-r * (1 - Ease((t - 14) / 26)), 0), RoundToInt(r - 1), black);
        if (t > 37)
        {
            Ring(o, r - 2, red, 1, t * .12f, 1.4f);
            Star(o + Polar(r, t * .085f), 3 + pulse * 4, white);
        }
    }
    void Strike(int i, float t)
    {
        if (!Valid[i]) return;
        Vector2 foot = Marks[i], apex = SunCenter;
        float u = t - (FirstStrike + i * Interval), q = Ease((t - 18 - i * 4) / 9) * Ease((105 - t) / 16);
        if (q == 0) return;
        Ring(foot, SealRadius * q, gold, .16f);
        Ring(foot, 22 * q, ember, .13f);
        for (int j = 0; j < 4; j++) Dot(foot + new Vector2(Cos(j * 1.57f + t * .13f) * 26 * q, Sin(j * 1.57f + t * .13f) * 4), ivory, 1);
        if (u < 0)
        {
            float f = Clamp01((u + 11) / 10);
            Line(foot - new Vector2(0, 7), foot - new Vector2(0, 7 + 45 * f), Alpha(gold, .68f));
            Star(foot - new Vector2(0, 7 + 45 * f), 1 + 4 * f, ivory);
            if (u >= -7)
            {
                var tip = Vector2.Lerp(apex, foot, Pow(Clamp01((u + 7) / 7), 2));
                Line(apex, tip, red, 3);
                Line(apex, tip, gold, 2);
                Line(apex, tip, ivory, 1);
                Star(tip, 6, white);
            }
        }
        else if (u < 24)
        {
            float fade = 1 - u / 24;
            var end = Vector2.Lerp(apex, foot, Ease((u - 5) / 14));
            int s = RoundToInt((BeamWidth / 2 - 2) * fade * fade);
            Line(end, foot, red, s + 2);
            Line(end, foot, ember, s + 1);
            Line(end, foot, ivory, s);
            for (int j = 0; j < 25; j++)
            {
                float a = 3.3f + j * 2.83f / 24;
                float r = (18 + 30 * Repeat(.618f * j, 1)) * (1 - fade * fade);
                var p = foot + Polar(r, a) + new Vector2(0, u * u * .034f);
                if (p.y < foot.y) Line(p, p - Polar(7 * fade, a), j % 3 == 0 ? ivory : gold);
            }
            Star(foot - new Vector2(0, 5), 10 * fade, white);
            Ring(foot, 38 * (1 - fade * fade), Alpha(ember, fade), .25f);
        }
        if (t >= Blast && t < Blast + 20)
        {
            float k = Clamp01((t - Blast) / 20);
            float size = Pow(1 - k, 2);
            for (int j = -BlastRadius; j <= BlastRadius; j++)
            {
                float l = Max(0, 1 - Abs(j) / (BlastRadius + 1f));
                float y = Pow(l, 1.65f) * (FlameHeight + 18 * Sin(j * 2 + t) + 10 * Sin(j * 1.5f - t * 1.5f)) * size;
                var b = foot + new Vector2(j, 0);
                Line(b, b - new Vector2(0, y), red);
                Line(b, b - new Vector2(0, y * .8f), gold);
                Line(b, b - new Vector2(0, y * .55f), white);
            }
            Line(foot - new Vector2(27 * size, 0), foot + new Vector2(27 * size, 0), white);
        }
    }
    public void Draw(float t, bool shade = false)
    {
        float pulse = Clamp01(1 - Abs(t - Blast) / 4);
        for (int i = 0; i < 3; i++) pulse = Max(pulse, Clamp01(1 - Abs(t - FirstStrike - i * Interval) / 4));
        System.Array.Fill(pix, shade ? Alpha(black, Darkness(t)) : default);
        if (t > 0 && t < 51)
        {
            float q = Ease(t / 12) * Ease((51 - t) / 9);
            var p = new Vector2(56, 112);
            Ring(new Vector2(56, 128), q * 27, gold, .18f);
            for (int j = 0; j < 3; j++)
            {
                float b = j * 2.094f + t * .12f;
                Ring(p, 23 * q, gold, 1, b, 1.55f);
                Star(p + Polar(q * 23, b), 3, ivory);
                for (int k = 0; k < 9; k++)
                {
                    float f = Ease((t - 6 - j * 4 - k * .38f) / 24);
                    Vector2 pos = Vector2.Lerp(p, SunCenter, f) + new Vector2(0, -(28 + j * 13) * Sin(f * PI));
                    if (f > 0 && f < 1) Dot(pos, j == 0 ? red : j == 1 ? Rgb(86, 254, 190) : Rgb(84, 189, 255), k < 3 ? 1 : 0);
                }
            }
        }

        for (int i = 0; i < 3; i++) Strike(i, t);
        Sun(t, pulse);
        if (t > 86 && t < 116)
        {
            float f = (t - 86) / 30;
            for (int j = 0; j < 96; j++)
            {
                if (!Valid[j % 3]) continue;
                var mark = Marks[j % 3];
                float x = mark.x - 24 + Repeat(j * .618f, 1) * 48;
                var p = new Vector2(x + 8 * Sin(f * 5 + j), mark.y - f * (15 + Repeat(j * .35f, 1) * 90));
                Line(p, p + new Vector2(0, 3 * (1 - f)), Alpha(j % 2 == 0 ? gold : ember, 1 - f));
            }
        }
        Upload();
    }
    public static float Darkness(float t) => Ease(t / 29) * Ease((End - t) / 27) * .63f;
    void Upload()
    {
        tex.SetPixels32(pix);
        tex.Apply(false);
    }

    public void Evolve(float age)
    {
        System.Array.Clear(pix, 0, pix.Length);
        SunCenter = new Vector2(160, 90);

        for (int i = 0; i < 3; i++)
        {
            var tint = i == 0 ? red : i == 1 ? Rgb(86, 254, 190) : Rgb(84, 189, 255);
            for (int j = 12; j >= 0; j--)
            {
                float progress = Ease((age - j * .015f) / 1.1f);
                var point = SunCenter + Polar((1 - progress) * 40, i * PI * 2 / 3 + progress * 5);
                if (progress < 1)
                {
                    Disk(point, j == 0 ? 4 : 2, Alpha(tint, 1 - j / 14f));
                    if (j == 0) Star(point, 4, ivory);
                }
            }
        }
        if (age > .85f)
        {
            float f = Clamp01((age - 1.05f) / .65f);
            Sun(6 + (age - .85f) * 56, 1 - f);
            if (f > 0 && f < 1)
            {
                Ring(SunCenter, 60 * Sqrt(f), Alpha(gold, 1 - f));
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * PI / 12;
                    Line(SunCenter + Polar(48 * f, angle), SunCenter + Polar(55 * f, angle), Alpha(ivory, 1 - f));
                }
                if (f < .25f) Star(SunCenter, 28 * (1 - 4 * f), white);
            }
        }
        Upload();
    }

}

