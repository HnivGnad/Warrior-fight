using UnityEngine;
using UnityEngine.UI;

public class UI_MinHealthBar : MonoBehaviour
{
    private Entity entity;
    private Slider slider;
    private Graphic fill;
    private Player hero;
    private ResourceMeter mana, stamina;
    private HealthFeedback healthFx;

    private sealed class HealthFeedback
    {
        private const float LowHealth = .25f;
        private readonly RectTransform group, heart, lost;
        private readonly RectTransform[] crosses = new RectTransform[3];
        private readonly Graphic fill, trail;
        private readonly Vector2 rest;
        private readonly Vector3 heartScale;
        private float previous, damageAt = -1, healAt = -1, lostFrom, gain;
        private Color baseTint;

        public HealthFeedback(RectTransform group, Graphic fill, float hp)
        {
            this.group = group;
            this.fill = fill;
            rest = group.anchoredPosition;
            heart = (RectTransform)group.Find("HealthIcon");
            heartScale = heart.localScale;
            previous = hp;
            baseTint = fill.color;
            // Match the existing sliced HP sprite, including its frame insets.
            trail = Instantiate(fill, fill.transform.parent, false);
            trail.name = "Recent damage";
            trail.raycastTarget = false;
            lost = trail.rectTransform;
            lost.SetSiblingIndex(fill.transform.GetSiblingIndex());
            trail.enabled = false;
            for (int i = 0; i < crosses.Length; i++)
            {
                var tint = i == 1 ? new Color32(91, 255, 146, 255) : new Color32(195, 255, 213, 255);
                var cross = Block(group, "Heal spark", 0, 0, 6, 2, tint);
                Block(cross, "Stem", 2, -2, 2, 6, tint);
                cross.gameObject.SetActive(false);
                crosses[i] = cross;
            }
        }

        public void Change(float hp, Color tint)
        {
            baseTint = tint;
            if (hp < previous)
            {
                lostFrom = trail.enabled ? Mathf.Max(previous, lost.anchorMax.x) : previous;
                damageAt = Time.time;
                healAt = -1;
            }
            else if (hp > previous && previous > 0)
            {
                float amount = hp - previous;
                // Passive regeneration gets just one spark, without masking an incoming hit.
                if (amount >= .03f || (Time.time - damageAt > .55f && Time.time - healAt > .55f))
                {
                    gain = amount;
                    healAt = Time.time;
                }
            }
            else if (previous == 0) damageAt = healAt = -1;
            previous = hp;
        }

        public void Tick()
        {
            float hit = Time.time - damageAt;
            float heal = Time.time - healAt;
            float fade = Mathf.SmoothStep(0, 1, (hit - .13f) / .4f);
            trail.enabled = fade < 1 && lostFrom > previous;
            if (trail.enabled)
            {
                lost.anchorMax = new Vector2(Mathf.Lerp(lostFrom, previous, fade), 1);
                trail.color = Color.Lerp(new Color32(255, 226, 167, 255),
                    new Color32(214, 45, 63, 255), Mathf.Clamp01(hit * 5));
            }
            float jolt = Mathf.Clamp01(1 - hit / .21f);
            group.anchoredPosition = rest + Vector2.right * (3 * Mathf.Round(2 * jolt * Mathf.Cos(hit * 82)));

            float beat = 0;
            if (previous > 0 && previous <= LowHealth)
            {
                float phase = Mathf.Repeat(Time.time, .93f);
                beat = Mathf.Max(0, Mathf.Max(1 - Mathf.Abs(phase - .12f) * 9,
                    .65f - Mathf.Abs(phase - .32f) * 7));
            }
            heart.localScale = heartScale * (1 + .16f * beat);
            Color tint = Color.Lerp(baseTint, new Color32(255, 135, 107, 255), beat * .7f);
            float glow = Mathf.Clamp01(1 - heal / .45f) * Mathf.Min(.82f, gain * 5);
            tint = Color.Lerp(tint, new Color32(152, 255, 187, 255), glow);
            fill.color = Color.Lerp(tint, Color.white, jolt * jolt);

            for (int i = 0; i < crosses.Length; i++)
            {
                float t = (heal - i * .075f) / .44f;
                bool visible = t >= 0 && t < 1 && (i == 0 || gain >= .03f);
                crosses[i].gameObject.SetActive(visible);
                if (!visible) continue;
                float x = Mathf.Clamp(previous * group.rect.width, 70, group.rect.width - 6);
                crosses[i].anchoredPosition = new Vector2(Mathf.Round(x) - 4 - 12 * i,
                    -3 + 2 * Mathf.Round(6 * t) + (i % 2) * 4);
            }
        }
    }

