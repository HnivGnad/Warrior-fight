using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Player), typeof(Player_Combat))]
public class BloodSlash : MonoBehaviour
{
    internal const string SaveKey = "WarriorFight.BloodSlash.Unlocked";
    public const int ManaCost = 30;
    private const float Speed = 15;
    private const int MaxTargets = 3;

    [SerializeField] private CinemachineCamera followCamera;
    [SerializeField] private GameObject unlockBanner;
    [SerializeField] private GameObject hotbar;
    [SerializeField] private Image cooldownMask;
    [SerializeField] private Text cooldownText;
    [SerializeField] private Sprite essence;
    [SerializeField] private Sprite impact;
    [SerializeField] private RuntimeAnimatorController waveAnimation;
    [SerializeField] private Sprite charge;

    private Player player;
    private Player_Combat combat;
    private Entity_Health health;
    private SpriteRenderer charging;
    public bool Unlocked { get; private set; }
    public bool IsCasting { get; private set; }

    private Image phoenixIcon;
    private Image counterIcon, eclipseIcon, eclipseGlow;
    private WardensGrasp grasp;
    private UndertowAnchor anchor;
    private int layout = -1;

    private void Awake()
    {
        // The counter is always available, independent of the three books.
        hotbar.transform.Find("Key").gameObject.SetActive(false);
        var counter = Instantiate(hotbar, hotbar.transform.parent, false);
        counter.name = "Counter - Q";
        counterIcon = counter.GetComponent<Image>();
        counterIcon.sprite = Resources.Load<Sprite>("CounterSword");
        counterIcon.preserveAspect = true;
        counter.transform.Find("Cooldown").gameObject.SetActive(false);
        counter.SetActive(true);

        cooldownText.text = "";
        hotbar.name = "Blood Slash - U";
        grasp = GetComponent<WardensGrasp>();
        anchor = GetComponent<UndertowAnchor>();
    }

    private void LateUpdate()
    {
        if (phoenixIcon) phoenixIcon.color = player.Empowered ? new Color(1f,.84f,.55f) : Color.white;
        int visible = (player.Phoenix.Unlocked ? 32 : 0) | (Unlocked ? 1 : 0) | (grasp && grasp.Unlocked ? 2 : 0) | (anchor && anchor.Unlocked ? 4 : 0) | (player.Solar.Tier << 3);
        if (layout == visible)
        {
            if (eclipseIcon && eclipseIcon.gameObject.activeSelf) UpdateEclipseIcon();
            return;
        }
        layout = visible;
        var slot = counterIcon.rectTransform.anchoredPosition;
        var step = Vector2.right * 86;
        if (Unlocked) ((RectTransform)hotbar.transform).anchoredPosition = slot += step;
        if (grasp && grasp.Unlocked) ((RectTransform)grasp.hotbar.transform).anchoredPosition = slot += step;
        if (anchor && anchor.Unlocked) anchor.Icon.anchoredPosition = slot += step;
        if (player.Phoenix.Unlocked)
        {
            if (!phoenixIcon)
            {
                phoenixIcon = Instantiate(counterIcon, counterIcon.transform.parent, false);
                phoenixIcon.name = "Phượng Hoàng Hóa";
                phoenixIcon.sprite = PhoenixMantle.Icon;
                phoenixIcon.raycastTarget = false;
            }
            phoenixIcon.rectTransform.anchoredPosition = slot + step * (player.Solar.Unlocked ? 2 : 1);
        }
        if (Unlocked) ShowRank(hotbar.transform, EvolutionSkill.Blood);
        if (grasp && grasp.Unlocked) ShowRank(grasp.hotbar.transform, EvolutionSkill.Grasp);
        if (anchor && anchor.Unlocked) ShowRank(anchor.Icon, EvolutionSkill.Anchor);
        if (phoenixIcon) ShowRank(phoenixIcon.transform, EvolutionSkill.Phoenix);
        if (!player.Solar.Unlocked)
        {
            if (eclipseIcon) eclipseIcon.gameObject.SetActive(false);
            return;
        }
        if (!eclipseIcon)
        {
            eclipseIcon = Instantiate(counterIcon, counterIcon.transform.parent, false);
            eclipseIcon.name = "Nhật Thực";
            eclipseIcon.sprite = player.Solar.Art.HotbarIcon();
            eclipseIcon.raycastTarget = false;
            eclipseGlow = new GameObject("Solar glow", typeof(Image)).GetComponent<Image>();
            eclipseGlow.transform.SetParent(eclipseIcon.transform, false);
            eclipseGlow.raycastTarget = false;
            eclipseGlow.sprite = player.Solar.Art.IconHalo();
            float ratio = eclipseGlow.sprite.rect.width / eclipseIcon.sprite.rect.width;
            var size = eclipseIcon.rectTransform.rect.size;
            eclipseGlow.rectTransform.sizeDelta = Vector2.one * (Mathf.Min(size.x, size.y) * ratio);
        }
        eclipseIcon.rectTransform.anchoredPosition = slot + step;
        ShowRank(eclipseIcon.transform, EvolutionSkill.Eclipse);
        eclipseIcon.gameObject.SetActive(true);
        UpdateEclipseIcon();
    }

