using System;
using UnityEngine;

public enum EvolutionSkill { Eclipse, Blood, Grasp, Anchor, Phoenix }

[Serializable]
public sealed class EvolutionProgress
{
    internal const string Key = "WarriorFight.Run.Evolution";
    private const string Legacy = "WarriorFight.Run.EclipseShards";
    public const int MaxRank = 3;
    [SerializeField] private int claimed;
    [SerializeField] private int[] ranks = new int[5];

    // Book ranks cost no shards. Track collected types separately for missed-drop recovery.
    [SerializeField] private int bookRanks;
    [SerializeField] private int collectedBooks;

    private static int Count(int bits)
    {
        int n = 0;
        while (bits != 0) { bits &= bits - 1; n++; }
        return n;
    }

    public int Rank(EvolutionSkill skill) => ranks[(int)skill];
    public int Available => Count(claimed) + bookRanks - ranks[0] - ranks[1] - ranks[2] - ranks[3] - ranks[4];
    public bool Claimed(int map) => map >= 0 && map < Campaign.Names.Length && (claimed & (1 << Campaign.SaveId(map))) != 0;
    internal static bool HasSave => PlayerPrefs.HasKey(Key) || PlayerPrefs.GetInt(Legacy) != 0;

    internal static void ResetRun()
    {
        PlayerPrefs.DeleteKey(Legacy);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(new EvolutionProgress()));
    }

    internal static EvolutionProgress Load()
    {
        EvolutionProgress progress;
        if (PlayerPrefs.HasKey(Key))
            progress = JsonUtility.FromJson<EvolutionProgress>(PlayerPrefs.GetString(Key));
        else
        {
            int old = PlayerPrefs.GetInt(Legacy) & 7;
            progress = new EvolutionProgress { claimed = old };
            progress.ranks[(int)EvolutionSkill.Eclipse] = Count(old);
        }
        // Credit legacy books once, keeping paid ranks and unspent shards intact.
        for (int i = 1; i < progress.ranks.Length; i++)
            if (!progress.HasBook((EvolutionSkill)i) && Campaign.HadBook((EvolutionSkill)i))
                progress.GrantBook((EvolutionSkill)i);
        return progress;
    }

    internal bool HasBook(EvolutionSkill skill) => (collectedBooks & (1 << (int)skill)) != 0;

    internal bool GrantBook(EvolutionSkill skill)
    {
        if (skill == EvolutionSkill.Eclipse) return false;
        collectedBooks |= 1 << (int)skill;
        if (Rank(skill) >= MaxRank)
        {
            Save();
            return false;
        }
        ranks[(int)skill]++;
        bookRanks++;
        Save();
        return true;
    }

    private void Save()
    {
        // Claim mask and allocation are always committed together.
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    internal bool Claim(int map)
    {
        if (map < 0 || map >= Campaign.Names.Length || Claimed(map)) return false;
        claimed |= 1 << Campaign.SaveId(map);
        Save();
        return true;
    }

    internal bool Spend(Player hero, EvolutionSkill skill)
    {
        if (!hero || Available <= 0 || Rank(skill) >= MaxRank) return false;
        ranks[(int)skill]++;
        Save();
        if (Rank(skill) == 1)
        {
            switch (skill)
            {
                case EvolutionSkill.Blood: hero.GetComponent<BloodSlash>().Equip(); break;
                case EvolutionSkill.Grasp: hero.GetComponent<WardensGrasp>().Equip(); break;
                case EvolutionSkill.Anchor: hero.GetComponent<UndertowAnchor>().Equip(); break;
                case EvolutionSkill.Phoenix: hero.Phoenix.Equip(); break;
            }
        }
        return true;
    }
}
