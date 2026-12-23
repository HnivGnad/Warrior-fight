using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Player), typeof(Player_Combat))]
public class WardensGrasp : MonoBehaviour
{
    internal const string SaveKey = "WarriorFight.WardensGrasp.Unlocked";
    public const int ManaCost = 35;
    private const float Range = 9, BindTime = 2.5f;
    private const int Limit = 4;
    public Sprite[] cast, roots, lightSprites;
    public GameObject hotbar, banner;
    public Image mask;
    public Text seconds;
    private Player hero;
    private Entity_Health health;
    private SpriteRenderer normal;
    public bool Unlocked { get; private set; }

    private void Start()
    {
        hero = GetComponent<Player>();
        health = GetComponent<Entity_Health>();
        normal = hero.anim.GetComponent<SpriteRenderer>();
        hotbar.transform.Find("Key").gameObject.SetActive(false);
        banner.transform.Find("Controls").GetComponent<Text>().text = "Xem cách dùng trong bảng trạng thái";
        seconds.text = "";
        Unlocked = hero.Evolution.Rank(EvolutionSkill.Grasp) > 0;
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
        var gem = Effect(lightSprites[1], source);
        for (float t = 0; t < 1; t += Time.deltaTime)
        {
            gem.transform.position = Vector3.Lerp(source, transform.position, Mathf.SmoothStep(0, 1, t))
                + Vector3.up * Mathf.Sin(t * Mathf.PI);
            yield return null;
        }
        Destroy(gem.gameObject);
        banner.SetActive(true);
        yield return new WaitForSeconds(2.6f);
        banner.SetActive(false);
    }

    private void Update()
    {
        if (!Unlocked) return;
        mask.fillAmount = hero.Mana < ManaCost ? 1 : 0;
    }

    public bool TryCast()
    {
        if (!Unlocked || !hero.TrySpendMana(ManaCost)) return false;
        hero.CastGrasp(this);
        return true;
    }

    private static SpriteRenderer Effect(Sprite sprite, Vector3 position)
    {
        var fx = new GameObject("Warden's Grasp").AddComponent<SpriteRenderer>();
        fx.sprite = sprite;
        fx.transform.position = position;
        fx.sortingLayerName = "Player";
        fx.sortingOrder = 5;
        return fx;
    }

    public class CastState : PlayerState
    {
        private readonly WardensGrasp skill;
        private SpriteRenderer pose;
        private bool released;
        private Vector3 foot;

        public CastState(Player hero, StateMachine machine, WardensGrasp skill)
            : base(hero, machine, "idle") { this.skill = skill; }

        public override void Enter()
        {
            player.Skills.FaceAttack();
            player.SetVelocity(0, rb.linearVelocity.y);
            skill.normal.enabled = false;
            foot = player.transform.position;
            foot.y = player.GetComponent<Collider2D>().bounds.min.y;
            pose = Effect(skill.cast[0], foot);
            pose.flipX = player.facingDir < 0;
        }

        public override void Update()
        {
            stateTimer += Time.deltaTime;
            if (!player.groundDetect || Mathf.Abs(rb.linearVelocity.x) > .1f)
            {
                stateMachine.ChangeState(player.fallState);
                return;
            }
            pose.sprite = skill.cast[stateTimer < .09f ? 0 : stateTimer < .24f ? 1 : stateTimer < .31f ? 2 : 3];
            if (!released && stateTimer >= .24f)
            {
                released = true;
                int rank = player.Evolution.Rank(EvolutionSkill.Grasp);
                GameAudio.Play(rank switch { 1 => "GraspJade", 2 => "GraspForest", 3 => "GraspEarth", _ => "Thorn" });
                var targets = new HashSet<Enemy_Health>();
                skill.StartCoroutine(skill.Spread(foot, player.facingDir, targets, rank));
                if (rank >= 2) skill.StartCoroutine(skill.Spread(foot, -player.facingDir, targets, rank));
            }
            if (stateTimer >= .82f) stateMachine.ChangeState(player.idleState);
        }

        public override void Exit()
        {
            skill.normal.enabled = true;
            Destroy(pose.gameObject);
        }
    }

    private readonly RaycastHit2D[] terrain = new RaycastHit2D[8];

