using UnityEngine;

// Script untuk mengatur gerak ikan: berenang acak di dalam arena
// dan menjauh ketika Player mendekat.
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
    public float minX = -8f; // Batas kiri arena.
    public float maxX = 8f;  // Batas kanan arena.
    public float minY = -4f; // Batas bawah arena.
    public float maxY = 4f;  // Batas atas arena.

    private Vector2 targetPosition; // Posisi tujuan ikan saat ini.
    private float timer;            // Penghitung waktu untuk ganti arah.

    private Transform player;              // Referensi posisi Player.
    private SpriteRenderer spriteRenderer; // Untuk membalik arah hadap sprite.

    // Dipanggil sekali sebelum Update pertama.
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

    // Dipanggil setiap frame.
    private void Update()
    {
        // Ikan tidak bergerak sebelum tombol PLAY ditekan.
        if (!GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f)
        {
            return;
        }

        // Posisi ikan saat ini.
        Vector2 currentPosition = transform.position;

        // Memeriksa jarak antara ikan dan Player.
        if (player != null &&
            Vector2.Distance(currentPosition, player.position)
            <= fleeDistance)
        {
            // Menghitung arah untuk menjauhi Player.
            // normalized membuat panjang arah menjadi 1.
            Vector2 direction =
                (currentPosition - (Vector2)player.position).normalized;

            // Target kabur berada 5 unit ke arah menjauhi Player.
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
            // Nilai negatif berarti tujuan di kiri, positif berarti di kanan.
            float directionX =
                targetPosition.x - currentPosition.x;

            // flipX = true membalik sprite secara horizontal.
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

        // Mengulang hitungan waktu dari nol.
        timer = 0f;
    }
}