    internal void RefreshRanks() => layout = -1;

    private void ShowRank(Transform icon, EvolutionSkill skill)
    {
        int rank = player.Evolution.Rank(skill);
        if (rank == 0) return;
        for (int i = 0; i < 3; i++)
        {
            var pip = icon.Find("Shard " + i);
            if (!pip)
            {
                pip = new GameObject("Shard " + i, typeof(Image)).transform;
                pip.SetParent(icon, false);
                var rect = (RectTransform)pip;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.sizeDelta = new Vector2(12, 4);
                rect.anchoredPosition = new Vector2((i - 1) * 15, 3);
                pip.GetComponent<Image>().raycastTarget = false;
            }
            pip.GetComponent<Image>().color = i < rank
                ? PlayerStatusPanel.SkillColor(skill) : new Color32(60, 38, 50, 255);
        }
    }

    private void UpdateEclipseIcon()
    {
        bool ready = player.Solar.Unlocked && player.Mana >= player.Solar.ManaCost;
        eclipseIcon.color = ready ? Color.white : new Color32(144, 142, 158, 255);
        eclipseGlow.enabled = ready;
        if (!ready) return;
        float pulse = .47f + .18f * Mathf.Sin(Time.time * 3.4f);
        eclipseGlow.color = new Color(1, 1, 1, pulse);
    }

    private void Start()
    {
        player = GetComponent<Player>();
        combat = GetComponent<Player_Combat>();
        health = GetComponent<Entity_Health>();
        unlockBanner.transform.Find("Controls").GetComponent<Text>().text = "Xem cách dùng trong bảng trạng thái";
        if (player.Evolution.Rank(EvolutionSkill.Blood) > 0)
            Equip();
    }

    internal void Equip()
    {
        Unlocked = true;
        hotbar.SetActive(true);
    }

