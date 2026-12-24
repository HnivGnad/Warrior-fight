using UnityEngine;

[DefaultExecutionOrder(600)]
public sealed class FloodedGrove : MonoBehaviour
{
    public Player hero;
    public Transform gate;
    public SpriteRenderer forest, mist, arcade;
    public Transform water, ripples;
    public GameObject beacon;
    public Vector2[] banks;
    private Camera follow;
    private MapObjective objective;
    private Entity_Health life;
    private float introUntil;

    private void Start()
    {
        follow = Camera.main;
        life = hero.GetComponent<Entity_Health>();
        objective = hero.GetComponent<MapObjective>();
        objective.SetGate(gate);
        introUntil = Time.time + 2.5f;
    }

    private void FixedUpdate()
    {
        if (!life || life.IsDead || !hero.rb.simulated || hero.rb.position.y >= -6.1f) return;
        float x = hero.rb.position.x;
        var nearest = banks[0];
        foreach (var bank in banks)
            if (Mathf.Abs(x - bank.x) < Mathf.Abs(x - nearest.x)) nearest = bank;
        hero.ReturnToShore(nearest);
    }

    private void LateUpdate()
    {
        if (!follow) return;
        if (beacon.activeSelf != objective.Complete) beacon.SetActive(objective.Complete);
        var cam = follow.transform.position;
        float progress = Mathf.InverseLerp(10, 170, cam.x);
        float fade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(28, 171, cam.x));
        float width = Mathf.Max(47, 2 * follow.orthographicSize * follow.aspect + 16);
        Place(forest, cam.x + 1 - 7 * progress, cam.y - 2.7f, width, 1);
        Place(mist, cam.x + 6 - 12 * progress, cam.y - 1, width, fade);
        Place(arcade, cam.x + 7 - 14 * progress, cam.y - 2, width, fade * .38f);

        float y = -5.6f + .055f * Mathf.Sin(Time.time * 1.5f);
        water.position = new Vector3(Mathf.Repeat(Time.time * .3f,10), y, 0);
        ripples.position = new Vector3(-Mathf.Repeat(Time.time * .7f,20), y + .12f, 0);
    }

    private static void Place(SpriteRenderer view, float x, float y, float width, float opacity)
    {
        view.transform.position = new Vector3(x,y,0);
        view.transform.localScale = Vector3.one * (width / view.sprite.bounds.size.x);
        view.color = new Color(1,1,1,opacity);
    }

    private void OnGUI()
    {
        if (!GameMenu.Paused && Time.time < introUntil)
            GUI.Box(new Rect((Screen.width-360)/2,24,360,30),"Flooded Grove");
    }
}