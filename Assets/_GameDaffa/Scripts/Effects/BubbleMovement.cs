
using UnityEngine;

public class BubbleMovement : MonoBehaviour
{
    public float speed = 1f;
    public Camera cameraRef;

    void Update()
    {
        transform.Translate(
            Vector3.up * speed * Time.deltaTime
        );

        if (cameraRef == null)
            return;

        float cameraTop =
            cameraRef.transform.position.y +
            cameraRef.orthographicSize;

        if (transform.position.y > cameraTop + 1f)
        {
            Destroy(gameObject);
        }
    }
}
