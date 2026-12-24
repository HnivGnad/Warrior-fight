using UnityEngine;

[DefaultExecutionOrder(600)]
public sealed class ObsidianDepths : MonoBehaviour
{
    public Player hero;
    public Transform gate, water, lava, ceiling;
    public SpriteRenderer mist, bell, arcade;
    public GameObject beacon;
    public Vector2[] banks;
    public SpriteRenderer[] steam;
    public SpriteRenderer[] torches;
    public Sprite[] flames;

    private Camera follow;
    private MapObjective objective;
    private Entity_Health life;
    private Collider2D body;
    private float start;

    private void Start()
    {
        follow = Camera.main;
        life = hero.GetComponent<Entity_Health>();
        body = hero.GetComponent<Collider2D>();
        objective = hero.GetComponent<MapObjective>();
        objective.SetGate(gate);
        start = WorldClock.Now;
    }

    private void FixedUpdate()
    {
        if (life.IsDead || !hero.rb.simulated || GameMenu.Paused) return;
        var feet = body.bounds.min.y;
        float x = body.bounds.center.x;
        bool hot = x >= 96;
        if (feet > (hot ? lava : water).position.y) return;
        var nearest = banks[0];
        foreach (var bank in banks)
            if (Mathf.Abs(x - bank.x) < Mathf.Abs(x - nearest.x)) nearest = bank;
        hero.ReturnToShore(nearest, hot ? .2f : .1f);
    }

    private void LateUpdate()
    {
        if (!follow) return;
        if (beacon.activeSelf != objective.Complete) beacon.SetActive(objective.Complete);
        var cam = follow.transform.position;
        float time = WorldClock.Now - start;
        float progress = Mathf.InverseLerp(10, 170, cam.x);
        float heat = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(35, 165, cam.x));
        float width = Mathf.Max(38, 2 * follow.orthographicSize * follow.aspect + 9);
        Place(mist, cam.x + 4 - 8 * progress, cam.y - 1, width, 1);
        Place(bell, cam.x + 4 - 8 * progress, cam.y - 1, width, heat);
        Place(arcade, cam.x + 6 - 12 * progress, cam.y - 2, width + 5, .54f * (1 - heat));
        ceiling.position = new Vector3(cam.x * .16f, cam.y + 8.5f);
        water.position = new Vector3(Mathf.Repeat(time * .35f, 10), -5.65f + .05f * Mathf.Sin(time * 2));
        lava.position = new Vector3(Mathf.Repeat(Mathf.Floor(time * 9) / 16, 8), -5.8f);
        for (int i = 0; i < steam.Length; i++)
        {
            var puff = steam[i];
            float u = Mathf.Repeat(time * .22f + i * .167f + i / 6 * .39f, 1);
            puff.transform.localPosition = new Vector3(.6f * Mathf.Sin(6 * u + i / 6), u * 6);
            puff.transform.localScale = Vector3.one * (.7f + 2f * u);
            puff.color = new Color(1, 1, 1, .082f * Mathf.Sin(u * Mathf.PI));
        }
        for (int i = 0; i < torches.Length; i++)
            torches[i].sprite = flames[((int)(time * 10) + i) % flames.Length];
    }

    private static void Place(SpriteRenderer view, float x, float y, float width, float opacity)
    {
        view.transform.position = new Vector3(x,y,0);
        view.transform.localScale = Vector3.one * (width / view.sprite.bounds.size.x);
        view.color = new Color(.65f,.65f,.75f,opacity);
    }

    private void OnGUI()
    {
        if (!GameMenu.Paused && WorldClock.Now - start < 2.5f)
            GUI.Box(new Rect((Screen.width-360)/2,24,360,30),"Obsidian Depths");
    }
}
