using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Player), typeof(Player_Combat), typeof(WardensGrasp))]
public class UndertowAnchor : MonoBehaviour
{
    internal const string Key = "WarriorFight.UndertowAnchor.Unlocked";
    public const int ManaCost = 40;
    internal static int TargetLimit(int rank) => Mathf.Clamp(rank, 1, 3);

    // Frames 0-15 are the wave. The vortex winds up for 7 frames and hits on frame 23.
    private readonly Sprite[] tides = new Sprite[46];
    private Texture2D atlas;
    private Sprite Tide(int i)
    {
        if (tides[i]) return tides[i];
        if (!atlas) atlas = Resources.Load<Texture2D>("AnchorTides");
        var rect = new Rect(i % 8 * 128, atlas.height - (i / 8 + 1) * 96, 128, 96);
        var pivot = new Vector2(i < 16 ? 94f / 128 : .5f, 6f / 96);
        return tides[i] = Sprite.Create(atlas, rect, pivot, 16, 0, SpriteMeshType.FullRect);
    }

    private void OnDestroy()
    {
        foreach (var frame in tides) if (frame) Destroy(frame);
    }

    private IEnumerator FinishStorm(SpriteRenderer storm)
    {
        for (float age = 0; age < .92f; age += Time.deltaTime)
        {
            if (!storm) yield break;
            storm.sprite = Tide(Mathf.Min(45, 23 + Mathf.FloorToInt(age * 25)));
            yield return null;
        }
        if (storm) Destroy(storm.gameObject);
    }
    public Sprite[] poses, gear, waves;
    private Player hero;
    private SpriteRenderer normal;
    private GameObject hotbar, banner;
    public RectTransform Icon => (RectTransform)hotbar.transform;
    private Image mask;
    private Text seconds;
    public bool Unlocked { get; private set; }

    private void Start()
    {
        hero = GetComponent<Player>();
        normal = hero.anim.GetComponent<SpriteRenderer>();
        var grasp = GetComponent<WardensGrasp>();
        hotbar = Instantiate(grasp.hotbar, grasp.hotbar.transform.parent, false);
        hotbar.name = "Undertow Anchor";
        hotbar.transform.Find("Key").gameObject.SetActive(false);
        hotbar.GetComponent<Image>().sprite = gear[2];
        mask = hotbar.transform.Find("Cooldown").GetComponent<Image>();
        mask.sprite = gear[2];
        foreach (var label in hotbar.GetComponentsInChildren<Text>(true))
        {
            if (label.name == "Seconds") seconds = label;
        }
        seconds.text = "";
        Unlocked = hero.Evolution.Rank(EvolutionSkill.Anchor) > 0;
        hotbar.SetActive(Unlocked);
    }

    internal void Equip()
    {
        Unlocked = true;
        hotbar.SetActive(true);
    }

    public void Unlock(Vector3 source)
    {
        if (Unlocked) return;
        Equip();
        StartCoroutine(Receive(source));
    }

    private IEnumerator Receive(Vector3 source)
    {
        var relic = Draw(gear[0], 6);
        for (float t = 0; t < 1; t += Time.deltaTime)
        {
            relic.transform.position = Vector3.Lerp(source, transform.position, t) + Vector3.up * Mathf.Sin(t * Mathf.PI);
            relic.transform.localScale = Vector3.one * (1 - .75f * t);
            yield return null;
        }
        Destroy(relic.gameObject);
        var template = GetComponent<WardensGrasp>().banner;
        banner = Instantiate(template, template.transform.parent, false);
        foreach (var label in banner.GetComponentsInChildren<Text>(true))
        {
            if (label.name == "Skill") label.text = "UNDERTOW ANCHOR";
            if (label.name == "Controls") label.text = "Xem cÃ¡ch dÃ¹ng trong báº£ng tráº¡ng thÃ¡i";
        }
        foreach (var image in banner.GetComponentsInChildren<Image>(true))
            if (image.name == "Crescent") image.sprite = gear[2];
        banner.SetActive(true);
        Destroy(banner, 2.8f);
    }

    private void Update()
    {
        if (!Unlocked) return;
        mask.fillAmount = hero.Mana < ManaCost ? 1 : 0;
    }

    public bool TryCast()
    {
        if (!Unlocked || !hero.TrySpendMana(ManaCost)) return false;
        hero.CastAnchor(this);
        return true;
    }

    private static SpriteRenderer Draw(Sprite sprite, int order, Transform parent = null)
    {
        var view = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
        view.transform.SetParent(parent, false);
        view.sprite = sprite;
        view.sortingLayerName = "Player";
        view.sortingOrder = order;
        return view;
    }

