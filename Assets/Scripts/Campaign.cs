using UnityEngine;
using UnityEngine.SceneManagement;

// A single run owns the current map, its checkpoint and any uncollected boss book.
// Playing a map directly in the editor does not overwrite a saved campaign.
public static class Campaign
{
    public const string Title = "MainMenu";
    private const string Prefix = "WarriorFight.Run.";
    private static readonly string[] maps = { "ForgottenVillage", "WhisperingForest", "SunkenRuins" };
    public static readonly string[] Names = { "Forgotten Village", "Whispering Forest", "Sunken Ruins" };
    private static readonly string[] books = { BloodSlash.SaveKey, WardensGrasp.SaveKey, UndertowAnchor.Key };
    public static bool Active { get; private set; }
    public static int Map => System.Array.IndexOf(maps, SceneManager.GetActiveScene().name);
    public static int SavedMap => Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Map"),0,2);
    public static int Point => Active && Map == SavedMap ? PlayerPrefs.GetInt(Prefix+"Point") : 0;
    public static bool HasSave => PlayerPrefs.HasKey(Prefix+"Map") ||
        System.Array.Exists(books, key => PlayerPrefs.GetInt(key)==1);
    public static string Character => PlayerPrefs.GetString(Prefix+"Hero","warrior");
    public static bool Cleared => Active && Map == SavedMap && PlayerPrefs.GetInt(Prefix+"Clear")==1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Active = false;

    public static void Begin(bool fresh, string character)
    {
        if (fresh)
        {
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
        PlayerPrefs.SetInt(Prefix+"Point",0);
        PlayerPrefs.SetInt(Prefix+"Clear",0);
        PlayerPrefs.Save();
    }

    public static void Arrive()
    {
        if (Active && Map >= 0 && SavedMap != Map) EnterMap(Map);
    }

    public static void SavePoint(int index)
    {
        GameAudio.Play("Save");
        if (!Active) return;
        PlayerPrefs.SetInt(Prefix+"Point",index);
        PlayerPrefs.Save();
    }

    public static void DefeatBoss()
    {
        GameAudio.Play("Win");
        if (!Active) return;
        PlayerPrefs.SetInt(Prefix+"Clear",1);
        PlayerPrefs.Save();
    }
}
