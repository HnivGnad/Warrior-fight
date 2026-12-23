using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public sealed class PhoenixMantle : MonoBehaviour
{
    public const string SaveKey = "WarriorFight.Run.Phoenix";
    public const float Drain = 10;
    public bool Active { get; private set; }
    public bool Unlocked { get; private set; }
    private Player hero;
    private Entity_Health hp;
    private Collider2D body;
    private SpriteRenderer warrior, aura, wings;
    private float wingStart, wingLife;
    private int dash;
    private readonly List<SpriteRenderer> shots = new();
    private static Texture2D sheet, outline;
    private static readonly Sprite[] sprites = new Sprite[24];
    private static readonly Dictionary<Sprite, Sprite> outlines = new();
    private static Sprite icon;
    private Text notice;
    private int Rank => hero.Evolution.Rank(EvolutionSkill.Phoenix);
    private SpriteRenderer flare;
    private static Texture2D blades, flames, rebirth;
    private static readonly Sprite[] bladeCells = new Sprite[105];
    private static readonly Sprite[] flameCells = new Sprite[288];
    private static readonly Sprite[] rebirthCells = new Sprite[28];

    // Each rank has eleven original swing poses and eight travelling frames per stroke.
    private static Sprite Blade(int rank, int cell)
    {
        if (!blades) blades = Load("PhoenixBlades");
        int i = (rank - 1) * 35 + cell;
        if (!bladeCells[i]) bladeCells[i] = Slice(blades,
            new Rect(i % 15 * 69, blades.height - (i / 15 + 1) * 44, 69, 44), Vector2.one * .5f);
        return bladeCells[i];
    }

    // The first 21 frames are the activation, then 75 frames of ground fire at 25 fps.
    private static Sprite Flame(int rank, int cell)
    {
        if (!flames) flames = Load("PhoenixFlames");
        int i = (rank - 1) * 96 + cell;
        if (!flameCells[i]) flameCells[i] = Slice(flames,
            new Rect(i % 18 * 144, flames.height - (i / 18 + 1) * 104, 144, 104), new Vector2(.5f, 12f/104));
        return flameCells[i];
    }

    private IEnumerator Rebirth(SpriteRenderer field)
    {
        if (!rebirth) rebirth = Load("PhoenixRebirth");
        for (float t = 0; t < 1.12f; t += Time.deltaTime)
        {
            int i = Mathf.Min(27, (int)(t * 25));
            if (!rebirthCells[i]) rebirthCells[i] = Slice(rebirth,
                new Rect(i % 7 * 184, rebirth.height - (i / 7 + 1) * 156, 184, 156), new Vector2(.5f, 0));
            field.sprite = rebirthCells[i];
            yield return null;
        }
    }


    private static Texture2D Load(string path, bool readable = false)
    {
        var t = new Texture2D(2,2,TextureFormat.RGBA32,false);
        t.LoadImage(Resources.Load<TextAsset>(path).bytes,!readable);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    private static Sprite Slice(Texture2D texture, Rect rect, Vector2 pivot, float ppu = 16) =>
        Sprite.Create(texture,rect,pivot,ppu,0,SpriteMeshType.FullRect);

    // Four columns of 128 x 112 pixel frames. Wings and bursts pivot at their base.
    internal static Sprite Frame(int i)
    {
        if (!sheet)
        {
            sheet = Load("Phoenix", true);
            // Sample the original wings once, before releasing the CPU copy.
            const int size = SolarPixels.SkillSize;
            var pixels = new Color32[size * size];
            for (int y = 0; y < 22; y++)
            for (int x = 0; x < 32; x++)
                pixels[(y + 10) * size + x + 5] = sheet.GetPixel(283 + x * 76 / 32, 657 + y * 52 / 22);
            icon = SolarPixels.FrameSkill(pixels);
            sheet.Apply(false, true);
        }
        if (!sprites[i]) sprites[i] = Slice(sheet,
            new Rect(i%4*128, sheet.height-112*(1+i/4),128,112),
            new Vector2(.5f, i is 3 or 4 or 5 or 10 ? .5f : i>=11 ? 6f/112 : 0));
        return sprites[i];
    }

    // 40 fps at the strike marker. The long flight loops without replaying the sword arc.
    private static Texture2D swingSheet;
    private static readonly Sprite[] swingFrames = new Sprite[74];
    private SpriteRenderer gathering;
    private Sprite previousPose, tintedPose;
    private float anticipation;

    internal static Sprite SwingFrame(int i)
    {
        if (swingFrames[i]) return swingFrames[i];
        if (!swingSheet) swingSheet = Load("PhoenixSwing");
        bool pose = i>=60;
        var rect = new Rect(i%4*128, swingSheet.height-80*(1+i/4)+(pose?36:0),
            pose?69:128,pose?44:80);
        var pivot = pose ? Vector2.one*.5f : new Vector2(i<50 ? 8f/128 : .5f,12f/80);
        return swingFrames[i] = Slice(swingSheet,rect,pivot);
    }

    internal void Prepare()
    {
        anticipation = Time.time;
        wingLife = 0;
    }

    private void RestorePose()
    {
        if (previousPose && warrior && warrior.sprite == tintedPose) warrior.sprite = previousPose;
        previousPose = null;
    }

    // Keep Animator and the combat hit markers on their original sprite track.
    private void Update() => RestorePose();

    private void SwordPose(Sprite src)
    {
        gathering.enabled = false;
        if (!src || !hero.anim.GetBool("basicAttack")) return;
        int index = src.name switch
        {
            "Warrior_Sheet-Effect_19" => 60, "Warrior_Sheet-Effect_20" => 61,
            "Warrior_Sheet-Effect_21" => 62, "Warrior_Sheet-Effect_23" => 63,
            "Warrior_Sheet-Effect_24" => 64, "Warrior_Sheet-Effect_25" => 65,
            "Warrior_Sheet-Effect_79" => 66, "Warrior_Sheet-Effect_80" => 67,
            "Warrior_Sheet-Effect_81" => 68, "Warrior_Sheet-Effect_82" => 69,
            "Warrior_Sheet-Effect_83" => 70, _ => -1
        };
        if (index>=0)
        {
            previousPose = src;
            warrior.sprite = tintedPose = Rank > 0 ? Blade(Rank, index - 60) : SwingFrame(index);
        }
        if (src.name is "Warrior_Sheet-Effect_77" or "Warrior_Sheet-Effect_78")
        {
            gathering.enabled = true;
            gathering.sprite = SwingFrame(50+Mathf.Clamp((int)((Time.time-anticipation)*20),0,9));
            gathering.transform.position = new Vector3(body.bounds.center.x,body.bounds.min.y,0);
        }
    }

    internal static Sprite Icon
    {
        get
        {
            if (!icon) Frame(2);
            return icon;
        }
    }

    internal void Initialize(Player player, Entity_Health health)
    {
        hero = player;
        hp = health;
        body = GetComponent<Collider2D>();
        warrior = hero.anim.GetComponent<SpriteRenderer>();
        Unlocked = hero.Evolution.Rank(EvolutionSkill.Phoenix) > 0;
    }

    internal void Equip() => Unlocked = true;

    internal void Unlock()
    {
        if (Unlocked) return;
        Equip();
        GameAudio.Play("PhoenixRise");
        StartCoroutine(Announce());
    }

    private IEnumerator Announce()
    {
        var canvas = new GameObject("Phoenix learned", typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 65;
        var panel = PlayerStatusPanel.Box(canvas.transform,0,0,430,60,new Color(.09f,.04f,.09f,.93f));
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(.5f,.78f);
        panel.rectTransform.pivot = Vector2.one*.5f;
        panel.rectTransform.anchoredPosition = Vector2.zero;
        panel.rectTransform.localScale = Vector3.one * Mathf.Min(Screen.width/520f,Screen.height/600f);
        var badge = PlayerStatusPanel.Box(panel.transform,16,8,44,44,Color.white);
        badge.sprite = Icon;
        notice = new GameObject("Reward",typeof(Text)).GetComponent<Text>();
        notice.transform.SetParent(panel.transform,false);
        notice.rectTransform.sizeDelta = new Vector2(360,60);
        notice.rectTransform.anchoredPosition = new Vector2(26,0);
        notice.font = Resources.Load<Font>("BeVietnamPro-Bold");
        notice.fontSize = 18;
        notice.alignment = TextAnchor.MiddleCenter;
        notice.color = new Color32(255,213,121,255);
        notice.text = "Đã học Phượng Hoàng Hóa\nW → U   ·   Xem sổ tay O";
        yield return new WaitForSeconds(4);
        Destroy(canvas.gameObject);
    }

    private static SpriteRenderer Layer(string name, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.sortingLayerName = "Player";
        r.sortingOrder = order;
        return r;
    }

    internal void Toggle()
    {
        if (!Unlocked || !hero.CanCast || hp.IsDead) return;
        if (Active) { End(); return; }
        if (hero.Mana < 1) { hero.TrySpendMana(1); return; }
        Active = true;
        hp.SetEmpowered(true);
        if (!aura)
        {
            aura = Layer("Phoenix aura", warrior.sortingOrder-1);
            aura.transform.SetParent(warrior.transform,false);
            aura.sortingLayerID = warrior.sortingLayerID;
            gathering = Layer("Phoenix charge",11);
            gathering.transform.SetParent(transform,false);
            wings = Layer("Phoenix wings", warrior.sortingOrder-2);
            wings.sortingLayerID = warrior.sortingLayerID;
            flare = Layer("Phoenix flare", warrior.sortingOrder-3);
            flare.sortingLayerID = warrior.sortingLayerID;
            flare.transform.SetParent(transform, false);
        }
        GameAudio.Play(Rank switch
        {
            1 => "PhoenixSpark", 2 => "PhoenixPlume", 3 => "PhoenixDawn", _ => "PhoenixRise"
        });
        Flare(false,0,.68f);
    }

    public void End()
    {
        if (!Active) return;
        Active = false;
        if (hp) hp.SetEmpowered(false);
        RestorePose();
        if (aura) aura.enabled = false;
        if (wings) wings.enabled = false;
        if (flare) flare.enabled = false;
        if (gathering) gathering.enabled = false;
        wingLife = 0;
    }

    public void ResetForm()
    {
        End();
        StopAllCoroutines();
        if (notice) Destroy(notice.transform.root.gameObject);
        foreach (var shot in shots) if (shot) Destroy(shot.gameObject);
        shots.Clear();
    }

    private void OnDestroy()
    {
        if (wings) Destroy(wings.gameObject);
    }

    internal void Flare(bool airborneDash, int direction=0, float seconds=.38f)
    {
        if (!Active) return;
        dash = airborneDash ? direction : 0;
        wingStart = Time.time;
        wingLife = airborneDash ? hero.dashDuration : seconds;
        if (seconds < .5f) GameAudio.Play("PhoenixFlap",.55f,airborneDash ? 1.25f : 1);
    }

    private void LateUpdate()
    {
        if (!Active) return;
        float t = wingLife > 0 ? (Time.time-wingStart)/wingLife : 1;
        var src = warrior.sprite;
        int raisedPose = -1;
        if (src && t<1 && wingLife>.5f && hero.CanCast && hero.moveInput.x==0)
        {
            previousPose = src;
            float lift = Mathf.Min(t,1-t);
            raisedPose = lift<.07f ? 71 : lift<.15f ? 72 : 73;
            warrior.sprite = tintedPose = SwingFrame(raisedPose);
        }
        aura.enabled = warrior.enabled && src && src.name.StartsWith("Warrior_Sheet-Effect_");
        if (aura.enabled)
        {
            if (!outline) outline = Load("PhoenixAura");
            var key = raisedPose>=0 ? tintedPose : src;
            if (!outlines.TryGetValue(key,out var sprite) || !sprite)
            {
                var rect = src.rect;
                if (raisedPose>=0)
                {
                    // Lift frames 71..73 correspond to warrior cells 16, 15 and 14.
                    rect.x = (75-raisedPose)*69;
                    rect.y = outline.height-132;
                }
                outlines[key] = sprite = Slice(outline,rect,src.pivot/src.rect.size,src.pixelsPerUnit);
            }
            aura.sprite = sprite;
            aura.flipX = warrior.flipX;
            aura.color = hero.Evolution.Rank(EvolutionSkill.Phoenix) >= 1
                ? new Color(1,.84f,.54f,.9f+.1f*Mathf.Sin(Time.time*12))
                : new Color(1,1,1,.87f+.12f*Mathf.Sin(Time.time*9));
        }
        SwordPose(src);
        float elapsed = Time.time - wingStart;
        flare.enabled = Rank > 0 && wingLife > .5f && elapsed < .84f;
        if (flare.enabled)
        {
            flare.sprite = Flame(Rank, Mathf.Min(20, (int)(elapsed * 25)));
            flare.transform.position = new Vector3(body.bounds.center.x, body.bounds.min.y, 0);
        }
        wings.enabled = t<1;
        if (!wings.enabled) return;
        // Match the back in the 69x44 raised poses. Keep the airborne dash pivot.
        if (raisedPose >= 0)
        {
            float x = (raisedPose == 71 ? 25 : 26) - 34.5f;
            wings.transform.position = warrior.transform.TransformPoint(
                new Vector3(warrior.flipX ? -x : x, 22-29, 0) / 16f);
        }
        else wings.transform.position = body.bounds.center - Vector3.up * (dash != 0 ? .22f : .10f);
        float spread = Mathf.SmoothStep(0,1,Mathf.Min(t*3.2f,(1-t)*3));
        wings.sprite = Frame(dash!=0 ? 9 : spread<.16f ? 0 : spread<.53f ? 1 : 2);
        wings.flipX = dash<0;
        float span = dash!=0 ? .84f : wingLife>.5f ? 1 : .78f;
        float size = dash!=0 ? .3f+.7f*spread : (.28f+.72f*spread) * (wings.sprite == sprites[0] ? 2.4f : wings.sprite == sprites[1] ? 1.45f : 1);
        wings.transform.localScale = new Vector3(size, (.58f+.42f*spread)*(1+.055f*Mathf.Sin(9*t)),1)*span;
        wings.color = new Color(1,1,1,Mathf.Clamp01((1-t)*4));
    }

    internal void Fire(int swing, float damage)
    {
        bool heavy = swing == 3;
        var r = Layer("Phoenix wave",12);
        shots.Add(r);
        GameAudio.Play("PhoenixWave",heavy ? .85f : .54f,heavy ? .72f : 1);
        StartCoroutine(Fly(r,hero.facingDir,swing,damage,Rank));
    }

    private IEnumerator Fly(SpriteRenderer r, int facing, int swing, float damage, int rank)
    {
        bool heavy = swing == 3;
        Vector2 start = body.bounds.center;
        Vector2 dir = Vector2.right * facing;
        var camera = Camera.main;
        float range = heavy && camera ? camera.orthographicSize * 2 * camera.aspect : 5f;
        var terrain = new SkillTerrain(hero.whatIsGround);
        float limit = terrain.Reach(start,dir,range+.01f);
        bool wall = limit <= range;
        limit = Mathf.Min(range,limit);
        // The first 38 pixels are the sword arc. Sweep it too, including point-blank hits.
        const float arc = 38f/16;
        const float launch = 105f/16;
        float age = 0;
        float travel = 0;
        int mask = LayerMask.GetMask("Enemy");
        var touched = new HashSet<Enemy_Health>();
        r.flipX = facing<0;
        bool impact = false;
        do
        {
            float reach = heavy
                ? Mathf.Lerp(arc,launch,age/.45f) + Mathf.Max(0,age-.45f)*24
                : Mathf.Lerp(arc,5,age/.35f);
            float step = Mathf.Min(limit,reach)-travel;
            Vector2 from = start+dir*travel;
            foreach (var hit in Physics2D.BoxCastAll(from,new Vector2(.08f,1.7f),0,dir,step,mask))
            {
                var enemy = hit.collider.GetComponentInParent<Enemy_Health>();
                if (!enemy || enemy.IsDead || !touched.Add(enemy)) continue;
                if (heavy) { step = hit.distance; impact = true; break; }
                enemy.TakeDamage(damage*.7f,hero.transform);
            }
            travel += step;
            int frame = Mathf.FloorToInt(age*40+.001f);
            if (rank > 0)
            {
                // Pin the front of the actual sword mask to the swept damage position.
                float edge = swing == 1 ? 59 : swing == 2 ? 55 : 69;
                r.sprite = Blade(rank, 11 + (swing - 1) * 8 + frame % 8);
                r.transform.position = start + dir * (travel - (edge - 34.5f) / 16f) + Vector2.up * .34f;
                r.color = new Color(1, 1, 1, heavy ? 1 : Mathf.SmoothStep(1, 0, (age - .1f) / .25f));
            }
            else
            {
                int pose = !heavy ? Mathf.Min(frame,14) : frame<19 ? 15+frame : 34+(frame-19)%16;
                r.sprite = SwingFrame(pose);
                float advance = heavy ? Mathf.Max(0,travel-launch) : 0;
                r.transform.position = start - Vector2.up*.97f + dir*advance;
            }
            if (impact || travel>=limit) break;
            yield return null;
            age += Time.deltaTime;
        } while (true);
        if (rank > 0) r.enabled = false;
        if (heavy && (impact || wall))
            yield return Detonate(r,start+dir*travel,dir,damage,terrain);
        else
        {
            for (float t=0;t<.1f;t+=Time.deltaTime)
            {
                r.color = new Color(1,1,1,1-10*t);
                yield return null;
            }
        }
        shots.Remove(r);
        Destroy(r.gameObject);
    }

    private IEnumerator Detonate(SpriteRenderer r,Vector2 point,Vector2 dir,float damage,SkillTerrain terrain)
    {
        int rank = hero.Evolution.Rank(EvolutionSkill.Phoenix);
        float radius = 2.25f * (rank >= 2 ? 1.25f : 1);
        RaycastHit2D floor = default;
        foreach (var hit in Physics2D.RaycastAll(point-dir*.1f,Vector2.down,8,hero.whatIsGround))
        {
            if (hit.collider.isTrigger || hit.normal.y < .5f || hit.fraction <= 0) continue;
            floor = hit;
            break;
        }
        Vector2 site = floor ? floor.point : point-Vector2.up;
        var field = Layer("Phoenix fire",8);
        shots.Add(field);
        field.transform.position = site;
        if (rank > 0 && floor) field.sortingOrder = 1;
        field.enabled = floor;
        r.transform.position = floor && floor.distance < 2 ? site : point-Vector2.up;
        r.transform.localScale = Vector3.one;
        GameAudio.Play("PhoenixBlast",.88f);
        hero.ZenithImpact(true,(int)dir.x);
        var next = new Dictionary<Enemy_Health,float>();
        var seen = new HashSet<Enemy_Health>();
        var contacts = new List<Collider2D>();
        int mask = LayerMask.GetMask("Enemy");
        var filter = new ContactFilter2D();
        filter.SetLayerMask(mask);
        filter.useTriggers = true;
        bool blast = true;
        for(float t=0;t<3;t+=Time.deltaTime)
        {
            r.enabled = t<.4f && (rank == 0 || !floor);
            if (r.enabled)
            {
                int phase = t<.1f ? 0 : t<.25f ? 1 : 2;
                r.sprite = Frame(6+phase);
                float scale = t<.14f ? Mathf.SmoothStep(.32f,1.05f,t/.14f) : Mathf.SmoothStep(1.05f,.81f,(t-.14f)/.26f);
                r.transform.localScale = new Vector3(scale,scale,1);
                r.color = new Color(1,1,1,Mathf.Clamp01((.4f-t)*8));
            }
            if (rank > 0) field.sprite = Flame(rank, 21 + Mathf.Min(74, (int)(t*25)));
            else
            {
                field.sprite = Frame(11+(int)(t*20)%13);
                field.color = new Color(1,1,1,Mathf.Clamp01((3-t)*3));
            }
            if (blast || (floor && Time.deltaTime > 0))
            {
                seen.Clear();
                var center = blast ? point : site+Vector2.up*.32f;
                var size = new Vector2(radius*2, blast ? 4 : .72f);
                Physics2D.OverlapBox(center,size,0,filter,contacts);
                foreach (var col in contacts)
                {
                    var enemy = col.GetComponentInParent<Enemy_Health>();
                    if (!enemy || enemy.IsDead || !seen.Add(enemy)) continue;
                    if (next.TryGetValue(enemy,out float tick) && t<tick) continue;
                    Vector2 origin = center-dir*.1f;
                    Vector2 ray = col.ClosestPoint(origin)-origin;
                    if (ray.magnitude>.1f && terrain.Reach(origin,ray.normalized,ray.magnitude)<ray.magnitude) continue;
                    next[enemy] = t+.5f;
                    if (blast) enemy.TakeDamage(damage*2.15f,hero.transform);
                    else if (enemy.Ember(damage*.43f,hero)) hero.CombatFx.Flash(col.bounds.center,0);
                }
            }
            blast = false;
            yield return null;
        }
        if (rank == 3 && floor && !hp.IsDead)
        {
            GameAudio.Play("PhoenixRebirth",.82f);
            hero.CombatFx.EvolutionBurst(EvolutionSkill.Phoenix,site + Vector2.up*.55f,radius,damage*1.25f);
            field.sortingOrder = 8;
            yield return Rebirth(field);
        }
        shots.Remove(field);
        Destroy(field.gameObject);
    }
}
