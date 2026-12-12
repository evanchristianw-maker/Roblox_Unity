using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float padding = 0.5f;

    private float minX, maxX, minY, maxY;
    private Vector3 startPosition;
    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        startPosition = transform.position;

        Vector2 bottomLeft = cam.ViewportToWorldPoint(new Vector3(0f, 0f, 0f));
        Vector2 topRight = cam.ViewportToWorldPoint(new Vector3(1f, 1f, 0f));

        minX = bottomLeft.x + padding;
        maxX = topRight.x - padding;
        minY = bottomLeft.y + padding;
        maxY = bottomLeft.y + (topRight.y - bottomLeft.y) * 0.4f; // hanya bisa naik sampai 40% layar
    }

    private void Update()
    {
        if (GameManager.Instance.IsGameOver) return;

        Vector3 pos = transform.position;

        if (Input.GetMouseButton(0)) // mouse / sentuhan layar
        {
            Vector3 target = cam.ScreenToWorldPoint(Input.mousePosition);
            pos = Vector3.MoveTowards(pos, new Vector3(target.x, target.y, 0f), moveSpeed * Time.deltaTime);
        }
        else // keyboard (WASD / panah)
        {
            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();
            pos += (Vector3)(input * moveSpeed * Time.deltaTime);
        }

        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = Mathf.Clamp(pos.y, minY, maxY);
        pos.z = 0f;
        transform.position = pos;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Asteroid>() != null)
        {
            GameManager.Instance.GameOver();
            gameObject.SetActive(false);
        }
    }

    public void ResetPlayer()
    {
        transform.position = startPosition;
        gameObject.SetActive(true);
    }
}