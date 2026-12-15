
using System.Collections;
using UnityEngine;

public class PredatorFishAI : MonoBehaviour
{
    [Header("Target Player")]
    [Tooltip("Objek Player yang menjadi target Predator.")]
    public Transform player;

    [Header("Movement Settings")]
    [Tooltip("Kecepatan Predator mengejar Player.")]
    public float moveSpeed = 0.8f;

    [Tooltip("Jarak Predator mulai mengejar Player.")]
    public float detectionDistance = 20f;

    [Header("Eating Effect")]
    [Tooltip("Prefab efek ketika Player dimakan Predator.")]
    public GameObject eatEffectPrefab;

    [Tooltip("Durasi tampilan efek makan.")]
    public float effectDuration = 0.2f;

    [Header("Respawn Settings")]
    [Tooltip("Waktu tunggu sebelum Player muncul kembali.")]
    public float respawnDelay = 1.5f;

    [Tooltip("Durasi perlindungan Player setelah respawn.")]
    public float respawnProtectionDuration = 3f;

    // Status apakah Player sedang ditangkap.
    private bool playerCaught = false;

    // Komponen yang dibutuhkan.
    private SpriteRenderer spriteRenderer;
    private LifeManager lifeManager;
    private FishEating fishEating;
    private PlayerMovement playerMovement;
    private PlayerShield playerShield;

    // Menyimpan posisi awal Player.
    private Vector3 playerStartPosition;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Mencari Player jika belum dihubungkan melalui Inspector.
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        // Mengambil komponen Player.
        if (player != null)
        {
            playerStartPosition = player.position;

            playerMovement = player.GetComponent<PlayerMovement>();
            fishEating = player.GetComponent<FishEating>();
            playerShield = player.GetComponent<PlayerShield>();
        }
        else
        {
            Debug.LogError("Player tidak ditemukan!");
        }

        // Mencari LifeManager.
        lifeManager = FindObjectOfType<LifeManager>(true);
    }

    private void Update()
    {
        // Predator tidak bergerak sebelum gameplay dimulai.
        if (!GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f)
        {
            return;
        }

        if (player == null || playerCaught)
        {
            return;
        }

        // Menghitung jarak Predator dengan Player.
        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        // Mengejar Player jika berada dalam jarak deteksi.
        if (distance <= detectionDistance)
        {
            Vector2 direction =
                (player.position - transform.position).normalized;

            transform.position +=
                (Vector3)(direction * moveSpeed * Time.deltaTime);

            // Mengatur arah sprite Predator.
            if (spriteRenderer != null && direction.x != 0)
            {
                spriteRenderer.flipX = direction.x < 0;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCatchPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCatchPlayer(other);
    }

    // Memeriksa apakah objek yang disentuh merupakan Player.
    private void TryCatchPlayer(Collider2D other)
    {
        if (!GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f ||
            playerCaught)
        {
            return;
        }

        // Memeriksa Tag Player pada objek atau induknya.
        if (!other.CompareTag("Player") &&
            !other.transform.root.CompareTag("Player"))
        {
            return;
        }

        if (player == null)
        {
            return;
        }

        GameObject playerObject = player.gameObject;

        // Mengambil komponen Shield dari Player.
        PlayerShield shield =
            playerObject.GetComponent<PlayerShield>();

        if (shield == null)
        {
            shield = other.GetComponentInParent<PlayerShield>();
        }

        // Predator tidak dapat menangkap Player yang terlindungi.
        if (shield != null && shield.IsProtected)
        {
            return;
        }

        CatchPlayer(playerObject);
    }

    // Menjalankan proses ketika Player tertangkap Predator.
    private void CatchPlayer(GameObject playerObject)
    {
        if (playerCaught ||
            !GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f)
        {
            return;
        }

        playerCaught = true;

        Debug.Log("PLAYER DIMAKAN PREDATOR!");

        // Mengambil ulang komponen jika belum tersedia.
        if (playerMovement == null)
        {
            playerMovement =
                playerObject.GetComponent<PlayerMovement>();
        }

        if (fishEating == null)
        {
            fishEating =
                playerObject.GetComponent<FishEating>();
        }

        if (playerShield == null)
        {
            playerShield =
                playerObject.GetComponent<PlayerShield>();
        }

        // Membersihkan efek racun sebelum Player dinonaktifkan.
        if (playerMovement != null)
        {
            playerMovement.ClearSlowEffect();
        }

        // Memainkan suara ketika Player tertangkap.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerCaughtSound();
        }

        // Menampilkan efek makan di posisi Player.
        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                playerObject.transform.position,
                Quaternion.identity
            );

            Destroy(effect, effectDuration);
        }

        // Mencari LifeManager jika belum tersedia.
        if (lifeManager == null)
        {
            lifeManager = FindObjectOfType<LifeManager>(true);
        }

        // Mengurangi nyawa Player.
        if (lifeManager != null)
        {
            lifeManager.TakeDamage();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLoseLifeSound();
            }

            Debug.Log("NYAWA PLAYER BERKURANG!");
        }
        else
        {
            Debug.LogError("LifeManager tidak ditemukan!");
        }

        // Jika nyawa habis, Player tidak di-respawn.
        if (Time.timeScale == 0f)
        {
            playerObject.SetActive(false);
            playerCaught = false;

            Debug.Log("GAME OVER! PLAYER TETAP HILANG.");
            return;
        }

        // Mengatur ulang skor dan ikan yang sudah dimakan.
        if (fishEating != null)
        {
            fishEating.ResetAfterCaught();
        }

        // Mengembalikan Player ke posisi awal.
        playerObject.transform.position = playerStartPosition;

        // Menghentikan kecepatan Rigidbody Player.
        Rigidbody2D playerRb =
            playerObject.GetComponent<Rigidbody2D>();

        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
        }

        // Menonaktifkan Player sementara.
        playerObject.SetActive(false);

        // Menjalankan proses respawn.
        StartCoroutine(RespawnPlayer(playerObject));
    }

    // Memunculkan kembali Player setelah waktu tunggu.
    private IEnumerator RespawnPlayer(GameObject playerObject)
    {
        yield return new WaitForSeconds(respawnDelay);

        // Jangan respawn jika gameplay sudah berhenti.
        if (!GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f)
        {
            playerCaught = false;
            yield break;
        }

        // Memastikan efek racun sudah dibersihkan.
        if (playerMovement != null)
        {
            playerMovement.ClearSlowEffect();
        }

        // Mengatur ulang posisi Player.
        playerObject.transform.position = playerStartPosition;

        // Mengaktifkan kembali Player.
        playerObject.SetActive(true);

        Debug.Log("PLAYER MUNCUL KEMBALI!");

        // Memberikan perlindungan setelah respawn.
        if (playerShield != null)
        {
            playerShield.ActivateProtection(
                respawnProtectionDuration
            );
        }

        playerCaught = false;

        Debug.Log(
            "PLAYER MENDAPAT PERLINDUNGAN SELAMA " +
            respawnProtectionDuration + " DETIK!"
        );
    }
}
