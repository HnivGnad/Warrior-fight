using UnityEngine;

public enum BookSkill { BloodSlash, Grasp, Anchor }

public sealed class SkillBook : MonoBehaviour
{
    private Player hero;
    private Collider2D receiver;
    private Entity_Health health;
    private BookSkill skill;
    private Vector3 start, rest;
    private float age;
    private const float DropTime = .68f;

    public static void Drop(Player player, Vector3 source, BookSkill skill)
    {
        if (!player) return;
        bool hasBook = Learned(player, skill);
        bool hasShard = player.Solar.HasShard(skill);
        if (hasBook && hasShard) return;
        var book = new GameObject("Skill book - " + skill).AddComponent<SkillBook>();
        book.hero = player;
        book.health = player.GetComponent<Entity_Health>();
        book.receiver = player.GetComponent<Collider2D>();
        book.skill = skill;
        var view = book.gameObject.AddComponent<SpriteRenderer>();
        if (!hasBook) view.sprite = Resources.Load<Sprite>("Tome" + skill);
        if (!hasShard)
        {
            var shard = new GameObject("Eclipse shard - " + skill).AddComponent<SpriteRenderer>();
            shard.transform.SetParent(book.transform, false);
            shard.transform.localPosition = hasBook ? Vector3.zero : new Vector3(.62f, .54f);
            shard.sprite = player.Solar.Art.Shard(skill);
            shard.sortingLayerName = "Player";
            shard.sortingOrder = 11;
        }
        view.sortingLayerName = "Player";
        view.sortingOrder = 10;
        book.start = source + Vector3.up * 1.6f;
        book.transform.position = book.start;
        var floor = Physics2D.Raycast(book.start, Vector2.down, 16, player.whatIsGround);
        book.rest = floor ? (Vector3)floor.point + Vector3.up * .92f : source + Vector3.up;
    }

    public static bool Learned(Player player, BookSkill skill)
    {
        switch (skill)
        {
            case BookSkill.BloodSlash: return player.TryGetComponent<BloodSlash>(out var slash) && slash.Unlocked;
            case BookSkill.Grasp: return player.TryGetComponent<WardensGrasp>(out var grasp) && grasp.Unlocked;
            case BookSkill.Anchor: return player.TryGetComponent<UndertowAnchor>(out var anchor) && anchor.Unlocked;
            default: return false;
        }
    }

    private void Update()
    {
        if (WorldClock.Frozen) return;
        age += Time.deltaTime;
        if (age < DropTime)
        {
            float t = age / DropTime;
            transform.position = Vector3.Lerp(start, rest, t) + Vector3.up * (4 * t * (1 - t));
            transform.rotation = Quaternion.Euler(0, 0, 14 * Mathf.Sin(t * Mathf.PI * 2));
            return;
        }
        transform.rotation = Quaternion.identity;
        transform.position = rest + Vector3.up * (.105f * Mathf.Sin((age - DropTime) * 4));
        if (!hero || health.IsDead || !hero.rb.simulated || receiver.bounds.SqrDistance(transform.position) > .5f) return;
        bool withBook = !Learned(hero, skill);
        if (withBook)
        {
            GameAudio.Play("Book");
            switch (skill)
            {
                case BookSkill.BloodSlash:
                    var slash = hero.GetComponent<BloodSlash>();
                    slash.StartCoroutine(slash.Unlock(transform.position));
                    break;
                case BookSkill.Grasp:
                    hero.GetComponent<WardensGrasp>().Unlock(transform.position);
                    break;
                case BookSkill.Anchor:
                    hero.GetComponent<UndertowAnchor>().Unlock(transform.position);
                    break;
            }
        }
        hero.Solar.Collect(skill, withBook);
        Destroy(gameObject);
    }
}
