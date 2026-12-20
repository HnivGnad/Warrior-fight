using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ForgottenVillage : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private Transform[] checkpoints;
    [SerializeField] private Enemy_Health captain;
    [SerializeField] private GameObject gate;
    [SerializeField] private Transform exit;
    [SerializeField] private Animator[] flames = System.Array.Empty<Animator>();

    private Entity_Health health;
    private readonly Dictionary<Enemy, Vector2> guardPosts = new();
    private Vector2 spawn;
    private int nextCheckpoint;
    private string notice;
    private float noticeUntil;

    private void Start()
    {
        spawn = player.transform.position;
        nextCheckpoint = Mathf.Clamp(Campaign.Point,0,checkpoints.Length);
        if (nextCheckpoint > 0)
        {
            spawn = checkpoints[nextCheckpoint-1].position;
            player.rb.position = spawn;
            player.transform.position = spawn;
        }
        health = player.GetComponent<Entity_Health>();
        // Offset the loops so adjacent fires flicker independently.
        for (int i = 0; i < flames.Length; i++)
            flames[i].Play(0, 0, Mathf.Repeat(i * 0.37f, 1f));

        foreach (var guard in GetComponentsInChildren<Enemy>())
        {
            guardPosts.Add(guard, guard.transform.position);
            guard.HandleFlip(-1);
        }

        Announce("Forgotten Village");
    }

    private void OnEnable() => Player.OnPlayerDeath += OnDeath;
    private void OnDisable() => Player.OnPlayerDeath -= OnDeath;

    private void OnDeath() => StartCoroutine(ReturnToVillage());

    private IEnumerator ReturnToVillage()
    {
        yield return new WaitForSeconds(1.5f);
        foreach (var post in guardPosts)
        {
            Enemy guard = post.Key;
            if (!guard || guard.GetComponent<Enemy_Health>().IsDead)
                continue;

            guard.transform.position = post.Value;
            guard.rb.position = post.Value;
            guard.rb.linearVelocity = Vector2.zero;
            guard.HandleFlip(-1);
        }

        player.Respawn(spawn);
        GameAudio.Play("Revive");
        Physics2D.SyncTransforms();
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

        if (nextCheckpoint < checkpoints.Length)
        {
            Vector2 point = checkpoints[nextCheckpoint].position;
            if (player.transform.position.x >= point.x)
            {
                spawn = point;
                nextCheckpoint++;
                Campaign.SavePoint(nextCheckpoint);
                health.RestoreFullHealth();
                Announce("Đã lưu điểm hồi sinh");
            }
        }

        if (gate.activeSelf && (!captain || captain.IsDead))
        {
            gate.SetActive(false);
            Announce("Đã hạ Fallen Captain · Cổng làng đã mở");
        }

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