    public IEnumerator Unlock(Vector3 position)
    {
        if (Unlocked) yield break;
        Equip();
        float zoom = followCamera.Lens.OrthographicSize;
        var orb = Effect("Captain's essence", essence, position + Vector3.down);
        Vector3 start = orb.transform.position;
        for (float elapsed = 0; elapsed < 1.5f; elapsed += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0, 1, (elapsed - .4f) / 1.1f);
            orb.transform.position = Vector3.Lerp(start, transform.position, progress)
                + Vector3.up * Mathf.Sin(progress * Mathf.PI) * 2;
            orb.transform.localScale = Vector3.one * (.5f + .4f * elapsed);
            followCamera.Lens.OrthographicSize = Mathf.Lerp(zoom, zoom * .78f, progress);
            yield return null;
        }
        Destroy(orb.gameObject);
        unlockBanner.SetActive(true);
        yield return new WaitForSeconds(2.4f);
        unlockBanner.SetActive(false);
        for (float t = 0; t < 1; t += Time.deltaTime * 2)
        {
            followCamera.Lens.OrthographicSize = Mathf.SmoothStep(zoom * .78f, zoom, t);
            yield return null;
        }
        followCamera.Lens.OrthographicSize = zoom;
    }

    private void Update()
    {
        counterIcon.color = player.IsCountering ? new Color(.55f, .92f, 1f) : Color.white;
        if (!Unlocked)
            return;

        cooldownMask.fillAmount = player.Mana < ManaCost ? 1 : 0;
    }

    public bool TryCast()
    {
        if (!Unlocked || !player.TrySpendMana(ManaCost))
            return false;
        player.CastBloodSlash(this);
        return true;
    }

    public void Charge()
    {
        IsCasting = true;
        GameAudio.Play("Cast",.45f);
        charging = Effect("Blood Slash charge", charge, transform.position);
        charging.transform.SetParent(transform);
        charging.transform.localPosition = new Vector3(.8f, -.2f);
        player.CombatFx.Charge(charging.transform);
        charging.color = new Color(1, 1, 1, .85f);
    }

    public void EndCast()
    {
        IsCasting = false;
        if (charging)
            Destroy(charging.gameObject);
    }

    public void Release()
    {
        if (!charging)
            return;
        Destroy(charging.gameObject);
        charging = null;
        int rank = player.Evolution.Rank(EvolutionSkill.Blood);
        GameAudio.Play(rank switch { 1 => "BloodFang", 2 => "BloodTwin", 3 => "BloodMoon", _ => "Blood" });
        StartCoroutine(Travel(player.facingDir, combat.damage * 2, rank));
    }

    private static SpriteRenderer Effect(string label, Sprite sprite, Vector3 position)
    {
        var view = new GameObject(label).AddComponent<SpriteRenderer>();
        view.sprite = sprite;
        view.transform.position = position;
        view.sortingLayerName = "Player";
        view.sortingOrder = 8;
        return view;
    }

    private IEnumerator Travel(int facing, float damage, int rank)
    {
        bool singleTarget = rank is 1 or 2;
        bool detonated = false;
        Vector2 direction = Vector2.right * facing;
        Vector2 origin = transform.position;
        var wave = Effect("Blood Slash", charge, origin);
        wave.flipX = facing < 0;
        var front = wave.gameObject.AddComponent<BloodSlashFront>();
        front.Launch(player, origin);
        player.CombatFx.Crimson(wave.transform, facing, rank);
        Animator animator = null;
        if (rank == 0)
        {
            animator = wave.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = waveAnimation;
        }
        else wave.enabled = false;
        var targets = new HashSet<Enemy_Health>();
        int mask = player.whatIsGround.value | LayerMask.GetMask("Enemy");
        float distance = 0;
        var camera = Camera.main;
        while (front.enabled && camera && !health.IsDead)
        {
            // Repeat the travelling frames on long flights without replaying the startup.
            if (animator)
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (state.normalizedTime >= 1f)
                    animator.Play(state.fullPathHash, 0, 2f / 14f);
            }
            float limit = Player.ShotLimit(camera, origin, facing);
            if (distance >= limit) break;
            float step = Mathf.Min(Speed * Time.deltaTime, limit - distance);
            Vector2 from = origin + direction * distance;
            var hits = Physics2D.BoxCastAll(from, new Vector2(.12f, 2.25f), 0, direction, step, mask);
            bool stopped = false;
            foreach (var hit in hits)
            {
                if ((player.whatIsGround.value & (1 << hit.collider.gameObject.layer)) != 0)
                {
                    if (hit.collider.usedByEffector || hit.collider.isTrigger) continue;
                    step = hit.distance;
                    stopped = true;
                    break;
                }
                if (targets.Count >= MaxTargets || !hit.collider.TryGetComponent<Enemy_Health>(out var enemy)
                    || enemy.IsDead || !targets.Add(enemy))
                    continue;

                float before = enemy.CurrentHealth;
                if (enemy.TakeDamage(damage, transform))
                {
                    float previousHp = health.CurrentHealth;
                    health.Heal((before - enemy.CurrentHealth) * (rank >= 1 ? .13f : .1f));
                    if (rank >= 2) StartCoroutine(Echo(enemy,damage*.2f));
                    if (rank == 3 && !detonated)
                    {
                        detonated = true;
                        StartCoroutine(Moon(hit.collider.bounds.center,damage*.35f));
                    }
                    player.CombatFx.Flash(hit.collider.bounds.center, 1);
                    if (health.CurrentHealth > previousHp)
                    {
                        GameAudio.Play("Heal",.4f);
                        player.CombatFx.Siphon(hit.collider.bounds.center);
                    }
                    var spark = Effect("Blood Slash impact", impact, hit.collider.bounds.center);
                    spark.flipX = facing < 0;
                    Destroy(spark.gameObject, .14f);
                }
                if (singleTarget)
                {
                    step = hit.distance;
                    stopped = true;
                    break;
                }
            }
            distance += step;
            wave.transform.position = origin + direction * (distance - (rank == 0 ? .85f : 0));
            front.Advance(origin + direction * distance);
            if (stopped || distance >= limit - .001f)
                break;
            yield return null;
        }
        front.enabled = false;
        if (animator) animator.Play("Dissolve");
        else player.CombatFx.Flash(wave.transform.position,1);
        Destroy(wave.gameObject, animator ? .18f : 0);
    }

    private IEnumerator Moon(Vector2 center, float damage)
    {
        const float bloom = .2f;
        player.CombatFx.MoonSeal(center,bloom);
        yield return new WaitForSeconds(bloom);
        if (health.IsDead) yield break;
        GameAudio.Play("BloodRift",.78f);
        player.CombatFx.EvolutionBurst(EvolutionSkill.Blood,center,2.1f,damage);
    }

    private IEnumerator Echo(Enemy_Health enemy, float damage)
    {
        yield return new WaitForSeconds(.08f);
        if (enemy && !enemy.IsDead && !health.IsDead && enemy.Ember(damage,player))
            player.CombatFx.Flash(enemy.GetComponent<Collider2D>().bounds.center,1);
    }
}
