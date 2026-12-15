
using UnityEngine;

public class RottenFishAI : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Kecepatan pergerakan ikan busuk.")]
    public float moveSpeed = 1.5f;

    [Tooltip("Arah sprite ikan menghadap ke kanan secara default.")]
    public bool spriteFacesRight = true;

    private int moveDirection = 1;
    private bool hasHitPlayer;

    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        UpdateSpriteDirection();
    }

    private void Update()
    {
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
        moveDirection = direction >= 0 ? 1 : -1;

        UpdateSpriteDirection();
    }

    // Menyesuaikan arah sprite dengan arah pergerakan.
    private void UpdateSpriteDirection()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
            return;

        bool movingRight = moveDirection > 0;

        spriteRenderer.flipX =
            spriteFacesRight ? !movingRight : movingRight;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPlayerCollision(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPlayerCollision(other);
    }

    // Memeriksa tabrakan dengan Player.
    private void CheckPlayerCollision(Collider2D other)
    {
        if (hasHitPlayer)
            return;

        PlayerMovement playerMovement =
            other.GetComponentInParent<PlayerMovement>();

        if (playerMovement == null)
            return;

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
