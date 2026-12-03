
using UnityEngine;

public class PredatorFishAI : MonoBehaviour
{
    [Header("Target Player")]
    public Transform player;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float detectionDistance = 10f;

    private bool playerCaught = false;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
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

            // Bergerak mengejar Player
            transform.position +=
                (Vector3)(direction * moveSpeed * Time.deltaTime);

            // Mengubah arah hadap ikan
            if (spriteRenderer != null && direction.x != 0)
            {
                spriteRenderer.flipX = direction.x < 0;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerCaught = true;

            Debug.Log("PLAYER TERTANGKAP IKAN PREDATOR!");

            Destroy(other.gameObject);
        }
    }
}