    public class CastState : PlayerState
    {
        private readonly UndertowAnchor skill;
        private readonly HashSet<Enemy_Health> hit = new();
        private readonly List<AnchorSnare> hooked = new();
        private readonly List<SpriteRenderer> links = new();
        private Transform rig;
        private SpriteRenderer pose, anchor, wave, second, storm;
        private float distance, end, turnTime, reach;
        private float lastFoam;
        private const float FirstSlot = 1.2f;
        private const float GroupSpacing = .62f;
        private bool returning;
        private int rank;
        private float Range => rank >= 1 ? 14f : 12f;
        private int Limit => TargetLimit(rank);

        public CastState(Player player, StateMachine machine, UndertowAnchor skill)
            : base(player, machine, "idle") { this.skill = skill; }

        public override void Enter()
        {
            rank = player.Evolution.Rank(EvolutionSkill.Anchor);
            player.Skills.FaceAttack();
            player.SetVelocity(0, rb.linearVelocityY);
            skill.normal.enabled = false;
            rig = new GameObject("Undertow Anchor").transform;
            rig.position = new Vector3(rb.position.x, player.GetComponent<Collider2D>().bounds.min.y);
            rig.localScale = new Vector3(player.facingDir, 1, 1);
            pose = Draw(skill.poses[0], 7, rig);
            anchor = Draw(skill.gear[0], 5, rig);
            wave = Draw(skill.waves[0], 0, rig);
            if (rank == 1) anchor.sprite = Resources.Load<Sprite>("AnchorSilver");
            if (rank >= 2)
            {
                second = Draw(skill.Tide(0), 1, rig);
                second.sortingLayerName = "Enemy";
                second.enabled = false;
            }
            wave.sortingLayerName = "Enemy";
            anchor.enabled = wave.enabled = false;
        }

        public override void Update()
        {
            stateTimer += Time.deltaTime;
            if (!player.groundDetect || Mathf.Abs(rb.linearVelocityX) > .1f)
            {
                stateMachine.ChangeState(player.fallState);
                return;
            }
            if (stateTimer < .15f) return;
            if (end > 0)
            {
                if (Time.time >= end) stateMachine.ChangeState(player.idleState);
                return;
            }
            if (!anchor.enabled)
            {
                anchor.enabled = wave.enabled = true;
                GameAudio.Play(rank switch
                {
                    1 => "AnchorSilverCast", 2 => "AnchorDouble", 3 => "AnchorStorm", _ => "Chain"
                });
            }
            if (!returning)
            {
                Advance(Mathf.Min(24 * Time.deltaTime, Range - distance));
                if (distance >= Range || hit.Count >= Limit) returning = true;
                if (returning)
                {
                    turnTime = Time.time;
                    GameAudio.Play("Reel");
                    reach = distance;
                    player.CombatFx.Splash(rig.TransformPoint(new Vector3(Mathf.Max(.9f, reach - .8f), 0)), player.facingDir);
                    foreach (var snare in hooked)
                        if (snare && snare.isActiveAndEnabled)
                        {
                            snare.Reel(reach, turnTime);
                            player.CombatFx.Undertow(snare.GetComponent<Collider2D>(), AnchorSnare.Duration(reach));
                        }
                }
            }
            else distance = AnchorSnare.ReachAt(reach, Time.time - turnTime);
            Render();
            if (returning && distance <= 0)
            {
                end = Time.time + .13f;
                GameAudio.Play("Splash",.55f);
                pose.sprite = skill.poses[3];
                wave.enabled = false;
                if (second) second.enabled = false;
                anchor.enabled = false;
                var foam = Draw(skill.gear[3], 8, rig);
                foam.transform.localPosition = new Vector3(1, .65f);
                player.CombatFx.Splash(rig.TransformPoint(Vector3.right), -player.facingDir);
                if (rank == 3 && hit.Count > 0)
                {
                    GameAudio.Play("AnchorEye");
                    storm.transform.SetParent(null, true);
                    skill.StartCoroutine(skill.FinishStorm(storm));
                    player.CombatFx.EvolutionBurst(EvolutionSkill.Anchor, rig.TransformPoint(new Vector3(1.9f,1)), 2.1f,
                        player.GetComponent<Player_Combat>().damage);
                }
                Release();
            }
        }

