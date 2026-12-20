using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestPassage : MonoBehaviour
{
    public Enemy_Health warden;
    public Player hero;
    public GameObject gate;
    private float openAt = -1;

    private readonly float[] markers = { 30, 60, 90, 112 };
    private Vector2 spawn;
    private int point;
    private float retry;
    private Entity_Health life;

    private void Start()
    {
        life = hero.GetComponent<Entity_Health>();
        point = Mathf.Clamp(Campaign.Point,0,markers.Length);
        spawn = hero.rb.position;
        if (point > 0)
        {
            spawn = new Vector2(PlayerPrefs.GetFloat("WarriorFight.Run.ForestX",spawn.x),
                PlayerPrefs.GetFloat("WarriorFight.Run.ForestY",spawn.y));
            hero.rb.position = spawn;
            hero.transform.position = spawn;
        }
    }

    private void Update()
    {
        if (GameMenu.Paused) return;
        if (life.IsDead)
        {
            if (retry == 0) retry = Time.time + 1.8f;
            if (Time.time >= retry)
            {
                hero.Respawn(spawn);
                GameAudio.Play("Revive");
            }
            return;
        }
        retry = 0;
        if (hero.rb.position.y < -12) { hero.Respawn(spawn); return; }
        if (point < markers.Length && hero.groundDetect && hero.rb.position.x >= markers[point])
        {
            spawn = hero.rb.position;
            if (Campaign.Active)
            {
                PlayerPrefs.SetFloat("WarriorFight.Run.ForestX",spawn.x);
                PlayerPrefs.SetFloat("WarriorFight.Run.ForestY",spawn.y);
            }
            Campaign.SavePoint(++point);
        }
        if (warden && !warden.IsDead) return;
        // Let the Warden finish dissolving before opening the passage.
        if (openAt < 0) openAt = Time.time + 1f;
        if (Time.time < openAt) return;
        if (gate.activeSelf) gate.SetActive(false);
        if (hero.transform.position.x < gate.transform.position.x || !hero.rb.simulated) return;
        enabled = false;
        SceneManager.LoadSceneAsync("SunkenRuins");
    }
}
