using UnityEngine;

public class RottenFishAI : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Kecepatan berenang ikan busuk.")]
    public float moveSpeed = 1.5f;

    [Tooltip("Batas kiri arena.")]
    public float minX = -8f;

    [Tooltip("Batas kanan arena.")]
    public float maxX = 8f;

    [Header("Sprite Direction")]
    [Tooltip("Aktifkan jika sprite asli ikan menghadap ke kanan.")]
    public bool spriteFacesRight = false;

    [Header("Collision Settings")]
    [Tooltip("Mengaktifkan perlindungan Magic Shield.")]
    public bool respectMagicShield = true;

    private int moveDirection = 1;
    private bool hasHitPlayer;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        // Mengambil komponen Sprite Renderer pada ikan busuk.
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // Menghentikan pergerakan ketika permainan dijeda.
        if (Time.timeScale == 0f)
            return;

        // Menggerakkan ikan secara horizontal sesuai arah berenang.
        Vector3 movement = Vector3.right *
            moveDirection * moveSpeed * Time.deltaTime;

        transform.position += movement;

        // Menghilangkan ikan jika sudah melewati batas kanan arena.
        if (moveDirection > 0 && transform.position.x > maxX + 2f)
        {
            Destroy(gameObject);
        }

        // Menghilangkan ikan jika sudah melewati batas kiri arena.
        else if (moveDirection < 0 && transform.position.x < minX - 2f)
        {
            Destroy(gameObject);
        }
    }

    // Menentukan arah berenang ikan ketika dimunculkan Spawner.
    public void SetDirection(int direction)
    {
        moveDirection = direction;

        UpdateSpriteDirection();
    }

    // Menyesuaikan arah wajah ikan dengan arah berenangnya.
    private void UpdateSpriteDirection()
    {
        if (spriteRenderer == null)
            return;

        if (spriteFacesRight)
        {
            // Sprite asli menghadap kanan.
            spriteRenderer.flipX = moveDirection < 0;
        }
        else
        {
            // Sprite asli menghadap kiri.
            spriteRenderer.flipX = moveDirection > 0;
        }
    }

    // Mendeteksi ketika ikan busuk bersentuhan dengan Player.
    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerCollision(other);
    }

    // Memastikan tabrakan tetap terdeteksi selama bersentuhan.
    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPlayerCollision(other);
    }

    // Memproses tabrakan dan memberikan efek racun kepada Player.
    private void CheckPlayerCollision(Collider2D other)
    {
        // Mencegah efek diterapkan berkali-kali.
        if (hasHitPlayer)
            return;

        // Mengambil komponen PlayerMovement dari objek yang disentuh.
        PlayerMovement playerMovement =
            other.GetComponentInParent<PlayerMovement>();

        // Mengabaikan objek yang bukan Player.
        if (playerMovement == null)
            return;

        // Memastikan objek memiliki tag Player.
        if (!playerMovement.CompareTag("Player"))
            return;

        // Memeriksa apakah Player sedang dilindungi Magic Shield.
        if (respectMagicShield)
        {
            PlayerShield playerShield =
                playerMovement.GetComponent<PlayerShield>();

            if (playerShield != null && playerShield.IsProtected)
            {
                Debug.Log("PLAYER TERLINDUNGI MAGIC SHIELD!");
                return;
            }
        }

        // Menandai bahwa ikan sudah mengenai Player.
        hasHitPlayer = true;

        // Mengaktifkan efek perlambatan sekaligus animasi racun
        // yang mengikuti Player melalui PlayerMovement.
        playerMovement.ActivateSlowEffect();

        Debug.Log("PLAYER TERKENA IKAN BUSUK!");

        // Menghilangkan ikan busuk setelah mengenai Player.
        Destroy(gameObject);
    }
}