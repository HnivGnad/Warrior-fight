using UnityEngine;

[DefaultExecutionOrder(600)]
public sealed class ThornwoodOutskirts : MonoBehaviour
{
    public Player hero;
    public Transform gate;
    public SpriteRenderer sky, houses, grove, pool;
    public GameObject gateLight;
    private MapObjective objective;
    private Camera follow;
    private Entity_Health life;
    private float introUntil;
    private Texture2D opening;
    private Sprite aperture;

    private void Start()
    {
        follow = Camera.main;
        life = hero.GetComponent<Entity_Health>();
        objective = hero.GetComponent<MapObjective>();
        objective.SetGate(gate);
        foreach (var guard in GetComponentsInChildren<Enemy>())
            if (!(guard is ForestEnemy)) guard.HandleFlip(-1);
        introUntil = Time.time + 2.5f;
    }

    private void Update()
    {
        if (GameMenu.Paused || life.IsDead) return;
        if (hero.rb.position.y < -12) life.FallOutOfMap();
        if (objective.Complete && !aperture) OpenGate();
    }

    private void OpenGate()
    {
        // Mask only the iron grille inside RootGate's stone arch (source pixels).
        const int width = 70, height = 111;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            float dy = Mathf.Max(0, y - 75);
            for (int x = 0; x < width; x++)
                if ((x-35)*(x-35) + dy*dy <= 35*35)
                    pixels[x+y*width] = new Color32(255,255,255,255);
        }
        opening = new Texture2D(width,height,TextureFormat.RGBA32,false) { filterMode = FilterMode.Point };
        opening.SetPixels32(pixels);
        opening.Apply(false,true);
        var door = gate.GetComponent<SpriteRenderer>();
        var ppu = door.sprite.pixelsPerUnit;
        aperture = Sprite.Create(opening,new Rect(0,0,width,height),new Vector2(.5f,0),ppu,0,SpriteMeshType.FullRect);
        var mask = new GameObject("Arch opening").AddComponent<SpriteMask>();
        mask.transform.SetParent(gate,false);
        mask.transform.localPosition = new Vector3(15,-151,0)/ppu;
        mask.sprite = aperture;
        door.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
        gateLight.SetActive(true);
    }

    private void OnDestroy()
    {
        if (aperture) Destroy(aperture);
        if (opening) Destroy(opening);
    }

    private void LateUpdate()
    {
        Vector3 cam = follow.transform.position;
        float travel = Mathf.InverseLerp(9, 162, cam.x);
        float forest = Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,59,cam.x));
        float height = Mathf.Max(21, 2 * follow.orthographicSize);
        float width = Mathf.Max(44, height * follow.aspect);
        // Keep the two moons aligned during the crossfade, even on wide displays.
        float drift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(42,87,cam.x));
        float moon = Mathf.Lerp(-4.8f, 3.2f, drift) - travel * 5;
        float y = cam.y + 2.8f;
        Place(sky, cam.x + moon + .1625f * width, y - .2667f * width * .5625f, width, 1-forest);
        float span = width + 15;
        Place(grove, cam.x + moon - .052f * span, y - .224f * span * .5625f, span, 1);
        Place(houses, cam.x - travel * 7, cam.y - 7, width + 14, 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,70,cam.x)));
        pool.transform.position = new Vector3(74, -9.2f + Mathf.Sin(Time.time * 1.4f) * .055f, 0);
    }

    private static void Place(SpriteRenderer layer, float x, float y, float width, float opacity)
    {
        layer.transform.position = new Vector3(x,y,0);
        layer.transform.localScale = Vector3.one * (width / layer.sprite.bounds.size.x);
        layer.color = new Color(1,1,1,opacity);
    }

    private void OnGUI()
    {
        if (!GameMenu.Paused && Time.time < introUntil)
            GUI.Box(new Rect((Screen.width-360)/2,24,360,30),"Thornwood Outskirts");
    }
}