    // Only bars in a pulled group need lanes. Work in world units because
    // different enemy prefabs use different canvas scales and pivot heights.
    private static readonly System.Collections.Generic.List<Vector3> groupedBars = new();
    private static int layoutFrame;
    private float groupedUntil = -1;
    private Vector3 restingPosition;
    private bool shifted;

    public void MarkGrouped() => groupedUntil = Time.time + .08f;

    private void LayoutGroup()
    {
        if (shifted) transform.localPosition = restingPosition;
        shifted = false;
        if (Time.time > groupedUntil) return;
        if (layoutFrame != Time.frameCount)
        {
            layoutFrame = Time.frameCount;
            groupedBars.Clear();
        }
        Vector3 position = transform.position;
        for (int i = 0; i < groupedBars.Count; i++)
        {
            Vector3 other = groupedBars[i];
            if (Mathf.Abs(position.x - other.x) >= 1.32f || Mathf.Abs(position.y - other.y) >= .23f)
                continue;
            position.y = other.y + .25f;
            shifted = true;
            i = -1;
        }
        if (shifted) transform.position = position;
        groupedBars.Add(position);
    }

    private void LateUpdate()
    {
        if (!hero)
        {
            if (shifted || groupedUntil >= Time.time) LayoutGroup();
            return;
        }
        healthFx.Tick();
        mana.Tick(hero.Mana);
        stamina.Tick(hero.Stamina);
    }

    private void WarnMana(int cost) => mana.Warn(cost);
    private void WarnStamina(int cost) => stamina.Warn(cost);

    private sealed class ResourceMeter
    {
        private const float Width = 234;
        private readonly RectTransform frame, bar, trail, tip, marker, glint;
        private readonly RectTransform[] sparks = new RectTransform[3];
        private readonly Image track, face, afterglow;
        private readonly Vector2 origin;
        private readonly Color normal, dark, light;
        private static readonly Color Alert = new Color32(255, 74, 68, 255);
        private float previous = Player.Capacity;
        private float spentAt = -1, failedAt = -1, filledAt = -1, oldWidth;

        public ResourceMeter(RectTransform frame, RectTransform trackRect, RectTransform bar)
        {
            this.frame = frame;
            this.bar = bar;
            origin = frame.anchoredPosition;
            track = trackRect.GetComponent<Image>();
            face = bar.GetComponent<Image>();
            normal = face.color;
            dark = track.color;
            light = Color.Lerp(normal, Color.white, .65f);
            trail = Block(trackRect, "Spent", 0, 0, 0, 12, light);
            afterglow = trail.GetComponent<Image>();
            glint = Block(trackRect, "Recovery shine", 0, 0, 12, 3, light);
            Block(glint, "Step", 3, 3, 9, 3, light);
            Block(glint, "Step", 6, 6, 6, 3, light);
            tip = Block(trackRect, "Leading edge", 0, 0, 3, 12, Color.white);
            marker = Block(trackRect, "Required", 0, -3, 3, 18, new Color32(255, 229, 186, 255));
            for (int i = 0; i < sparks.Length; i++)
                sparks[i] = Block(trackRect, "Glimmer", 0, 0, 3, 3, i == 0 ? Color.white : light);
            Tick(previous);
        }

        private static float Pixels(float value) => 3 * Mathf.Round(value / Player.Capacity * (Width / 3));

