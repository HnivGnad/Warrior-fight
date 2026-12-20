using UnityEngine;

[DefaultExecutionOrder(500)]
public class SunkenRuins : MonoBehaviour
{
    public Player hero;
    public Camera follow;
    public Transform mist, arcade;
    public Vector2[] checkpoints;
    private Vector3 mistStart, arcadeStart;
    private int safeIsland;
    private float retryAt;

    private void OnEnable() => Player.OnPlayerDeath += OnDefeat;
    private void OnDisable() => Player.OnPlayerDeath -= OnDefeat;

    private void OnDefeat() => retryAt = Time.time + 1.5f;

    private void Awake()
    {
        mistStart = mist.position;
        safeIsland = Mathf.Clamp(Campaign.Point,0,checkpoints.Length-1);
        arcadeStart = arcade.position;
    }

    private void Start()
    {
        if (!Campaign.Active || checkpoints.Length == 0) return;
        hero.rb.position = checkpoints[safeIsland];
        hero.transform.position = checkpoints[safeIsland];
    }

    private void Update()
    {
        Vector2 position = hero.rb.position;
        if (retryAt > Time.time) return;
        if (retryAt > 0 || position.y < -6.2f)
        {
            retryAt = 0;
            hero.Respawn(checkpoints[safeIsland]);
            GameAudio.Play("Revive");
            foreach (var bubble in FindObjectsByType<TideBubble>(FindObjectsSortMode.None))
                Destroy(bubble.gameObject);
            foreach (var enemy in FindObjectsByType<RuinsEnemy>(FindObjectsSortMode.None))
                enemy.ReturnHome();

            return;
        }

        if (hero.groundDetect && safeIsland + 1 < checkpoints.Length &&
            position.x >= checkpoints[safeIsland + 1].x)
            Campaign.SavePoint(++safeIsland);
    }

    private void LateUpdate()
    {
        Vector3 travel = follow.transform.position;
        travel.z = 0;
        mist.position = mistStart + new Vector3(travel.x * .96f, travel.y * .9f);
        arcade.position = arcadeStart + new Vector3(travel.x * .7f, travel.y * .32f);
    }
}