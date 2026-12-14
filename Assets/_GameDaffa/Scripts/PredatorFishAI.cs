using System.Collections;
using UnityEngine;

public class PredatorFishAI : MonoBehaviour
{
    [Header("Target Player")]
    public Transform player;

    [Header("Movement Settings")]
    public float moveSpeed = 0.8f;
    public float detectionDistance = 20f;

    [Header("Eating Effect")]
    public GameObject eatEffectPrefab;
    public float effectDuration = 0.2f;

    [Header("Respawn Settings")]
    public float respawnDelay = 1.5f;

    private bool playerCaught = false;

    private SpriteRenderer spriteRenderer;
    private LifeManager lifeManager;
    private FishEating fishEating;

    private Vector3 playerStartPosition;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Cari Player berdasarkan Tag.
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                player = playerObject.transform;
            }
        }

        // Simpan posisi awal Player.
        if (player != null)
        {
            playerStartPosition = player.position;
            fishEating = player.GetComponent<FishEating>();
        }
        else
        {
            Debug.LogError("Player tidak ditemukan!");
        }

        // Cari LifeManager.
        lifeManager = FindObjectOfType<LifeManager>(true);
    }

    private void Update()
    {
        // Hentikan pergerakan ketika permainan selesai.
        if (Time.timeScale == 0f)
            return;

        if (player == null || playerCaught)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        // Kejar Player jika berada dalam jarak deteksi.
        if (distance <= detectionDistance)
        {
            Vector2 direction =
                (player.position - transform.position).normalized;

            transform.position +=
                (Vector3)(direction * moveSpeed * Time.deltaTime);

            // Atur arah sprite Predator.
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

    private void TryCatchPlayer(Collider2D other)
    {
        if (Time.timeScale == 0f || playerCaught)
            return;

        // Pastikan yang tersentuh adalah Player.
        if (!other.CompareTag("Player") &&
            !other.transform.root.CompareTag("Player"))
            return;

        // Gunakan Player utama yang sudah ditentukan.
        if (player == null)
            return;

        GameObject playerObject = player.gameObject;

        // Periksa Magic Shield.
        PlayerShield shield =
            other.GetComponentInParent<PlayerShield>();

        if (shield != null && shield.IsProtected)
        {
            return;
        }

        CatchPlayer(playerObject);
    }

    private void CatchPlayer(GameObject playerObject)
    {
        if (playerCaught || Time.timeScale == 0f)
            return;

        playerCaught = true;

        Debug.Log("PLAYER DIMAKAN PREDATOR!");

        // Putar suara ketika Player tertangkap Predator.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerCaughtSound();
        }

        // Simpan posisi Player saat terkena Predator.
        Vector3 caughtPosition = playerObject.transform.position;

        // Tampilkan efek makan.
        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                caughtPosition,
                Quaternion.identity
            );

            Destroy(effect, effectDuration);
        }

        // Cari LifeManager jika belum ditemukan.
        if (lifeManager == null)
        {
            lifeManager = FindObjectOfType<LifeManager>(true);
        }

        // Kurangi nyawa Player.
        if (lifeManager != null)
        {
            lifeManager.TakeDamage();

            // Putar suara ketika Player kehilangan nyawa.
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

        // Jika nyawa habis, Player tetap hilang.
        if (Time.timeScale == 0f)
        {
            playerObject.SetActive(false);

            Debug.Log("GAME OVER! PLAYER TETAP HILANG.");

            return;
        }

        // Reset skor dan kembalikan ikan yang sudah dimakan.
        if (fishEating == null)
        {
            fishEating =
                playerObject.GetComponent<FishEating>();
        }

        if (fishEating != null)
        {
            fishEating.ResetAfterCaught();
        }

        // Kembalikan Player ke posisi awal.
        playerObject.transform.position = playerStartPosition;

        // Hentikan kecepatan Player.
        Rigidbody2D playerRb =
            playerObject.GetComponent<Rigidbody2D>();

        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
        }

        // Hilangkan Player dari layar.
        playerObject.SetActive(false);

        // Munculkan kembali Player setelah jeda.
        StartCoroutine(RespawnPlayer(playerObject));
    }

    private IEnumerator RespawnPlayer(GameObject playerObject)
    {
        yield return new WaitForSeconds(respawnDelay);

        // Jangan munculkan Player jika permainan sudah selesai.
        if (Time.timeScale == 0f)
            yield break;

        // Aktifkan kembali Player.
        playerObject.SetActive(true);

        playerCaught = false;

        Debug.Log("PLAYER MUNCUL KEMBALI!");
        Debug.Log("PREDATOR MELANJUTKAN PENGEJARAN!");
    }
}