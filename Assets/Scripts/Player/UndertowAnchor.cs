using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Player), typeof(Player_Combat), typeof(WardensGrasp))]
public class UndertowAnchor : MonoBehaviour
{
    internal const string Key = "WarriorFight.UndertowAnchor.Unlocked";
    public const int ManaCost = 40;
    private const float Range = 12;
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
        Unlocked = PlayerPrefs.GetInt(Key) == 1;
        hotbar.SetActive(Unlocked);
    }

    public void Unlock(Vector3 source)
    {
        if (Unlocked) return;
        PlayerPrefs.SetInt(Key, 1);
        PlayerPrefs.Save();
        Unlocked = true;
        hotbar.SetActive(true);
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
            if (label.name == "Controls") label.text = "Xem cách dùng trong bảng trạng thái";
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
        private SpriteRenderer pose, anchor, wave;
        private float distance, end, turnTime, reach;
        private float lastFoam;
        private const float FirstSlot = 1.2f;
        private const float GroupSpacing = .62f;
        private bool returning;

        public CastState(Player player, StateMachine machine, UndertowAnchor skill)
            : base(player, machine, "idle") { this.skill = skill; }

        public override void Enter()
        {
            player.Skills.FaceAttack();
            player.SetVelocity(0, rb.linearVelocityY);
            skill.normal.enabled = false;
            rig = new GameObject("Undertow Anchor").transform;
            rig.position = new Vector3(rb.position.x, player.GetComponent<Collider2D>().bounds.min.y);
            rig.localScale = new Vector3(player.facingDir, 1, 1);
            pose = Draw(skill.poses[0], 7, rig);
            anchor = Draw(skill.gear[0], 5, rig);
            wave = Draw(skill.waves[0], 0, rig);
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
                GameAudio.Play("Chain");
            }
            if (!returning)
            {
                Advance(Mathf.Min(24 * Time.deltaTime, Range - distance));
                if (distance >= Range || hit.Count >= 3) returning = true;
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
                anchor.enabled = false;
                var foam = Draw(skill.gear[3], 8, rig);
                foam.transform.localPosition = new Vector3(1, .65f);
                player.CombatFx.Splash(rig.TransformPoint(Vector3.right), -player.facingDir);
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
                bool boss = enemy is FallenCaptain || enemy is HollowWarden || enemy is NautilusRegent;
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
                if (hit.Count == 3)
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
            wave.sprite = TidalFlow.Frame(age, left);
            wave.flipX = returning;
            float trail = Mathf.SmoothStep(0, 1, Mathf.Min(age, left) / .12f);
            float size = Mathf.Clamp01(distance / 2);
            wave.transform.localScale = new Vector3(size, size * .8f, 1);
            wave.transform.localPosition = new Vector3(x + (returning ? .85f : -.85f) * trail,
                -TidalFlow.BaseInset(wave.sprite) * size * .8f);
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