        private void Advance(float step)
        {
            Vector2 dir = Vector2.right * player.facingDir;
            Vector2 start = (Vector2)rig.position + dir * distance + Vector2.up * 1.05f;
            int ground = player.whatIsGround;
            int mask = ground | LayerMask.GetMask("Enemy");
            foreach (var contact in Physics2D.BoxCastAll(start, new Vector2(.08f, 1.8f), 0, dir, step, mask))
            {
                if ((ground & (1 << contact.collider.gameObject.layer)) != 0)
                {
                    if (contact.collider.usedByEffector || contact.collider.isTrigger) continue;
                    distance += contact.distance;
                    returning = true;
                    return;
                }
                if (!contact.collider.TryGetComponent<Enemy_Health>(out var hp) || hp.IsDead || !hit.Add(hp)) continue;
                var enemy = hp.GetComponent<Enemy>();
                bool boss = enemy && enemy.IsBoss;
                float damage = player.GetComponent<Player_Combat>().damage * (boss ? 2.5f : 2);
                bool landed = boss ? hp.TakeDamage(damage, player.transform) : hp.TryHook(damage, player.transform);
                if (landed) player.CombatFx.Flash(contact.collider.bounds.center, 2);
                if (landed && !hp.IsDead && !boss && !enemy.IsRooted)
                {
                    if (!enemy.TryGetComponent(out AnchorSnare snare))
                        snare = enemy.gameObject.AddComponent<AnchorSnare>();
                    float slot = FirstSlot + hooked.Count * GroupSpacing;
                    snare.Attach(enemy, hp, player, rig.position.x, slot);
                    foreach (var other in hooked)
                        if (other && other.isActiveAndEnabled) snare.GroupWith(other);
                    hooked.Add(snare);
                }
                if (hit.Count == Limit)
                {
                    distance += contact.distance;
                    return;
                }
            }
            distance += step;
        }

        private void Render()
        {
            pose.sprite = skill.poses[returning ? 2 : 1];
            float x = Mathf.Max(.9f, distance - .8f);
            anchor.transform.localPosition = new Vector3(x, 1.08f);
            // The rig mirrors the whole cast. Reverse the crest only on the way back.
            float age = returning ? Time.time - turnTime : stateTimer - .15f;
            float left = returning ? Mathf.Max(0, AnchorSnare.Duration(reach) - age) : (Range - distance) / 24;
            if (rank > 0)
            {
                int frame = Mathf.FloorToInt(stateTimer * 24) % 16;
                float scale = (.28f + .72f * Mathf.SmoothStep(0, 1, Mathf.Min(age, left) / .12f))
                    * Mathf.Clamp01(distance / 2);
                float direction = returning ? -1 : 1;
                wave.sprite = skill.Tide(frame);
                wave.flipX = returning;
                wave.transform.localScale = Vector3.one * (scale * (rank == 1 ? .82f : 1));
                wave.transform.localPosition = Vector3.right * (x - direction * .19f);
                if (second)
                {
                    float separation = Mathf.SmoothStep(0, 1, (x - 1.3f) / 4);
                    second.enabled = separation > .01f;
                    second.sprite = skill.Tide((frame + 7) % 16);
                    second.flipX = returning;
                    second.transform.localScale = Vector3.one * (.71f * scale * separation);
                    second.transform.localPosition = Vector3.right * (x - direction * separation *
                        (3 + .3f * Mathf.Sin(stateTimer * 9)));
                }
                if (rank == 3 && returning && hit.Count > 0 && left <= .28f)
                {
                    if (!storm)
                    {
                        storm = Draw(skill.Tide(16), 8, rig);
                        storm.transform.localPosition = Vector3.right * 1.9f;
                    }
                    storm.sprite = skill.Tide(23 - Mathf.CeilToInt(left * 25));
                }
            }
            else
            {
                wave.sprite = TidalFlow.Frame(age, left);
                wave.flipX = returning;
                float trail = Mathf.SmoothStep(0, 1, Mathf.Min(age, left) / .12f);
                float size = Mathf.Clamp01(distance / 2);
                wave.transform.localScale = new Vector3(size, size * .8f, 1);
                wave.transform.localPosition = new Vector3(x + (returning ? .85f : -.85f) * trail,
                    -TidalFlow.BaseInset(wave.sprite) * size * .8f);
            }
            if (Mathf.Abs(distance - lastFoam) >= .65f)
            {
                lastFoam = distance;
                player.CombatFx.Surf(rig.TransformPoint(new Vector3(x, 0)), returning ? -player.facingDir : player.facingDir);
            }
            float grip = returning ? 7f / 16f : 1f;
            float length = Mathf.Max(0, x - .7f - grip);
            int count = Mathf.CeilToInt(length / 1.02f);
            while (links.Count < count) links.Add(Draw(skill.gear[1], 6, rig));
            for (int i = 0; i < links.Count; i++)
            {
                links[i].enabled = i < count;
                if (i >= count) continue;
                if (rank >= 2)
                {
                    float pulse = Mathf.Pow(Mathf.Max(0, Mathf.Cos(i * .86f + (returning ? 1 : -1) * stateTimer * 15)), 5);
                    links[i].color = new Color(1, 1 + pulse, 1 + 2 * pulse);
                }
                float stride = Mathf.Min(1.02f, length - i * 1.02f);
                links[i].transform.localScale = new Vector3(stride / 1.02f, 1, 1);
                links[i].transform.localPosition = new Vector3(grip + i * 1.02f + .5f * stride, 1.08f);
            }
        }

        private void Release()
        {
            foreach (var snare in hooked)
                if (snare) snare.Release(end <= 0);
            hooked.Clear();
        }

        public override void Exit()
        {
            Release();
            skill.normal.enabled = true;
            Destroy(rig.gameObject);
        }
    }
}
