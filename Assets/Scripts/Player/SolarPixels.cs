using UnityEngine;
using static UnityEngine.Mathf;

// Shared point-sampled art for the world and the handbook. All distances are in 16 PPU pixels.
internal sealed class SolarPixels : System.IDisposable
{
    const int w = 384, h = 160;
    public const int Offset = 108;
    public Sprite Front { get; }
    public Sprite Rear { get; }
    public Sprite Icon { get; }

    readonly Texture2D fore, rear;
    public SolarPixels()
    {
        fore = Texture();
        rear = Texture();
        Front = Make(fore);
        Rear = Make(rear);
        Icon = MakeIcon();
    }

    static Texture2D Texture() => new Texture2D(w, h, TextureFormat.RGBA32, false)
    {
        filterMode = FilterMode.Point,
        wrapMode = TextureWrapMode.Clamp
    };
    static Sprite Make(Texture2D t) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
    Sprite MakeIcon()
    {
        pix = a;
        Orb(Vector2.zero, 16, hot);
        Orb(Vector2.zero, 14, gold);
        Orb(Vector2.zero, 12, dark);
        Star(Vector2.zero, 9, sun);
        Orb(Vector2.zero, 3, gold);
        for (int i = 0; i < 8; i++)
            Stroke(Polar(16, i * PI / 4), Polar(20, i * PI / 4), sun);
        fore.SetPixels32(a);
        fore.Apply();
        var t = new Texture2D(42, 42, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point
        };
        t.SetPixels(fore.GetPixels(w / 2 - 21, h / 2 - 21, 42, 42));
        t.Apply();
        return Make(t);
    }

