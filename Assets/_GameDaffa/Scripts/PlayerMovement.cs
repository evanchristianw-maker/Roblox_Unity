
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;

    [Header("Arena Boundaries")]
    public float minX = -8f;
    public float maxX = 8f;
    public float minY = -4f;
    public float maxY = 4f;

    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector2 movement = new Vector2(horizontal, vertical).normalized;

        transform.position += new Vector3(
            movement.x,
            movement.y,
            0f
        ) * moveSpeed * Time.deltaTime;

        if (horizontal < 0)
        {
            spriteRenderer.flipX = true;
            transform.rotation = Quaternion.identity;
        }
        else if (horizontal > 0)
        {
            spriteRenderer.flipX = false;
            transform.rotation = Quaternion.identity;
        }
        else if (vertical > 0)
        {
            spriteRenderer.flipX = false;
            transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        }
        else if (vertical < 0)
        {
            spriteRenderer.flipX = false;
            transform.rotation = Quaternion.Euler(0f, 0f, -90f);
        }

        // Membatasi posisi ikan di arena
        Vector3 position = transform.position;

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        transform.position = position;
    }
}
