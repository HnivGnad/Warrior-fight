using UnityEngine;

[DefaultExecutionOrder(500)]
public sealed class EmberfallFoundry : MonoBehaviour
{
    public Player hero;
    public Camera follow;
    public Transform skyline, arches, lava;
    public Sprite smoke;
    private Entity_Health life;
    private static readonly Vector2[] Banks = {
        new(6, -4), new(20, -3), new(32, -3), new(52, -4),
        new(59, -4), new(74, -3), new(88, -3), new(108, -4)
    };
    private Collider2D body;
    private readonly SpriteRenderer[] plumes = new SpriteRenderer[20];
    private float start;

    void Start()
    {
        life = hero.GetComponent<Entity_Health>();
        body = hero.GetComponent<Collider2D>();
        start = WorldClock.Now;
        for (int i = 0; i < plumes.Length; i++)
        {
            var puff = new GameObject("Chimney smoke").AddComponent<SpriteRenderer>();
            puff.transform.SetParent(skyline, false);
            puff.sortingLayerName = "Background";
            puff.sortingOrder = -18;
            puff.sprite = smoke;
            plumes[i] = puff;
        }
    }

    void LateUpdate()
    {
        float time = WorldClock.Now - start;
        Vector3 cameraPos = follow.transform.position;
        cameraPos.z = 0;
        float progress = Mathf.InverseLerp(9, 117, cameraPos.x);
        float width = Mathf.Max(34, 2 * follow.orthographicSize * follow.aspect + 6);
        skyline.localScale = new Vector3(width / 32, 1, 1);
        skyline.position = cameraPos + new Vector3(Mathf.Lerp(1.5f,-2.8f,progress), 0.6f - cameraPos.y * .1f);
        arches.position = new Vector3(cameraPos.x * .68f, cameraPos.y * .62f - 3.4f);
        lava.position = new Vector3(Mathf.Repeat(Mathf.Floor(time * 9) / 16, 8), -6.2f);
        if (!GameMenu.Paused && !life.IsDead && hero.rb.simulated && body.bounds.min.y <= lava.position.y)
            hero.ReturnToShore(Banks, .25f);

        // Local coordinates keep the smoke attached even on ultrawide displays.
        for (int i = 0; i < plumes.Length; i++)
        {
            bool near = i < 10;
            float t = Mathf.Repeat(time / (near ? 5.4f : 4.2f) + i * .1f, 1);
            float scale = near ? 1 : .68f;
            float x = (near ? -3.38f : -2.26f) + scale * 4.8f * t * t;
            float y = (near ? 5.07f : 4.32f) + scale * (3.8f * t - 1.3f * t * t + .08f * Mathf.Sin(13*t+i));
            var puff = plumes[i];
            puff.transform.localPosition = new Vector3(Mathf.Round(x*24)/24, Mathf.Round(y*24)/24);
            puff.transform.localScale = Vector3.one * (scale * (.32f + 1.52f*t));
            puff.color = new Color(.25f,.17f,.34f, .23f * (1-t) * Mathf.Clamp01(t*12));
        }
    }
}

