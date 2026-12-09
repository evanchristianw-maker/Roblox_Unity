
using System.Collections;
using UnityEngine;

public class PredatorFishAI : MonoBehaviour
{
    [Header("Target Player")]
    public Transform player;

    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float detectionDistance = 10f;

    [Header("Eating Effect")]
    public GameObject eatEffectPrefab;
    public float effectDuration = 1.5f;

    [Header("Respawn Settings")]
    public float respawnDelay = 1.5f;

    private bool playerCaught = false;

    private SpriteRenderer spriteRenderer;
    private LifeManager lifeManager;
    private FishEating fishEating;

    private Vector3 playerStartPosition;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Cari Player.
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        // Simpan posisi awal Player.
        if (player != null)
        {
            playerStartPosition = player.position;
            fishEating = player.GetComponent<FishEating>();
        }

        // Cari LifeManager, termasuk pada objek nonaktif.
        lifeManager = FindObjectOfType<LifeManager>(true);
    }

    void Update()
    {
        if (player == null || playerCaught)
            return;

        float distance = Vector2.Distance(
            transform.position,
            player.position
        );

        if (distance <= detectionDistance)
        {
            Vector2 direction =
                (player.position - transform.position).normalized;

            transform.position +=
                (Vector3)(direction * moveSpeed * Time.deltaTime);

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
        if (playerCaught)
            return;

        // Hanya Player yang dapat ditangkap Predator.
        if (!other.CompareTag("Player"))
            return;

        // Periksa perlindungan Magic Shield.
        PlayerShield shield =
            other.GetComponent<PlayerShield>();

        if (shield != null && shield.IsProtected)
            return;

        CatchPlayer(other.gameObject);
    }

    private void CatchPlayer(GameObject playerObject)
    {
        if (playerCaught)
            return;

        playerCaught = true;

        Debug.Log("PLAYER TERTANGKAP IKAN PREDATOR!");

        // Kurangi satu nyawa.
        if (lifeManager == null)
        {
            lifeManager = FindObjectOfType<LifeManager>(true);
        }

        if (lifeManager != null)
        {
            lifeManager.TakeDamage();
            Debug.Log("NYAWA PLAYER BERKURANG!");
        }
        else
        {
            Debug.LogError("LifeManager tidak ditemukan!");
        }

        // Reset Score dan munculkan kembali ikan mini.
        if (fishEating == null)
        {
            fishEating = playerObject.GetComponent<FishEating>();
        }

        if (fishEating == null)
        {
            fishEating = FindObjectOfType<FishEating>();
        }

        if (fishEating != null)
        {
            fishEating.ResetAfterCaught();
            Debug.Log("SCORE RESET DAN IKAN MINI DIMUNCULKAN KEMBALI!");
        }
        else
        {
            Debug.LogError("FishEating tidak ditemukan!");
        }

        // Tampilkan efek gelembung.
        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                playerObject.transform.position,
                Quaternion.identity
            );

            Destroy(effect, effectDuration);
        }

        // Kembalikan Player ke posisi awal.
        playerObject.transform.position = playerStartPosition;

        Rigidbody2D playerRb =
            playerObject.GetComponent<Rigidbody2D>();

        if (playerRb != null)
        {
            playerRb.velocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
        }

        // Predator tetap berada di posisi terakhir.
        StartCoroutine(ResumeChasing());
    }

    private IEnumerator ResumeChasing()
    {
        yield return new WaitForSeconds(respawnDelay);

        playerCaught = false;

        Debug.Log("PREDATOR MELANJUTKAN PENGEJARAN!");
    }
}
