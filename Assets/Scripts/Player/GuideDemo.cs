using UnityEngine;
using UnityEngine.UI;
using static PlayerStatusPanel;

// This stage only draws UI sprites. It never calls combat, unlock or physics code.
internal sealed class GuideDemo
{
    public const float Period = 2.65f;
    private readonly GuideArt art;
    private readonly SolarPixels solar = new();
    private readonly Image seal, rays;

    private ZenithPixels zenith;
    public void Dispose()
    {
        zenith?.Dispose();
        solar.Dispose();
    }
    private readonly Sprite[] backstep = Resources.LoadAll<Sprite>("WarriorMotion/Backstep");
    private readonly RectTransform ledge;
    private readonly Image hero, foe, fx, water;
    private readonly Image[] links = new Image[7];
    private readonly int[] iconFrames = { 7, 43, 71, 19, 78, 22, 80 };
    private readonly int[] swing = {14,15,16,17,18,19,20,21,22,23,24,25,77,78,79,80,81,82,83};

    public GuideDemo(RectTransform stage, GuideArt art)
    {
        this.art = art;
        System.Array.Sort(backstep, (a, b) => string.CompareOrdinal(a.name, b.name));
        Box(stage, 0, 0, 600, 338, Color.white).sprite = art.sky;
        Box(stage, 0, 67, 600, 197, new Color(.65f,.76f,.87f)).sprite = art.village;
        for (int i = 0; i < 15; i++)
            Box(stage, i * 40, 244, 40, 40, Color.white).sprite = art.floor;
        ledge = Box(stage, 196, 138, 208, 18, new Color32(38,40,60,255)).rectTransform;
        Box(ledge,0,0,208,4,new Color32(218,162,89,255));
        for (int i=0;i<8;i++) Box(ledge,i*26+1,4,24,8,new Color32(131,78,50,255));
        water = Layer(stage);
        seal = Layer(stage);
        foe = Layer(stage);
        for (int i = 0; i < links.Length; i++) links[i] = Layer(stage);
        hero = Layer(stage);
        fx = Layer(stage);
        rays = Layer(stage);
    }

    private static Image Layer(Transform stage)
    {
        var layer = Box(stage, 0, 0, 1, 1, Color.white);
        layer.rectTransform.pivot = new Vector2(.5f, 0);
        return layer;
    }

    public Sprite Icon(int index)
    {
        if (index == 13) return art.hero[46];
        if (index == 12) return PhoenixMantle.Icon;
        if (index == 11) return solar.Icon;
        if (index == 2) return backstep[3];
        if (index < iconFrames.Length) return art.hero[iconFrames[index]];
        return index == 7 ? art.slashIcon : index == 8 ? art.graspIcon : art.anchorIcon;
    }

