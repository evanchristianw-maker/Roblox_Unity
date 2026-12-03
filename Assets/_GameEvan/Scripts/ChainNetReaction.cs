using UnityEngine;

public class ChainNetReaction : MonoBehaviour
{
    public float pushForce = 8f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.name == "ball")
        {
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                Vector2 pushDir = (transform.position - other.transform.position).normalized;
                rb.AddForce(pushDir * pushForce, ForceMode2D.Impulse);
            }
        }
    }
}