    private readonly Sprite[] shards = new Sprite[3];
    public Sprite Shard(BookSkill boss)
    {
        int id = (int)boss;
        if (shards[id]) return shards[id];
        var tint = id == 0 ? new Color32(255, 86, 68, 255) : id == 1 ? mint : new Color32(92, 207, 255, 255);
        var t = new Texture2D(17, 21, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var data = new Color32[17 * 21];
        for (int y = -10; y <= 10; y++)
        for (int x = -8; x <= 8; x++)
        {
            int edge = Abs(x) * 3 + Abs(y) * 2;
            if (edge > 19) continue;
            data[(y + 10) * 17 + x + 8] = edge > 16 ? dark : edge > 12 ? gold :
                (x == 0 && Abs(y) < 5 || y == 0 && Abs(x) < 3) ? sun : x < 0 ? tint : dark;
        }
        t.SetPixels32(data);
        t.Apply();
        return shards[id] = Make(t);
    }

    private Sprite framedIcon, halo;
    public Sprite HotbarIcon()
    {
        if (framedIcon) return framedIcon;
        const int size = 42;
        var colors = Icon.texture.GetPixels32();
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int dx = Min(x, size - 1 - x), dy = Min(y, size - 1 - y);
            int edge = Min(Min(dx, dy), (dx + dy - 4) / 2);
            if (dx + dy < 4) continue;
            int index = y * size + x;
            if (edge == 0) colors[index] = new Color32(27, 14, 22, 255);
            else if (edge == 1) colors[index] = y >= size / 2 ? gold : new Color32(193, 105, 28, 255);
            else if (edge == 2) colors[index] = y >= size / 2 ? sun : gold;
            else if (edge == 3) colors[index] = new Color32(94, 47, 16, 255);
            else if (colors[index].a == 0) colors[index] = new Color32(30, 13, 39, 255);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(colors);
        texture.Apply(false, true);
        framedIcon = Make(texture);
        return framedIcon;
    }

    public Sprite IconHalo()
    {
        if (halo) return halo;
        // Match the 42-pixel seal at native scale, with room for stepped outer light.
        const int size = 54;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };
        var colors = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = Vector2.Distance(new Vector2(x, y), Vector2.one * (size / 2));
            colors[y * size + x] = radius < 13 ? Alpha(sun, .04f)
                : radius < 17 ? Alpha(sun, .45f)
                : radius < 19 ? Alpha(gold, .76f)
                : radius < 22 ? Alpha(hot, .42f)
                : radius < 25 ? Alpha(hot, .17f) : default;
        }
        texture.SetPixels32(colors);
        texture.Apply(false, true);
        halo = Make(texture);
        return halo;
    }

    public void Dispose()
    {
        if (framedIcon)
        {
            Object.Destroy(framedIcon.texture);
            Object.Destroy(framedIcon);
        }
        if (halo)
        {
            Object.Destroy(halo.texture);
            Object.Destroy(halo);
        }
        foreach (var shard in shards)
        {
            if (!shard) continue;
            Object.Destroy(shard.texture);
            Object.Destroy(shard);
        }
        Object.Destroy(Icon.texture);
        Object.Destroy(Icon);
        Object.Destroy(Front);
        Object.Destroy(Rear);
        Object.Destroy(fore);
        Object.Destroy(rear);
    }

    Color32[] a = new Color32[w * h], b = new Color32[w * h], pix;
    Color32 gold = new Color32(255, 195, 57, 255), sun = new Color32(255, 253, 204, 255), hot = new Color32(255, 106, 23, 255), red = new Color32(222, 39, 34, 255), dark = new Color32(47, 13, 44, 255), mint = new Color32(78, 255, 168, 255);
    static Vector2 Polar(float r, float angle) => new Vector2(Cos(angle), Sin(angle)) * r;
    static Color32 Alpha(Color32 c, float m)
    {
        c.a = (byte)(255 * Clamp01(m));
        return c;
    }

    void Dot(Vector2 v, Color32 c, int r = 0)
    {
        int x = RoundToInt(v.x) + w / 2, y = RoundToInt(v.y) + h / 2;
        for (int j = -r; j <= r; j++)
            for (int i = -r; i <= r; i++)
                if (x + i >= 0 && x + i < w && y + j >= 0 && y + j < h)
                    pix[(y + j) * w + x + i] = c;
    }

    void Stroke(Vector2 u, Vector2 v, Color32 c, int r = 0)
    {
        int m = Max(1, CeilToInt((v - u).magnitude * 1.3f));
        for (int i = 0; i <= m; i++)
            Dot(Vector2.Lerp(u, v, (float)i / m), c, r);
    }

    void Arc(Vector2 p, float r, float start, float span, Color32 c, float aspect = 1)
    {
        int m = Max(1, CeilToInt(r * Abs(span) * 1.5f));
        for (int i = 0; i <= m; i++)
        {
            var q = Polar(r, start + span * i / m);
            q.y *= aspect;
            Dot(p + q, c);
        }
    }

    void Orb(Vector2 p, int r, Color32 c)
    {
        for (int i = -r; i <= r; i++)
        {
            int s = (int)Sqrt(r * r - i * i);
            for (int j = -s; j <= s; j++)
                Dot(p + new Vector2(j, i), c);
        }
    }

    void Star(Vector2 p, float r, Color32 c)
    {
        Stroke(p - Vector2.right * r, p + Vector2.right * r, c);
        Stroke(p - Vector2.up * r, p + Vector2.up * r, c);
        Dot(p, sun);
    }

    void Burst(Vector2 p, float q, float radius)
    {
        if (q < 0 || q >= 1)
            return;
        float f = 1 - Pow(1 - q, 3);
        Arc(p, radius * f * .73f, 0, 6.29f, Alpha(hot, 1 - q));
        for (int j = 0; j < 30; j++)
        {
            float u = j * 2.4f, l = radius * (.55f + .56f * Repeat(j * .618f, 1));
            var to = p + Polar(l * f, u) - Vector2.up * (q * q * 12);
            Stroke(to - Polar((1 - q) * l * .38f, u), to, Alpha(j % 3 == 0 ? sun : j % 2 == 0 ? gold : hot, 1 - q * q), j % 4 == 0 && q < .36f ? 1 : 0);
        }

        if (q < .4f)
        {
            Orb(p, (int)(radius * (.4f - q)), sun);
            Star(p, radius * (.85f - q), sun);
        }
    }

    public void DrawUnlock(float age, int tier)
    {
        System.Array.Clear(a, 0, a.Length);
        pix = a;
        Vector2 center = Vector2.zero;
        if (age < .46f)
        {
            float u = age / .46f;
            for (int j = 0; j < tier; j++)
            {
                Color32 tint = j == 0 ? new Color32(255, 72, 75, 255) :
                    j == 1 ? mint : new Color32(95, 198, 255, 255);
                for (int i = 9; i >= 0; i--)
                {
                    float f = Max(0, u - i * .027f);
                    var point = Polar(36 * (1 - f * f), j * 2.0944f + f * 4);
                    Orb(point, i < 4 ? 2 : 1, Alpha(tint, 1 - .095f * i));
                    if (i == 0) Star(point, 3, sun);
                }
            }
        }
        else
        {
            float t = age - .46f, fade = Clamp01((1.19f - t) * 3);
            Burst(center, t / .78f, 13 * tier);
            if (t > .09f)
            {
                int r = RoundToInt(9 * Min(1, t * 6));
                Orb(center, r + 2, Alpha(hot, fade));
                Orb(center, r + 1, Alpha(gold, fade));
                Orb(center, r, Alpha(dark, fade));
                Star(center, 5, Alpha(sun, fade));
                Star(Polar(r + 1, 5 * t), 3, Alpha(sun, fade));
                for (int i = 0; i < 8; i++)
                    Stroke(Polar(13, i * PI / 4), Polar(16, i * PI / 4), Alpha(gold, fade));
            }
        }
        fore.SetPixels32(a);
        fore.Apply(false);
    }

    public void Draw(float age, float flight, float power, float distance, bool flying, float impactAge, float impactX, float guardAge, int tier)
    {
        System.Array.Clear(a, 0, a.Length);
        System.Array.Clear(b, 0, b.Length);
        float t = age * 30, z = flight * 30;
        float scale = SolarEclipse.RadiusScale(tier);
        bool max = power >= .999f && tier == 3;
        Vector2 p = new Vector2(-Offset, 0), feet = p - Vector2.up * 16;
        if (age >= 0 && z < 9)
        {
            pix = b;
            float u = Clamp01(t / 45f), fade = z < 0 ? 1 : 1 - z / 9f;
            float r = 12 + 3 * tier + 6 * u + Sin(t * .26f) * 1.1f, theta = t * .046f;
            Orb(p, RoundToInt(r), Alpha(dark, .62f * fade));
            Arc(p, r, theta, tier * 2.0944f, Alpha(hot, .93f * fade));
            Arc(p, r - 3, theta + tier * 2.0944f, -tier * 2.0944f * u, Alpha(sun, fade));
            Arc(feet, 22 + 5 * u, 0, 6.29f, Alpha(gold, fade), .18f);
            for (int j = 0; j < 4 * tier; j++)
            {
                float v = j * .523599f + theta;
                Arc(p, r + 2, v, .31f, Alpha(gold, fade));
                var point = p + Polar(r + 2, v);
                Stroke(point, point + Polar(j % 3 == 0 ? 8 : 3, v), Alpha(j % 3 == 0 ? sun : hot, fade));
                if (j % 3 == 0)
                {
                    Vector2 m = p + Polar(r + 6, v);
                    for (int i = 0; i < 4; i++)
                        Stroke(m + Polar(4, v + i * 1.57f), m + Polar(4, v + (i + 1) * 1.57f), Alpha(gold, fade));
                }
            }

            for (int j = 0; j < 13 * tier; j++)
            {
                float f = Repeat(t * .031f + j * .618f, 1), v = j * 2.32f + f * 1.7f;
                float l = 59 - 42 * f;
                Stroke(p + Polar(l, v), p + Polar(l + 3, v - .066f), Alpha(j % 4 == 0 ? sun : gold, fade * Sin(f * 3.14f)));
            }

            pix = a;
            if (guardAge * 30 < 11)
            {
                Arc(p, 23, -1.15f, 2.3f, Alpha(sun, 1 - guardAge * 30 / 11f));
                Star(p + Vector2.right * 22, 11 - guardAge * 30, sun);
            }

            if (z < 0)
            {
                Vector2 m = p + new Vector2(15, 2);
                int size = RoundToInt(Lerp(6, 8, power) * u * scale);
                Orb(m, size + 2, hot);
                Orb(m, size + 1, gold);
                Orb(m, size, dark);
                Arc(m, size + 2, theta * 3, 2.2f, sun);
                Star(m + Polar(size + 2, theta * 3), 3, sun);
            }
        }

        if (z >= 0)
        {
            pix = a;
            if (age >= 0 && z < 21)
            {
                float f = z / 21f;
                Arc(feet, 24 + f * 9, 0, 6.29f, Alpha(mint, 1 - f), .22f);
                for (int j = 0; j < 6; j++)
                {
                    float q = Repeat(f + j * .33f, 1);
                    Vector2 m = feet + new Vector2((j % 2 == 0 ? 1 : -1) * (10 + 4 * (j / 2)), q * 41);
                    Star(m, 2, Alpha(mint, Sin(q * 3.14f)));
                }
            }

            var at = p + new Vector2(distance * 16, 1);
            if (age >= 0) Burst(p + Vector2.right * 13, z / 13f, 29 * scale);
            if (flying)
            {
                float r = Lerp(11, 17, power) * scale * (1 + .045f * Sin(z * 1.6f));
                float len = Min(19 + 30 * tier, z * 7.8f);
                for (int j = 0; j < 8 * tier; j++)
                {
                    float v = Repeat(j * .618f, 1), f = Repeat(j * .372f + z * .08f, 1);
                    var m = at + new Vector2(-len * f, (v - .5f) * r * 3);
                    Stroke(m, m - Vector2.right * (3 + v * 9), Alpha(j % 3 == 0 ? sun : gold, 1 - f));
                }

                for (int j = (int)len; j >= 0; j--)
                {
                    float f = 1 - j / (len + 1);
                    float y = Sin(j * .18f - z * .9f) * r * .2f * (1 - f);
                    float rad = (r * .87f + 2 * Sin(j * .23f + z)) * f;
                    for (int i = -(int)rad; i <= rad; i++)
                    {
                        float q = Abs(i) / (rad + .01f);
                        Dot(at + new Vector2(-j, y + i), Alpha(q < .17f ? sun : q < .41f ? gold : q < .83f ? hot : red, Min(1, f * 2)));
                    }
                }

                for (int d = 0; d < tier; d++)
                    for (int j = 0; j < len; j++)
                    {
                        float f = j / len;
                        float y = Sin(f * 6 + z * .45f + d * 2 * PI / tier) * r * (1.5f - .66f * f);
                        Dot(at + new Vector2(-j, y), Alpha(d == 0 ? gold : d == 1 ? sun : hot, 1 - f * .8f), j < 24 ? 1 : 0);
                    }

                Orb(at, (int)r + 2, red);
                Orb(at, (int)r + 1, gold);
                Orb(at, (int)r - 1, sun);
                Orb(at, (int)r - 4, dark);
                if (tier == 1)
                {
                    Orb(at + Vector2.left * 3, (int)r - 1, dark);
                    Star(at + Vector2.right * (r - 2), 2, sun);
                }
                else if (tier == 2)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        float angle = z * .25f + i * PI;
                        Arc(at, r + 4, angle - 2, 2, gold);
                        Orb(at + Polar(r + 4, angle), 3, hot);
                        Star(at + Polar(r + 4, angle), 3, sun);
                    }
                }
                else
                {
                    Arc(at, r + 5, 0, 2 * PI, gold);
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = i * PI / 6 - z * .09f;
                        Stroke(at + Polar(r + 5, angle), at + Polar(r + (i % 3 == 0 ? 14 : 8), angle), sun);
                    }
                }
                for (int j = 0; j < (tier == 3 ? 5 : 0); j++)
                {
                    float v = j * 1.257f - z * .32f;
                    Arc(at, r + 4, v, .87f, hot);
                    Arc(at, r + 5, v, .58f, sun);
                    Star(at + Polar(r + 3, v), 2, sun);
                }

                if (tier > 1)
                {
                    Star(at, r * .62f, gold);
                    Orb(at, max ? 4 : 2, sun);
                }
                Arc(at, r + 8, -1.12f, 2.24f, sun);
                if (max)
                    Arc(at, r + 11, -.9f, 1.8f, gold);
            }

            if (impactAge >= 0 && impactAge < .8f)
                Burst(p + new Vector2(impactX * 16, 1), impactAge * 30 / 23f, Lerp(44, 61, power) * scale);
        }

        fore.SetPixels32(a);
        fore.Apply();
        rear.SetPixels32(b);
        rear.Apply();
    }
}