        public void Warn(int cost)
        {
            failedAt = Time.time;
            marker.anchoredPosition = new Vector2(Pixels(cost) - 3, 3);
        }

        public void Tick(float value)
        {
            float now = Time.time;
            bool rising = value > previous;
            if (value < previous)
            {
                spentAt = now;
                oldWidth = Pixels(previous);
                failedAt = filledAt = -1;
            }
            if (rising && value >= Player.Capacity)
            {
                filledAt = now;
                failedAt = spentAt = -1;
            }
            previous = value;
            float width = Pixels(value);
            bar.anchorMax = new Vector2(width / Width, 1);
            float spend = Mathf.Clamp01((now - spentAt) / .36f);
            float warning = Mathf.Clamp01((now - failedAt) / .42f);
            float full = Mathf.Clamp01((now - filledAt) / .32f);
            bool denied = warning < 1;
            float pulse = denied ? Mathf.Abs(Mathf.Cos(warning * Mathf.PI * 2)) * (1 - warning) : 0;
            float shake = denied ? Mathf.Round(Mathf.Cos(warning * Mathf.PI * 6) * (1 - warning) * 2) : 0;
            frame.anchoredPosition = origin + Vector2.right * (shake * 3);
            track.color = Color.Lerp(dark, Alert, pulse * .85f);
            marker.gameObject.SetActive(denied);
            face.color = denied ? Color.Lerp(normal, Alert, .65f + pulse * .35f)
                : Color.Lerp(normal, light, Mathf.Max(1 - full, .45f - spend));

            // Keep the spent portion behind the moving edge for a few frames.
            float length = Mathf.Max(0, oldWidth - width);
            length = 3 * Mathf.Round(length * (1 - spend * spend) / 3);
            trail.gameObject.SetActive(length > 0 && !denied);
            trail.anchoredPosition = new Vector2(width, 0);
            trail.sizeDelta = new Vector2(length, 12);
            afterglow.color = Color.Lerp(light, normal, spend);
            bool recharge = rising && !denied && spend >= 1;
            glint.gameObject.SetActive(recharge && width >= 15);
            glint.anchoredPosition = new Vector2(width - 15, 0);
            tip.gameObject.SetActive(width >= 3 && !denied && (rising || spend < 1 || full < 1));
            tip.anchoredPosition = new Vector2(width - 3, 0);
            for (int i = 0; i < sparks.Length; i++)
            {
                float t = Mathf.Repeat(now * 1.8f + i / 3f, 1);
                bool visible = recharge && width >= 12 && t < .72f;
                sparks[i].gameObject.SetActive(visible);
                if (!visible) continue;
                float x = width - 3 * (1 + i + Mathf.Round(t));
                sparks[i].anchoredPosition = new Vector2(x, 3 * Mathf.Round(6 * t) - 3);
            }
        }
    }

