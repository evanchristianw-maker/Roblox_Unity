
using UnityEngine;

public class BubbleUIAnimator : MonoBehaviour
{
    public float speed = 70f;
    public float lifetime = 10f;

    private RectTransform rectTransform;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    void Update()
    {
        if (rectTransform == null)
            return;

        // Gerakkan bubble ke atas
        rectTransform.anchoredPosition +=
            Vector2.up * speed * Time.deltaTime;

        // Hitung waktu hidup bubble
        lifetime -= Time.deltaTime;

        if (lifetime <= 0)
        {
            Destroy(gameObject);
        }
    }
}
