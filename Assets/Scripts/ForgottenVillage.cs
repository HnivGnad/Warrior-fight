using UnityEngine;
using UnityEngine.SceneManagement;

public class ForgottenVillage : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private GameObject gate;
    [SerializeField] private Transform exit;
    [SerializeField] private Animator[] flames = System.Array.Empty<Animator>();

    private Entity_Health health;
    private MapObjective objective;
    private string notice;
    private float noticeUntil;

    private void Start()
    {
        objective = player.GetComponent<MapObjective>();
        health = player.GetComponent<Entity_Health>();
        // Offset the loops so adjacent fires flicker independently.
        for (int i = 0; i < flames.Length; i++)
            flames[i].Play(0, 0, Mathf.Repeat(i * 0.37f, 1f));

        foreach (var guard in GetComponentsInChildren<Enemy>())
            guard.HandleFlip(-1);

        Announce("Forgotten Village");
    }

    public void OpenSupplyChest()
    {
        if (health.IsDead)
            return;

        health.RestoreFullHealth();
        Announce("Đã hồi đầy máu");
    }

    private void Update()
    {
        if (health.IsDead)
            return;

        if (!objective.Complete)
        {
            if (!gate.activeSelf) gate.SetActive(true);
            return;
        }
        if (gate.activeSelf) gate.SetActive(false);

        if (!gate.activeSelf && player.transform.position.x >= exit.position.x)
        {
            enabled = false;
            SceneManager.LoadSceneAsync("WhisperingForest");
        }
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
