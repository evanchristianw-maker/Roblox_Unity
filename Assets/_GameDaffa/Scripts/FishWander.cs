
using UnityEngine;

public class FishWander : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Kecepatan ikan berenang normal.")]
    public float moveSpeed = 2f;

    [Tooltip("Kecepatan ikan ketika menghindari Player.")]
    public float fleeSpeed = 3.5f;

    [Tooltip("Waktu untuk menentukan arah baru.")]
    public float changeDirectionTime = 2f;

    [Header("Player Detection")]
    [Tooltip("Jarak ikan mulai menghindari Player.")]
    public float fleeDistance = 3f;

    [Header("Movement Area")]
    public float minX = -8f;
    public float maxX = 8f;
    public float minY = -4f;
    public float maxY = 4f;

    private Vector2 targetPosition;
    private float timer;

    private Transform player;
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        // Mengambil komponen SpriteRenderer.
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Mencari objek Player berdasarkan Tag.
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
        {
            player = playerObject.transform;
        }

        // Menentukan target awal ikan.
        SetNewTarget();
    }

    private void Update()
    {
        // Ikan tidak bergerak sebelum tombol PLAY ditekan.
        if (!GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f)
        {
            return;
        }

        Vector2 currentPosition = transform.position;

        // Memeriksa jarak antara ikan dan Player.
        if (player != null &&
            Vector2.Distance(currentPosition, player.position)
            <= fleeDistance)
        {
            // Menghitung arah untuk menjauhi Player.
            Vector2 direction =
                (currentPosition - (Vector2)player.position).normalized;

            targetPosition = currentPosition + direction * 5f;

            // Membatasi pergerakan ikan di arena.
            targetPosition.x =
                Mathf.Clamp(targetPosition.x, minX, maxX);

            targetPosition.y =
                Mathf.Clamp(targetPosition.y, minY, maxY);

            // Menggerakkan ikan menjauhi Player.
            transform.position = Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                fleeSpeed * Time.deltaTime
            );
        }
        else
        {
            // Menggerakkan ikan secara bebas.
            timer += Time.deltaTime;

            transform.position = Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                moveSpeed * Time.deltaTime
            );

            // Menentukan arah baru jika waktunya habis
            // atau ikan sudah mencapai target.
            if (timer >= changeDirectionTime ||
                Vector2.Distance(currentPosition, targetPosition) < 0.1f)
            {
                SetNewTarget();
            }
        }

        // Mengatur arah hadap sprite ikan.
        if (spriteRenderer != null)
        {
            float directionX =
                targetPosition.x - currentPosition.x;

            if (directionX < 0)
            {
                spriteRenderer.flipX = true;
            }
            else if (directionX > 0)
            {
                spriteRenderer.flipX = false;
            }
        }
    }

    // Menentukan posisi tujuan baru secara acak.
    private void SetNewTarget()
    {
        targetPosition = new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY)
        );

        timer = 0f;
    }
}
