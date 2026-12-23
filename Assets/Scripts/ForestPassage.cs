using UnityEngine;

public class ForestPassage : MonoBehaviour
{
    public Player hero;
    public GameObject gate;

    private Entity_Health life;

    private void Start()
    {
        hero.GetComponent<MapObjective>().SetGate(gate.transform);
        life = hero.GetComponent<Entity_Health>();
    }

    private void Update()
    {
        if (GameMenu.Paused || life.IsDead) return;
        if (hero.rb.position.y < -12) { life.FallOutOfMap(); return; }
    }
}
