
using UnityEngine;

public class MagicShieldMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float fallSpeed = 2f;

    [Header("Spawn Area")]
    public float topY = 6f;
    public float bottomY = -6f;
    public float minX = -8f;
    public float maxX = 8f;

    void Update()
    {
        transform.Translate(
            Vector3.down * fallSpeed * Time.deltaTime,
            Space.World
        );

        if (transform.position.y <= bottomY)
        {
            ResetPosition();
        }
    }

    void Start()
    {
        ResetPosition();
    }

    void ResetPosition()
    {
        float randomX = Random.Range(minX, maxX);

        transform.position = new Vector3(
            randomX,
            topY,
            transform.position.z
        );
    }
}
