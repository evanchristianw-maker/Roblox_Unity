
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

    private bool playerCaught = false;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (player == null || playerCaught) return;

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
        if (playerCaught) return;

        if (!other.CompareTag("Player")) return;

        PlayerShield playerShield =
            other.GetComponent<PlayerShield>();

        // Player tidak bisa dimakan selama Magic Shield aktif.
        if (playerShield != null && playerShield.IsProtected)
        {
            return;
        }

        CatchPlayer(other.gameObject);
    }

    private void CatchPlayer(GameObject playerObject)
    {
        if (playerCaught) return;

        playerCaught = true;

        Debug.Log("PLAYER TERTANGKAP IKAN PREDATOR!");

        if (eatEffectPrefab != null)
        {
            GameObject effect = Instantiate(
                eatEffectPrefab,
                playerObject.transform.position,
                Quaternion.identity
            );

            Destroy(effect, effectDuration);
        }

        player = null;

        Destroy(playerObject);
    }
}
