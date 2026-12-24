using System.Collections.Generic;
using UnityEngine;

// Each map owns its mix. A small independent voice pool keeps overlapping hits bounded.
public sealed class GameAudio : MonoBehaviour
{
    public static GameAudio Current { get; private set; }
    private readonly AudioSource[] music = new AudioSource[2], voices = new AudioSource[12];
    private readonly Dictionary<string,AudioClip> bank = new();
    private readonly Dictionary<string,float> last = new();
    private static readonly string[] themes = { "Village", "Grove", "Ruins", "Village" };
    private static readonly string[] bosses = { "Captain", "Warden", "Regent", "Captain" };
    private static readonly string[] keys = { "Mix.Master", "Mix.Music", "Mix.FX" };
    private readonly float[] levels = new float[3];
    private readonly float[] gains = new float[2];
    private int channel, voice, zone;
    private float battleUntil, nextBeat, duckUntil, duck;
    private Player hero;
    private Entity_Health health;
    private Enemy boss;
    private string track;

    private AudioSource Source(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0;
        return s;
    }

    private void Awake()
    {
        Current = this;
        for (int i=0;i<3;i++) levels[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(keys[i], i==1 ? .65f : .8f));
        for (int i=0;i<music.Length;i++) music[i] = Source(true);
        for (int i=0;i<voices.Length;i++) voices[i] = Source(false);
        hero = GetComponent<Player>();
        zone = Campaign.PreviousBossCount;
        if (hero)
        {
            health = hero.GetComponent<Entity_Health>();
            foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                if (enemy && enemy.IsBoss) boss = enemy;
        }
        Switch(hero ? themes[zone] : "Home");
    }

    private System.Collections.IEnumerator Start()
    {
        if (!hero || !Campaign.Active || Campaign.Map < 0) yield break;
        yield return null;
        // Earlier gates only open on a kill. Recover drops left behind before a
        // scene change or quit, without duplicating books already picked up.
        int defeated = Campaign.PreviousBossCount;
        int slot = 0;
        for (int i = 0; i < defeated; i++)
        {
            var reward = (BookSkill)i;
            if (hero.Evolution.HasBook(SkillBook.EvolutionOf(reward))) continue;
            SkillBook.Drop(hero, hero.transform.position + Vector3.right * (1 + 1.6f * slot++), reward);
        }
    }

    private void OnDestroy() { if (Current == this) Current = null; }

    private AudioClip Clip(string name)
    {
        if (!bank.TryGetValue(name, out var clip))
        {
            clip = Resources.Load<AudioClip>("Chip/" + name);
            bank[name] = clip;
            if (!clip) Debug.LogError("Missing audio clip " + name);
        }
        return clip;
    }

    private void Switch(string name)
    {
        if (name == track) return;
        track = name;
        channel = 1-channel;
        var s = music[channel];
        if (s.clip == Clip(name) && s.isPlaying) return;
        gains[channel] = s.volume = 0;
        s.clip = Clip(name);
        s.Play();
    }

    public float Level(int index) => levels[index];
    public void SetLevel(int index, float value)
    {
        levels[index] = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(keys[index], levels[index]);
        foreach (var source in voices) source.volume = levels[0]*levels[2];
    }

    public static void Play(string sound, float gain = .7f, float pitch = 1)
    {
        if (Current) Current.Sound(sound,gain,pitch);
    }

    public static void Near(string sound, Vector2 at, float gain = .65f, bool combat = true)
    {
        if (!Current || !Current.hero) return;
        float distance = Vector2.Distance(Current.hero.transform.position, at);
        if (distance > 14) return;
        if (combat && !Current.health.IsDead) Current.battleUntil = Time.time + 4.5f;
        Play(sound, gain * Mathf.InverseLerp(14,4,distance));
    }

    private void Sound(string sound,float gain,float pitch)
    {
        if (last.TryGetValue(sound,out float when) && Time.unscaledTime - when < .065f) return;
        last[sound] = Time.unscaledTime;
        if (gain*levels[2] > .12f && sound is "Parry" or "Hurt" or "Blood" or "BloodFang" or "BloodTwin" or "BloodMoon" or "BloodRift" or "Thorn" or "GraspJade" or "GraspForest" or "GraspEarth" or "GraspBloom" or "Chain" or "AnchorSilverCast" or "AnchorDouble" or "AnchorStorm" or "AnchorEye" or "SolarUnlock" or "SolarFire" or "SolarBurst" or "ZenithBlast" or "ZenithAwaken" or "Death")
            duckUntil = Time.unscaledTime + .18f;
        var s = voices[voice++ % voices.Length];
        s.Stop();
        s.volume = levels[0]*levels[2];
        s.pitch = pitch;
        var clip = Clip(sound);
        if (clip) s.PlayOneShot(clip,gain);
    }

    private void Update()
    {
        if (hero)
        {
            if (health.IsDead) battleUntil = 0;
            bool duel = boss && boss.InCombat && !health.IsDead;
            Switch(duel ? bosses[zone] : !health.IsDead && Time.time < battleUntil ? themes[zone]+"Fight" : themes[zone]);
            if (!health.IsDead && health.HealthFraction <= .25f && Time.time >= nextBeat && Time.timeScale > 0)
            {
                nextBeat = Time.time + .93f;
                Play("Beat",.33f);
            }
        }
        bool accent = Time.unscaledTime < duckUntil;
        duck = Mathf.MoveTowards(duck, accent ? .14f : 0, Time.unscaledDeltaTime * (accent ? 5 : .42f));
        for (int i=0;i<2;i++)
        {
            gains[i] = Mathf.MoveTowards(gains[i], i==channel ? 1 : 0,Time.unscaledDeltaTime*1.55f);
            music[i].volume = gains[i]*levels[0]*levels[1]*(GameMenu.Paused ? .23f : .42f - duck);
            if (i!=channel && gains[i]==0 && music[i].isPlaying) music[i].Stop();
        }
    }
}
