
using UnityEngine;

public class BubbleUIAnimator : MonoBehaviour
{
    [Header("Bubble Animation Settings")]
    public float speed = 70f;
    public float lifetime = 10f;

    private RectTransform rectTransform;


    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }


    private void Update()
    {
        if (rectTransform == null)
            return;

        // Menggunakan waktu nyata agar tetap bergerak
        // meskipun Time.timeScale = 0.
        float deltaTime = Time.unscaledDeltaTime;

        // Menggerakkan gelembung ke atas.
        rectTransform.anchoredPosition +=
            Vector2.up * speed * deltaTime;

        // Mengurangi waktu hidup gelembung.
        lifetime -= deltaTime;

        // Menghapus gelembung ketika Lifetime habis.
        if (lifetime <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
