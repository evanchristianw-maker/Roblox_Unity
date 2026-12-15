using UnityEngine;

public class Asteroid : MonoBehaviour
{
    private enum MoveType { Straight, Diagonal, ZigZag }

    [Header("Ukuran")]
    [SerializeField] private float minSize = 0.6f;
    [SerializeField] private float maxSize = 1.3f;

    [Header("Zig-zag")]
    [SerializeField] private float zigZagAmplitude = 1.5f;
    [SerializeField] private float zigZagFrequency = 2.5f;

    private float speed = 3f;
    private float rotationSpeed;
    private float killY;

    private MoveType moveType = MoveType.Straight;
    private float driftX;
    private float startX;
    private float phase;
    private float age;
    private float minX, maxX;

    // Dipanggil oleh spawner. difficulty: 0 (awal) sampai 1 (paling sulit)
    public void Init(float newSpeed, float difficulty)
    {
        speed = newSpeed;
        startX = transform.position.x;

        float zigChance = Mathf.Lerp(0f, 0.3f, difficulty);
        float diagChance = Mathf.Lerp(0.15f, 0.35f, difficulty);
        float roll = Random.value;

        if (roll < zigChance)
        {
            moveType = MoveType.ZigZag;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }
        else if (roll < zigChance + diagChance)
        {
            moveType = MoveType.Diagonal;
            float camCenter = Camera.main.transform.position.x;
            float dir = startX > camCenter ? -1f : 1f; // miring ke arah tengah layar
            driftX = dir * speed * Random.Range(0.2f, 0.5f);
        }
    }

    private void Start()
    {
        rotationSpeed = Random.Range(-120f, 120f);
        transform.localScale = Vector3.one * Random.Range(minSize, maxSize);

        Camera cam = Camera.main;
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        killY = cam.transform.position.y - h - 2f;
        minX = cam.transform.position.x - w - 3f;
        maxX = cam.transform.position.x + w + 3f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;

        Vector3 pos = transform.position;
        pos.y -= speed * dt;

        if (moveType == MoveType.Diagonal)
        {
            pos.x += driftX * dt;
        }
        else if (moveType == MoveType.ZigZag)
        {
            pos.x = startX + Mathf.Sin(age * zigZagFrequency + phase) * zigZagAmplitude;
        }

        transform.position = pos;
        transform.Rotate(0f, 0f, rotationSpeed * dt);

        if (pos.y < killY)
        {
            if (GameManager.Instance != null) GameManager.Instance.AddScore(5); // bonus berhasil menghindar
            Destroy(gameObject);
        }
        else if (pos.x < minX || pos.x > maxX)
        {
            Destroy(gameObject); // keluar dari samping layar
        }
    }
}