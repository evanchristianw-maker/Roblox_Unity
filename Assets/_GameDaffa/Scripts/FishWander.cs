
using UnityEngine;

public class FishWander : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 2f;
    public float changeDirectionTime = 2f;

    [Header("Movement Area")]
    public float minX = -8f;
    public float maxX = 8f;
    public float minY = -4f;
    public float maxY = 4f;

    private Vector2 targetPosition;
    private float timer;
    private SpriteRenderer spriteRenderer;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        SetNewTarget();
    }

    void Update()
    {
        timer += Time.deltaTime;

        Vector2 currentPosition = transform.position;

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

        if (spriteRenderer != null)
        {
            float direction = targetPosition.x - currentPosition.x;

            if (direction < 0)
                spriteRenderer.flipX = true;
            else if (direction > 0)
                spriteRenderer.flipX = false;
        }
    }

    void SetNewTarget()
    {
        targetPosition = new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY)
        );

        timer = 0f;
    }
}
