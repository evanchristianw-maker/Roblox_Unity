
using UnityEngine;

public class FishWander : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float fleeSpeed = 3.5f;
    public float changeDirectionTime = 2f;

    [Header("Player Detection")]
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
        spriteRenderer = GetComponent<SpriteRenderer>();

        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;

        SetNewTarget();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        Vector2 currentPosition = transform.position;

        // Periksa jarak Player dengan ikan.
        if (player != null &&
            Vector2.Distance(currentPosition, player.position) <= fleeDistance)
        {
            // Ikan bergerak menjauh dari Player.
            Vector2 direction =
                (currentPosition - (Vector2)player.position).normalized;

            targetPosition = currentPosition + direction * 5f;

            targetPosition.x = Mathf.Clamp(targetPosition.x, minX, maxX);
            targetPosition.y = Mathf.Clamp(targetPosition.y, minY, maxY);

            transform.position = Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                fleeSpeed * Time.deltaTime
            );
        }
        else
        {
            // Ikan berenang bebas jika Player tidak dekat.
            timer += Time.deltaTime;

            transform.position = Vector2.MoveTowards(
                currentPosition,
                targetPosition,
                moveSpeed * Time.deltaTime
            );

            if (timer >= changeDirectionTime ||
                Vector2.Distance(currentPosition, targetPosition) < 0.1f)
            {
                SetNewTarget();
            }
        }

        // Mengatur arah sprite.
        if (spriteRenderer != null)
        {
            float directionX = targetPosition.x - currentPosition.x;

            if (directionX < 0)
                spriteRenderer.flipX = true;
            else if (directionX > 0)
                spriteRenderer.flipX = false;
        }
    }

    private void SetNewTarget()
    {
        targetPosition = new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY)
        );

        timer = 0f;
    }
}
