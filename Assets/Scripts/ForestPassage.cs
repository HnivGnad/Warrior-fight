using UnityEngine;
using UnityEngine.SceneManagement;

public class ForestPassage : MonoBehaviour
{
    public Enemy_Health warden;
    public Player hero;
    public GameObject gate;
    private float openAt = -1;

    private Entity_Health life;
    private MapObjective objective;

    private void Start()
    {
        objective = hero.GetComponent<MapObjective>();
        life = hero.GetComponent<Entity_Health>();
    }

    private void Update()
    {
        if (GameMenu.Paused || life.IsDead) return;
        if (hero.rb.position.y < -12) { life.FallOutOfMap(); return; }
        if (!objective.Complete)
        {
            if (!gate.activeSelf) gate.SetActive(true);
            return;
        }
        // Let the Warden finish dissolving before opening the passage.
        if (openAt < 0) openAt = Time.time + 1f;
        if (Time.time < openAt) return;
        if (gate.activeSelf) gate.SetActive(false);
        if (hero.transform.position.x < gate.transform.position.x || !hero.rb.simulated) return;
        enabled = false;
        SceneManager.LoadSceneAsync("SunkenRuins");
    }
}
