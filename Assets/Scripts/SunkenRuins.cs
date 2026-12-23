using UnityEngine;

[DefaultExecutionOrder(500)]
public class SunkenRuins : MonoBehaviour
{
    public Player hero;
    public Camera follow;
    public Transform mist, arcade;
    private Entity_Health life;
    [SerializeField] private Transform gate;
    private void Start() => hero.GetComponent<MapObjective>().SetGate(gate);
    private Vector3 mistStart, arcadeStart;
    private void Awake()
    {
        mistStart = mist.position;
        arcadeStart = arcade.position;
        life = hero.GetComponent<Entity_Health>();
    }

    private void Update()
    {
        if (GameMenu.Paused || life.IsDead) return;
        if (hero.rb.position.y < -6.2f) { life.FallOutOfMap(); return; }
    }

    private void LateUpdate()
    {
        Vector3 travel = follow.transform.position;
        travel.z = 0;
        mist.position = mistStart + new Vector3(travel.x * .96f, travel.y * .9f);
        arcade.position = arcadeStart + new Vector3(travel.x * .7f, travel.y * .32f);
    }
}