    private static RectTransform Block(Transform parent, string name, float x, float y,
        float width, float height, Color color)
    {
        var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static ResourceMeter Meter(Transform parent, string name, float y, Color color,
        Color shade, string[] glyph)
    {
        var frame = Block(parent, name, 60, y, 240, 18, Color.black);
        Block(frame, "Edge", -3, 3, 246, 12, Color.black);
        var track = Block(frame, "Track", 3, 3, 234, 12, new Color32(32, 34, 53, 255));
        var bar = Block(track, "Fill", 0, 0, 0, 0, color);
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = Vector2.one;
        var shadow = Block(bar, "Shade", 0, 9, 0, 3, shade);
        shadow.anchorMax = Vector2.one;
        // Each run of identical pixels forms one UI rectangle.
        for (int row = 0; row < glyph.Length; row++)
        {
            string line = glyph[row];
            for (int x = 0; x < line.Length;)
            {
                int start = x++;
                char pixel = line[start];
                while (x < line.Length && line[x] == pixel) x++;
                if (pixel == '.') continue;
                Color tint = pixel == '#' ? Color.black : pixel == '+' ? Color.white :
                    pixel == '-' ? shade : color;
                Block(frame, "Pixel", -27 + start * 3, -6 + row * 3, (x - start) * 3, 3, tint);
            }
        }
        return new ResourceMeter(frame, track, bar);
    }

    private void UpdatePlayerColor(float value)
    {
        float hp = slider.normalizedValue;
        Color32 healthy = new Color32(57, 224, 95, 255);
        Color32 warning = new Color32(255, 190, 38, 255);
        Color32 critical = new Color32(255, 52, 61, 255);
        fill.color = hp > .5f
            ? Color.Lerp(warning, healthy, Mathf.InverseLerp(.5f, 1f, hp))
            : Color.Lerp(critical, warning, Mathf.InverseLerp(.2f, .5f, hp));
        healthFx?.Change(hp, fill.color);
    }

    private void OnDestroy()
    {
        if (hero)
        {
            hero.InsufficientMana -= WarnMana;
            hero.InsufficientStamina -= WarnStamina;
        }
        if (slider != null)
            slider.onValueChanged.RemoveListener(UpdatePlayerColor);
    }

    private void Awake()
    {
        entity = GetComponentInParent<Entity>();
    }

    private void OnEnable()
    {
        if (entity != null && !(entity is Player))
            entity.OnFlipped += HandleFlip;
    }

    private void OnDisable()
    {
        if (entity != null && !(entity is Player))
            entity.OnFlipped -= HandleFlip;
    }

    private void HandleFlip() => transform.rotation = Quaternion.identity;

    private void Start()
    {
        // Entity_Health finds the slider under the player during Awake.
        slider = GetComponentInChildren<Slider>();
        fill = slider.fillRect.GetComponent<Graphic>();
        if (!(entity is Player))
        {
            restingPosition = transform.localPosition;
            var icon = transform.Find("HealthIcon");
            if (icon != null)
                icon.gameObject.SetActive(false);
            fill.color = new Color32(236, 62, 105, 255);
            return;
        }

        slider.onValueChanged.AddListener(UpdatePlayerColor);
        UpdatePlayerColor(slider.value);

        var canvas = GetComponent<Canvas>();
        var scaler = GetComponent<CanvasScaler>();

        slider.interactable = false;
        GetComponent<GraphicRaycaster>().enabled = false;

        // Preserve the original frame, fill and heart geometry before resizing the canvas.
        var group = new GameObject("Player Health", typeof(RectTransform)).GetComponent<RectTransform>();
        group.SetParent(transform, false);
        group.sizeDelta = ((RectTransform)slider.transform).rect.size;
        while (transform.childCount > 1)
        {
            var part = (RectTransform)transform.GetChild(0);
            var size = part.rect.size;
            var position = part.localPosition;
            part.SetParent(group, false);
            part.anchorMin = part.anchorMax = new Vector2(.5f, .5f);
            part.sizeDelta = size;
            part.localPosition = position;
        }

        transform.SetParent(null, false);
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;

        group.anchorMin = group.anchorMax = new Vector2(0, 1);
        group.anchoredPosition = new Vector2(180, -44);
        group.localScale = Vector3.one * 1.5f;

        hero = (Player)entity;
        healthFx = new HealthFeedback(group, fill, slider.normalizedValue);
        mana = Meter(transform, "Mana", 72, new Color32(62, 170, 255, 255),
            new Color32(34, 92, 202, 255), new[] {
                "....#....", "...#o#...", "..#oo-#..", "..#oo-#..", ".#+ooo-#.",
                "#o+oooo-#", "#oooooo-#", "#-oooo--#", ".#-----#.", "..#####.."
            });
        stamina = Meter(transform, "Stamina", 105, new Color32(255, 210, 63, 255),
            new Color32(220, 129, 29, 255), new[] {
                "....#####", "...#++o#.", "..#ooo#..", ".#ooo####", "#oooooo#.",
                "###ooo#..", "..#oo#...", ".#oo#....", ".#-#.....", ".##......"
            });
        hero.InsufficientMana += WarnMana;
        hero.InsufficientStamina += WarnStamina;
    }
}