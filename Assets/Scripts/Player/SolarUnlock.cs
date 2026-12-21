using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using static PlayerStatusPanel;

public sealed class SolarUnlock : MonoBehaviour
{
    private SolarPixels art;
    private ZenithPixels evolution;
    private Player hero;
    private SpriteRenderer sparks;

    private bool waitForBook;
    public static void Show(Player player, bool withBook)
    {
        var root = new GameObject("Nhật Thực", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var notice = root.AddComponent<SolarUnlock>();
        notice.hero = player;
        notice.waitForBook = withBook;
    }

    private IEnumerator Start()
    {
        if (waitForBook) yield return new WaitForSeconds(4f);
        if (!hero) { Destroy(gameObject); yield break; }

        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 75;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var panel = Box(transform, 0, 0, 432, 90, new Color32(14, 14, 32, 245)).rectTransform;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(.5f, 1);
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var gold = new Color32(255, 194, 71, 255);
        var ivory = new Color32(255, 245, 209, 255);
        Box(panel, 4, 4, 424, 82, new Color32(57, 27, 46, 255));
        for (int i = 0; i < 2; i++)
        {
            Box(panel, 12, 4 + 79*i, 408, 3, gold);
            Box(panel, 4 + 421*i, 12, 3, 66, gold);
            Box(panel, 3 + 416*i, 39, 10, 10, ivory).rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        art = new SolarPixels();
        Box(panel, 20, 13, 64, 64, Color.white).sprite = art.Icon;
        int tier = hero.Solar.Tier;
        string title = tier == 3 ? "TIẾN HÓA · THIÊN PHẠT" : $"NHẬT THỰC · {tier}/3 MẢNH";
        Label(panel, title, 85, 11, 323, 36, 23, gold, true, true);
        Label(panel, "W → S → U    ·    A/D đổi hướng khi tụ", 85, 45, 323, 30, 17, ivory, false, true);

        sparks = new GameObject("Three seals").AddComponent<SpriteRenderer>();
        sparks.transform.SetParent(hero.transform, false);
        sparks.transform.rotation = Quaternion.identity;
        if (tier == 3) evolution = new ZenithPixels();
        sparks.sprite = evolution?.Sprite ?? art.Front;
        sparks.sortingLayerName = "Player";
        sparks.sortingOrder = 15;
        GameAudio.Play(tier == 3 ? "ZenithAwaken" : "SolarReady", .83f);
        float start = Time.time;
        int frame = -1;
        while (hero && Time.time - start < 3.5f)
        {
            float age = Time.time - start;
            group.alpha = Mathf.Clamp01((age - .32f) * 6) * Mathf.Clamp01((3.5f - age) * 4);
            panel.anchoredPosition = new Vector2(0, -Mathf.Round(14 + 26 * group.alpha));
            sparks.enabled = age < (tier == 3 ? 2.7f : 1.65f);
            if (sparks.enabled)
            {
                sparks.transform.rotation = Quaternion.identity;
                sparks.transform.position = hero.transform.position + Vector3.up * (tier == 3 ? 3.1f : 1.85f);
                int next = (int)(age * 30);
                if (next != frame)
                {
                    if (tier == 3) evolution.Evolve(age);
                    else art.DrawUnlock(age, tier);
                    frame = next;
                }
            }
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (sparks) Destroy(sparks.gameObject);
        evolution?.Dispose();
        art?.Dispose();
    }
}