    private static void Pose(Image image, Sprite sprite, float x, float y, float scale, bool flip = false)
    {
        image.enabled = true;
        image.sprite = sprite;
        var rect = image.rectTransform;
        rect.sizeDelta = sprite.rect.size * scale;
        rect.localScale = new Vector3(flip ? -1 : 1, 1, 1);
        rect.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(y) - 247);
    }

    private static float Arc(float t)
    {
        t = Mathf.Clamp01(t);
        return 4 * t * (1 - t);
    }

    // Return the key being demonstrated, or -1 between presses.
    public int Draw(int index, float t, int tier)
    {
        seal.enabled = rays.enabled = water.enabled = fx.enabled = false;
        foreach (var link in links) link.enabled = false;
        bool mirror = index == 10;
        bool faceLeft = mirror;
        ledge.gameObject.SetActive(index == 13);
        bool enemy = index >= 3 && index != 13;
        int lit = -1, monster = 0;
        float x = 162, y = 0, target = 425;
        float a = t - .32f;
        Sprite pose = art.hero[(int)(t * 8) % 6];
        if (a >= 0 && a < .32f) lit = 0;
        switch (index)
        {
            case 12:
                lit = a < 0 ? -1 : a < .23f ? 0 : a < .5f ? 1 : -1;
                if (a >= .23f && a < .85f)
                {
                    pose = PhoenixMantle.SwingFrame(73);
                    Pose(water, PhoenixMantle.Frame(a < .34f ? 1 : 2), x, 34, 2.6f);
                }
                if (a >= .85f && a < 1.45f) {
                    int cell = Mathf.Min(6, (int)((a-.85f)*12));
                    pose = cell<2 ? art.hero[77+cell] : PhoenixMantle.SwingFrame(64+cell);
                }
                if (a >= 1.13f && a < 1.62f)
                    Pose(fx, PhoenixMantle.SwingFrame(15+Mathf.Min(18,(int)((a-1.13f)*40))), x+138, -30, 2.46f);
                if (a >= 1.62f) Pose(fx, PhoenixMantle.Frame(a < 1.92f ? 7 : 11+(int)(a*20)%13), target, -9, 1.7f);
                break;
            case 13:
                x = 300;
                float fall = Mathf.Clamp01((t - .85f) / .53f);
                y = 106 * (1 - fall * fall);
                if (t >= .32f && t < 1.14f) lit = t < .85f ? 0 : 1;
                if (fall > 0 && fall < 1) pose = art.hero[45 + (int)(fall * 4)];
                else if (fall == 1 && t < 1.54f) pose = art.hero[65];
                break;
            case 0:
                faceLeft = t < 1.32f;
                x = 446 - 292 * Mathf.Clamp01((faceLeft ? t - .18f : 2.45f - t) / .96f);
                if (x > 154 && x < 446)
                {
                    pose = art.hero[6 + (int)(t * 12) % 8];
                    lit = faceLeft ? 0 : 1;
                }
                else lit = -1;
                break;
            case 1:
                x = 300;
                if (a >= 0 && a < 1.37f)
                {
                    float b = a - .54f;
                    y = b < 0 ? 88 * Arc(a / 1.08f) : 88 + b * (205 - 376 * b);
                    pose = art.hero[b < .27f ? 41 + Mathf.Min(3, (int)((b < 0 ? a : b) * 11)) : 45 + (int)(a * 9) % 4];
                    if (b >= 0 && b < .32f) lit = 1;
                }
                else if (a >= 1.37f && a < 1.53f) pose = art.hero[65];
                break;
            case 2:
                x = 461 - 339 * Mathf.Clamp01(a / .36f);
                if (a >= 0 && a < .36f)
                {
                    pose = backstep[Mathf.Min(7, (int)(a * 8 / .36f))];
                    Pose(water, pose, x + 60, 0, 3);
                    water.color = new Color(.55f,.9f,1,.41f);
                }
                break;
            case 3:
            case 6:
                x = 234;
                target = 328;
                bool combo = index == 6;
                int frame = (int)(a * 12);
                if (a >= 0 && frame < (combo ? swing.Length : 9))
                {
                    pose = art.hero[swing[frame]];
                    bool hit = frame == 5 || frame == 9 || frame == 14;
                    if (hit) { monster = 2; target += 20; }
                    if (combo && frame >= 5 && frame <= 7) lit = 1;
                    if (combo && frame >= 10 && frame <= 12) lit = 2;
                }
                break;
            case 4:
                x = 184 + Mathf.Clamp01(a / .87f) * 113;
                target = 370;
                if (a >= 0 && a < .87f)
                {
                    y = a < .56f ? 113 * Arc(a / 1.12f) : 113 * (1 - Mathf.Pow((a - .56f) / .31f, 2));
                    pose = art.hero[a < .56f ? 43 : 78];
                    if (a >= .56f) lit = 1;
                }
                if (a >= .87f && a < 1.37f)
                {
                    pose = art.hero[79 + (int)((a - .87f) * 10)];
                    monster = 2;
                }
                break;
            case 5:
                x = 216;
                target = 343;
                monster = a < 0 ? 0 : a < .55f ? 2 : a < .7f ? 3 : a < 1.31f ? 2 : 0;
                lit = a >= .45f && a < .75f ? 0 : -1;
                if (a >= .45f && a < 1.1f)
                    pose = art.hero[22 + Mathf.Min(3, (int)((a - .45f) * 7))];
                break;
            case 7:
                if (a >= 0 && a < .75f) pose = art.hero[swing[(int)(a * 12)]];
                if (a >= .4f && a < 1.31f)
                    Pose(fx, art.slash[(int)(a * 10) % 2], x + 46 + (a - .4f) * 358, -15, 2.45f);
                if (a >= 1 && a < 1.4f) monster = 2;
                break;
            case 8:
                if (a >= .25f && a < .54f) lit = 1;
                if (a >= .25f && a < 1.24f) pose = art.cast[Mathf.Min(3, (int)((a - .25f) * 6))];
                if (a >= .6f && a < 1.98f)
                {
                    monster = 2;
                    int f = a > 1.82f ? 3 : Mathf.Min(2, (int)((a - .6f) * 10));
                    Pose(fx, art.roots[f], target, 0, 4);
                }
                break;
            case 11:
                lit = t < .16f ? -1 : t < .41f ? 0 : t < .66f ? 1 : t < .95f ? 2 : -1;
                if (tier == 3) { x = 105; target = 366; }
                float age = t - .66f;
                if (age < 0) break;
                float elapsed = age - SolarEclipse.ChargeSeconds;
                if (elapsed < .5f)
                    pose = art.anchor[elapsed < 0 ? (age < .16f ? 3 : 0) : elapsed < .33f ? 1 : 3];
                if (tier == 3)
                {
                    zenith ??= new ZenithPixels();
                    float zenithFrame = age * ZenithPixels.Rate;
                    if (zenithFrame < ZenithPixels.End)
                    {
                        zenith.Draw(Mathf.Floor(zenithFrame), true);
                        Pose(rays, zenith.Sprite, 300, -97.5f, 1.875f);
                    }
                    if (zenithFrame >= 65 && zenithFrame < 73 || zenithFrame >= 86 && zenithFrame < 100) monster = 2;
                    break;
                }
                float hitTime = elapsed - .32f;
                if (hitTime >= 0 && hitTime < .45f) monster = 2;
                float reach = (target - x) / 48f;
                solar.Draw(age, elapsed, 1f, 1 + elapsed * 14.7f, elapsed >= 0 && elapsed < .61f,
                    hitTime >= 0 ? hitTime : 10f, reach, 10f, Mathf.Max(1, tier));
                float px = x + SolarPixels.Offset * 3;
                float py = 48 - solar.Front.rect.height * 1.5f;
                Pose(seal, solar.Rear, px, py, 3);
                Pose(rays, solar.Front, px, py, 3);
                break;
            default:
                if (a >= .25f && a < .5f) lit = 1;
                if (a >= .5f && a < .8f) lit = 2;
                float travel = a - .67f;
                if (a >= .5f && a < 1.98f)
                    pose = art.anchor[travel < 0 ? 0 : travel < .54f ? 1 : travel < 1.12f ? 2 : 3];
                target = 423 - 168 * Mathf.Clamp01((travel - .65f) / .37f);
                if (travel > .65f && travel < 1.38f) monster = 2;
                if (travel >= 0 && travel < 1.12f)
                {
                    bool back = travel > .54f;
                    float length = 284 * Mathf.Clamp01(back ? (1.12f - travel) / .58f : travel / .54f);
                    float tip = x + (back ? 43 : 69) + length;
                    float sign = mirror ? -1 : 1;
                    float origin = mirror ? 600 - x : x;
                    int count = Mathf.CeilToInt(length / 44);
                    for (int i = 0; i < count; i++)
                        Pose(links[i], art.gear[1], origin + sign * ((back ? 37 : 63) + i * 44), 46, 2, mirror);
                    Pose(fx, art.gear[0], mirror ? 600 - tip : tip, 11, 2, mirror);
                    Pose(water, TidalFlow.Frame(back ? travel - .54f : travel, 1.12f - travel),
                        origin + sign * (tip - x + (back ? 24 : -24)), -4, 1.7f, back != mirror);
                }
                break;
        }
        foe.enabled = enemy;
        if (enemy) Pose(foe, art.lancer[monster], mirror ? 600 - target : target, 0, 2.65f, !mirror);
        Pose(hero, pose, mirror ? 600 - x : x, y, pose.rect.width == 69 || index >= 9 ? 3 : 2.8f, faceLeft);
        return lit;
    }
}
