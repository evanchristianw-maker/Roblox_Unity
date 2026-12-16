using UnityEngine;

// Script untuk ikan busuk: bergerak horizontal dan membuat
// Player melambat ketika tersentuh.
public class RottenFishAI : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Kecepatan pergerakan ikan busuk.")]
    public float moveSpeed = 1.5f;

    [Tooltip("Arah sprite ikan menghadap ke kanan secara default.")]
    public bool spriteFacesRight = true;

    private int moveDirection = 1; // Arah gerak: 1 = kanan, -1 = kiri.
    private bool hasHitPlayer;     // Mencegah efek diberikan lebih dari sekali.

    private SpriteRenderer spriteRenderer; // Untuk membalik arah hadap sprite.

    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        UpdateSpriteDirection();
    }

    // Dipanggil setiap frame.
    private void Update()
    {
        // Ikan tidak bergerak saat waktu permainan berhenti.
        if (Time.timeScale == 0f)
            return;

        // Bergerak horizontal menggunakan koordinat dunia.
        transform.position += Vector3.right *
            moveDirection *
            moveSpeed *
            Time.deltaTime;
    }

    // Mengatur arah pergerakan dari RottenFishSpawner.
    public void SetDirection(int direction)
    {
        // Nilai 0 atau positif menjadi kanan, negatif menjadi kiri.
        moveDirection = direction >= 0 ? 1 : -1;

        UpdateSpriteDirection();
    }

    // Menyesuaikan arah sprite dengan arah pergerakan.
    private void UpdateSpriteDirection()
    {
        // Ambil SpriteRenderer jika belum tersedia,
        // misalnya saat SetDirection dipanggil sebelum Start.
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            return;

        bool movingRight = moveDirection > 0;

        // Sprite dibalik jika arah gerak berlawanan dengan arah hadap aslinya.
        spriteRenderer.flipX =
            spriteFacesRight ? !movingRight : movingRight;
    }

    // Dipanggil saat ada Collider2D masuk ke area trigger ikan.
    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerCollision(other);
    }

    // Dipanggil selama Collider2D masih berada di area trigger.
    // Berguna jika perisai Player habis saat masih bersentuhan.
    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPlayerCollision(other);
    }

    // Memeriksa tabrakan dengan Player.
    private void CheckPlayerCollision(Collider2D other)
    {
        if (hasHitPlayer)
            return;

        // Cari PlayerMovement pada objek yang disentuh atau induknya.
        PlayerMovement playerMovement =
            other.GetComponentInParent<PlayerMovement>();

        if (playerMovement == null)
            return;

        // Pastikan objek tersebut memiliki Tag "Player".
        if (!playerMovement.CompareTag("Player"))
            return;

        // Memeriksa perlindungan Magic Shield.
        PlayerShield playerShield =
            playerMovement.GetComponent<PlayerShield>();

        if (playerShield != null && playerShield.IsProtected)
        {
            Debug.Log("PLAYER TERLINDUNGI MAGIC SHIELD!");
            return;
        }

        hasHitPlayer = true;

        // PlayerMovement mengurus Slow dan visual racun.
        playerMovement.ActivateSlowEffect();

        Debug.Log("PLAYER TERKENA IKAN BUSUK!");

        // Menghilangkan ikan busuk setelah mengenai Player.
        Destroy(gameObject);
    }
}