    private bool SolidBetween(Vector2 start, Vector2 end)
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(hero.whatIsGround);
        filter.useTriggers = false;
        int count = Physics2D.Linecast(start, end, filter, terrain);
        for (int i = 0; i < count; i++)
            if (!terrain[i].collider.usedByEffector) return true;
        return false;
    }

    private IEnumerator Spread(Vector3 foot, int facing, HashSet<Enemy_Health> targets, int rank)
    {
        float damage = GetComponent<Player_Combat>().damage * 1.5f;
        int enemies = LayerMask.GetMask("Enemy");
        float distance = 0, surface = foot.y, nextVine = .45f;
        float start = Time.time;
        float nextSpark = 1;
        int pair = 0;
        Destroy(Effect(lightSprites[3], foot + Vector3.right * facing * .55f).gameObject, .22f);
        while (targets.Count < Limit && distance < Range && !health.IsDead)
        {
            float reach = Mathf.Min(Range, (Time.time - start) * 24);
            while (distance < reach)
            {
                float previousX = foot.x + facing * distance;
                distance = Mathf.Min(distance + .25f, reach);
                float x = foot.x + facing * distance;
                // Keep the cast plane when leaving a ledge or crossing a one-way platform.
                if (SolidBetween(new Vector2(previousX, surface + .12f), new Vector2(x, surface + .12f)))
                    yield break;
                if (distance >= nextVine)
                {
                    if (rank == 0) hero.CombatFx.Thorn(new Vector2(x, surface), facing);
                    else hero.CombatFx.JadePair(new Vector2(x, surface), facing, pair++);
                    nextVine += rank == 0 ? .72f : 1.2f;
                }
                if (rank == 0 && distance >= nextSpark)
                {
                    var spark = Effect(lightSprites[2], new Vector3(x, surface, 0));
                    spark.flipX = facing < 0;
                    Destroy(spark.gameObject, .68f);
                    nextSpark += 2;
                }
                var center = new Vector2(x, surface + 1.15f);
                foreach (var col in Physics2D.OverlapBoxAll(center, new Vector2(.26f, 2.3f), 0, enemies))
                {
                    if (!col.TryGetComponent<Enemy_Health>(out var target) || target.IsDead ||
                        targets.Contains(target)) continue;
                    float bottom = col.bounds.min.y;
                    if (bottom > surface + .12f &&
                        SolidBetween(new Vector2(x, surface + .12f), new Vector2(x, bottom)))
                        continue;
                    targets.Add(target);
                    if (target.TryGrasp(damage, transform) && !target.IsDead)
                        StartCoroutine(Bind(target, col, surface, rank));
                    if (targets.Count >= Limit) yield break;
                }
            }
            yield return null;
        }
    }

    private IEnumerator Bloom(Enemy_Health target, Collider2D col, Enemy enemy)
    {
        yield return new WaitForSeconds(.75f);
        if (!target || target.IsDead || !col || health.IsDead || !enemy ||
            (!enemy.IsBoss && !enemy.IsRooted)) yield break;
        var basePoint = new Vector2(col.bounds.center.x,col.bounds.min.y);
        hero.CombatFx.RootBloom(basePoint);
        GameAudio.Near("GraspBloom",basePoint,.58f);
        hero.CombatFx.Flash(col.bounds.center,2);
        target.Ember(damage: GetComponent<Player_Combat>().damage*.7f, caster: hero);
    }

    private IEnumerator Bind(Enemy_Health target, Collider2D col, float ground, int rank)
    {
        var enemy = target.GetComponent<Enemy>();
        bool boss = enemy && enemy.IsBoss;
        float duration = boss ? 1.5f : rank >= 1 ? 3f : BindTime;
        // Each cast earns its own bloom, even when it reuses the current root visual.
        if (rank == 3) StartCoroutine(Bloom(target, col, enemy));
        if (boss) enemy.Slow(duration);
        else
        {
            // Recasting extends the existing bind, including its visible roots.
            bool refreshing = enemy.IsRooted;
            enemy.ApplyRoot(duration);
            if (refreshing) yield break;
        }
        var fx = Effect(roots[0], new Vector3(col.bounds.center.x, ground, 0));
        if (rank == 0) hero.CombatFx.Bind(fx.transform, duration);
        else
        {
            fx.enabled = false;
            fx.transform.position = new Vector2(col.bounds.center.x, col.bounds.min.y);
            hero.CombatFx.RootSeal(fx.transform, rank, boss ? 0 : Mathf.Max(0, col.bounds.min.y - ground));
        }
        float width = boss ? 2f : 1.25f;
        float height = Mathf.Min(width, col.bounds.size.y * .78f);
        // Bridge the air gap beneath a floating or jumping enemy.
        if (!boss) height += Mathf.Max(0, col.bounds.min.y - ground);
        fx.transform.localScale = new Vector3(width, height, 1);
        for (float t = 0; target && !target.IsDead && (boss ? t < duration : enemy.IsRooted); t += Time.deltaTime)
        {
            fx.sprite = roots[t < .065f ? 0 : t < .13f ? 1 : 2];
            if (boss) fx.transform.position = new Vector3(col.bounds.center.x, col.bounds.min.y, 0);
            yield return null;
        }
        if (rank > 0)
        {
            hero.CombatFx.ShedLeaves(fx.transform.position);
            Destroy(fx.gameObject);
            yield break;
        }
        fx.sprite = roots[3];
        for (float t = 0; t < 1; t += Time.deltaTime * 3)
        {
            fx.transform.position += Vector3.up * Time.deltaTime;
            fx.color = new Color(1, 1, 1, 1 - t);
            yield return null;
        }
        Destroy(fx.gameObject);
    }
}
