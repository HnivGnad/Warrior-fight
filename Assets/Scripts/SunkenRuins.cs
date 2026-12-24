using UnityEngine;

[DefaultExecutionOrder(500)]
public class SunkenRuins : MonoBehaviour
{
    public Player hero;
    public Camera follow;
    public Transform mist, arcade;
    private Entity_Health life;
    private static readonly Vector2[] Banks = {
        new(5, -4), new(17, -4), new(24, -4), new(44, -3),
        new(51, -3), new(72, -4), new(79, -4), new(99, -4)
    };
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
        if (hero.rb.simulated && hero.rb.position.y < -6.2f) hero.ReturnToShore(Banks, .15f);
    }

    private void LateUpdate()
    {
        Vector3 travel = follow.transform.position;
        travel.z = 0;
        mist.position = mistStart + new Vector3(travel.x * .96f, travel.y * .9f);
        arcade.position = arcadeStart + new Vector3(travel.x * .7f, travel.y * .32f);
    }
}