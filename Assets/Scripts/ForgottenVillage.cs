using UnityEngine;

public class ForgottenVillage : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private GameObject gate;
    [SerializeField] private Animator[] flames = System.Array.Empty<Animator>();

    private string notice;
    private float noticeUntil;

    private void Start()
    {
        player.GetComponent<MapObjective>().SetGate(gate.transform);
        // Offset the loops so adjacent fires flicker independently.
        for (int i = 0; i < flames.Length; i++)
        {
            var flame = flames[i];
            if (flame && flame.isActiveAndEnabled)
                flame.Play(0, 0, Mathf.Repeat(i * 0.37f, 1f));
        }

        foreach (var guard in GetComponentsInChildren<Enemy>())
            guard.HandleFlip(-1);

        Announce("Forgotten Village");
    }

    private void Announce(string message)
    {
        notice = message;
        noticeUntil = Time.time + 2.5f;
    }

    private void OnGUI()
    {
        if (GameMenu.Paused || Time.time >= noticeUntil || string.IsNullOrEmpty(notice))
            return;

        float width = Mathf.Min(360, Screen.width);
        GUI.Box(new Rect((Screen.width - width) / 2, 24, width, 30), notice);
    }
}
