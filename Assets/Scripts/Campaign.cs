using UnityEngine;
using UnityEngine.SceneManagement;

// Only the current map, character and learned skills persist between attempts.
// Playing a map directly in the editor does not overwrite a saved campaign.
public static class Campaign
{
    public const string Title = "MainMenu";
    private const string Prefix = "WarriorFight.Run.";
    private static readonly string[] maps = { "ForgottenVillage", "WhisperingForest", "SunkenRuins", "EmberfallFoundry" };
    public static readonly string[] Names = { "Forgotten Village", "Whispering Forest", "Sunken Ruins", "Emberfall Foundry" };
    private static readonly string[] books = { BloodSlash.SaveKey, WardensGrasp.SaveKey, UndertowAnchor.Key, PhoenixMantle.SaveKey };
    internal static bool HadBook(EvolutionSkill skill) => PlayerPrefs.GetInt(books[(int)skill - 1]) == 1;
    public static bool Active { get; private set; }
    public static int Map => System.Array.IndexOf(maps, SceneManager.GetActiveScene().name);
    public static int SavedMap => Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Map"),0,maps.Length-1);
    public static bool HasSave => EvolutionProgress.HasSave || PlayerPrefs.HasKey(Prefix+"Map") ||
        System.Array.Exists(books, key => PlayerPrefs.GetInt(key)==1);
    public static string Character => PlayerPrefs.GetString(Prefix+"Hero","warrior");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Active = false;

    public static void Begin(bool fresh, string character)
    {
        if (fresh)
        {
            EvolutionProgress.ResetRun();
            foreach (string key in books) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.SetString(Prefix+"Hero",character);
            EnterMap(0);
        }
        else if (!PlayerPrefs.HasKey(Prefix+"Map")) EnterMap(0);
        Active = true;
        Load(maps[SavedMap]);
    }

    public static void Home()
    {
        Active = false;
        Load(Title);
    }

    private static void Load(string scene)
    {
        Time.timeScale = 1;
        PlayerPrefs.Save();
        SceneManager.LoadSceneAsync(scene);
    }

    private static void EnterMap(int map)
    {
        PlayerPrefs.SetInt(Prefix+"Map",map);
        // Discard legacy mid-level saves.
        foreach (string key in new[] { "Point", "Clear", "Defeated", "ForestX", "ForestY" })
            PlayerPrefs.DeleteKey(Prefix + key);
        PlayerPrefs.Save();
    }

    public static void Arrive()
    {
        if (Active && Map >= 0 && SavedMap != Map) EnterMap(Map);
    }

    public static void Advance()
    {
        int index = Map;
        if (index >= 0 && index + 1 < maps.Length) Load(maps[index + 1]);
    }

    public static void Retry()
    {
        Load(SceneManager.GetActiveScene().name);
    }
}
