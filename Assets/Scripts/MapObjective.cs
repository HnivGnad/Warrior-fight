using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// One roster per scene. Keep the boss reward flag independent from passage access.
public sealed class MapObjective : MonoBehaviour
{
    private readonly HashSet<Enemy_Health> remaining = new();
    private bool bossDown;
    private int map;
    private Text label;
    private Image banner;
    private float until;
    private int shownCount = -1, shownSide;
    public bool Complete { get; private set; }

    private void Start()
    {
        map = Campaign.Map;
        foreach (var health in FindObjectsByType<Enemy_Health>(FindObjectsSortMode.None))
        {
            if (health.gameObject.scene != gameObject.scene) continue;
            var enemy = health.GetComponent<Enemy>();
            if (enemy is FallenCaptain or HollowWarden or NautilusRegent)
            {
                health.Died += BossDied;
                continue;
            }
            remaining.Add(health);
            health.Died += () => Defeated(health);
        }
        Check(false);
    }

    private void BossDied()
    {
        bossDown = true;
        Check(true);
    }

    private void Defeated(Enemy_Health health)
    {
        if (!remaining.Remove(health)) return;
        Check(true);
    }

    private void Check(bool playSound)
    {
        if (!bossDown || remaining.Count != 0 || Complete) return;
        Complete = true;
        if (playSound) GameAudio.Play("Win");
        until = Time.time + 4;
    }

    private void Update()
    {
        if (!bossDown || Time.timeScale == 0 || (Complete && Time.time >= until))
        {
            if (banner) banner.enabled = label.enabled = false;
            return;
        }

        float closest = float.MaxValue, direction = 0;
        foreach (var target in remaining)
        {
            if (!target) continue;
            float dx = target.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) >= closest) continue;
            closest = Mathf.Abs(dx);
            direction = dx;
        }
        if (!banner)
        {
            var canvas = new GameObject("Map objective", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 12;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            banner = PlayerStatusPanel.Box(canvas.transform, 0, 0, 318, 38, new Color32(11,22,38,225));
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = banner.rectTransform.pivot = new Vector2(.5f,1);
            banner.rectTransform.anchoredPosition = new Vector2(0,-24);
            label = PlayerStatusPanel.Label(banner.transform,"",0,0,318,38,19,new Color32(255,207,114,255),true,true);
        }
        banner.enabled = label.enabled = true;
        int side = closest < 1 ? 0 : direction < 0 ? -1 : 1;
        if (shownCount == remaining.Count && shownSide == side) return;
        shownCount = remaining.Count;
        shownSide = side;
        if (Complete)
            label.text = map switch
            {
                0 => "Cổng làng đã mở",
                1 => "Cổng rừng đã mở",
                _ => "Hoàn thành Sunken Ruins"
            };
        else
            label.text = $"Còn {shownCount} địch  ·  {(side == 0 ? "Gần đây" : side < 0 ? "Bên trái" : "Bên phải")}";
    }
}
