using UnityEngine;

public enum BookSkill { BloodSlash, Grasp, Anchor, Phoenix }

public sealed class SkillBook : MonoBehaviour
{
    private Player hero;
    private Collider2D receiver;
    private Entity_Health health;
    private BookSkill skill;
    private Vector3 start, rest;
    private float age;
    private const float DropTime = .68f;

    internal static EvolutionSkill EvolutionOf(BookSkill skill) => skill switch
    {
        BookSkill.BloodSlash => EvolutionSkill.Blood,
        BookSkill.Grasp => EvolutionSkill.Grasp,
        BookSkill.Anchor => EvolutionSkill.Anchor,
        BookSkill.Phoenix => EvolutionSkill.Phoenix,
        _ => throw new System.ArgumentOutOfRangeException(nameof(skill))
    };

    public static void Drop(Player player, Vector3 source, BookSkill skill)
    {
        if (!player) return;
        var book = new GameObject("Skill book - " + skill).AddComponent<SkillBook>();
        book.hero = player;
        book.health = player.GetComponent<Entity_Health>();
        book.receiver = player.GetComponent<Collider2D>();
        book.skill = skill;
        var view = book.gameObject.AddComponent<SpriteRenderer>();
        view.sprite = Resources.Load<Sprite>(skill == BookSkill.Phoenix ? "TomeBloodSlash" : "Tome" + skill);
        if (skill == BookSkill.Phoenix) view.color = new Color(1f, .8f, .45f);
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
            case BookSkill.Phoenix: return player.Phoenix.Unlocked;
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
        var evolution = EvolutionOf(skill);
        bool learned = Learned(hero, skill);
        bool upgraded = hero.Evolution.GrantBook(evolution);
        GameAudio.Play("Book");
        if (learned)
        {
            hero.GetComponent<PlayerStatusPanel>().BookUpgrade(evolution, GetComponent<SpriteRenderer>().sprite, upgraded);
        }
        if (upgraded)
        {
            hero.GetComponent<BloodSlash>().RefreshRanks();
            if (!learned) Teach();
        }
        Destroy(gameObject);
    }

    private void Teach()
    {
        switch (skill)
        {
            case BookSkill.Phoenix:
                hero.Phoenix.Unlock();
                break;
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
}
