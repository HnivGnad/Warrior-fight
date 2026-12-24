using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Boss maps require the boss kill. Interludes require every patrol to fall.
[DefaultExecutionOrder(-50)]
public sealed class MapObjective : MonoBehaviour
{
    private Player hero;
    private Entity_Health health;
    private Collider2D body;
    private string destination;
    private Vector2 threshold;
    private bool hasGate, loading;
    private Image banner;
    private Text label;
    private float announceUntil;
    private int remaining;
    private bool atGate, clearPatrols;
    private Camera follow;
    public bool Complete { get; private set; }

    private void Start()
    {
        hero = GetComponent<Player>();
        Chest.PlaceEvolutionChest(hero);
        health = GetComponent<Entity_Health>();
        body = GetComponent<Collider2D>();
        int next = Campaign.Map + 1;
        if (next < Campaign.Names.Length) destination = "[ W ]   " + Campaign.Names[next];
        clearPatrols = Campaign.RequiresPatrolClear;
        foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
        {
            if (enemy.gameObject.scene != gameObject.scene || (!clearPatrols && !enemy.IsBoss)) continue;
            var life = enemy.GetComponent<Enemy_Health>();
            if (life.IsDead) continue;
            remaining++;
            life.Died += TargetDied;
        }
    }

    public void SetGate(Transform entrance)
    {
        // Art pivots differ. Anchor interaction at the walkable floor below the arch.
        float x = entrance.position.x;
        foreach (var hit in Physics2D.RaycastAll(new Vector2(x, entrance.position.y + 1),
                     Vector2.down, 16, GetComponent<Player>().whatIsGround))
        {
            if (hit.collider.usedByEffector || hit.collider.isTrigger || hit.normal.y < .5f) continue;
            threshold = hit.point;
            hasGate = true;
            return;
        }
        Debug.LogError("No floor beneath " + entrance.name, entrance);
    }

    private void TargetDied()
    {
        if (Complete || --remaining > 0) return;
        Complete = true;
        GameAudio.Play("Win");
        announceUntil = Time.time + 4;
    }

    private void Update()
    {
        if (loading || health.IsDead || GameMenu.Paused || Time.timeScale == 0 || !hero.rb.simulated)
        {
            Show(null);
            return;
        }

        bool near = hasGate && Mathf.Abs(body.bounds.center.x - threshold.x) <= 1.65f &&
            Mathf.Abs(body.bounds.min.y - threshold.y) < .45f && hero.CanCast;
        atGate = near;
        if (near && Complete && destination != null)
        {
            Show(destination);
            if (Keyboard.current != null && Keyboard.current.wKey.wasPressedThisFrame)
            {
                loading = true;
                hero.Skills.ResetSequence();
                GameAudio.Play("Select");
                Campaign.Advance();
            }
        }
        else if (near) Show(clearPatrols ? $"Còn {remaining} kẻ địch" : "Hạ boss để mở cổng");
        else if (Time.time < announceUntil)
            Show(hasGate ? "Cổng đã mở  ·  Đến gần và nhấn W" : "Đã hoàn thành Emberfall Foundry");
        else Show(null);
    }

    private void LateUpdate()
    {
        if (!banner || !banner.gameObject.activeSelf) return;
        var rect = banner.rectTransform;
        var pos = new Vector2(.5f,1);
        if (atGate)
        {
            if (!follow) follow = Camera.main;
            if (follow)
            {
                pos = follow.WorldToViewportPoint(threshold + Vector2.up * 4.5f);
                pos.x = Mathf.Clamp(pos.x,.16f,.84f);
                pos.y = Mathf.Clamp(pos.y,.2f,.92f);
            }
        }
        rect.anchorMin = rect.anchorMax = pos;
    }

    private void Show(string message)
    {
        if (message == null)
        {
            if (banner) banner.gameObject.SetActive(false);
            return;
        }
        if (!banner)
        {
            var canvas = new GameObject("Map objective", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 12;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            banner = PlayerStatusPanel.Box(canvas.transform, 0, 0, 392, 38, new Color32(11,22,38,225));
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = banner.rectTransform.pivot = new Vector2(.5f,1);
            banner.rectTransform.anchoredPosition = new Vector2(0,-24);
            label = PlayerStatusPanel.Label(banner.transform,"",0,0,392,38,19,new Color32(255,207,114,255),true,true);
        }
        banner.gameObject.SetActive(true);
        label.text = message;
    }
}
