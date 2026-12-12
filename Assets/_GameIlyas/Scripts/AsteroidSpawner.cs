using UnityEngine;

public class AsteroidSpawner : MonoBehaviour
{
    [SerializeField] private GameObject asteroidPrefab;

    [Header("Kesulitan")]
    [SerializeField] private float startInterval = 1.2f;
    [SerializeField] private float minInterval = 0.35f;
    [SerializeField] private float startSpeed = 3f;
    [SerializeField] private float maxSpeed = 9f;
    [SerializeField] private float timeToMaxDifficulty = 60f;

    private float timer = 1f;
    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
    }

    private void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.IsGameOver) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            float t = Mathf.Clamp01(GameManager.Instance.PlayTime / timeToMaxDifficulty);
            SpawnAsteroid(t);
            timer = Mathf.Lerp(startInterval, minInterval, t);
        }
    }

    private void SpawnAsteroid(float difficulty)
    {
        Vector2 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector2 topRight = cam.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        float x = Random.Range(bottomLeft.x + 0.5f, topRight.x - 0.5f);
        Vector3 spawnPos = new Vector3(x, topRight.y + 1.5f, 0f);

        GameObject obj = Instantiate(asteroidPrefab, spawnPos, Quaternion.identity);
        float speed = Mathf.Lerp(startSpeed, maxSpeed, difficulty) * Random.Range(0.8f, 1.2f);
        obj.GetComponent<Asteroid>().Init(speed, difficulty);
    }
}