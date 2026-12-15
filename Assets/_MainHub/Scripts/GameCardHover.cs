
using UnityEngine;
using UnityEngine.EventSystems;

public class GameCardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Pengaturan Animasi")]
    public float hoverScale = 1.06f;
    public float animationSpeed = 8f;

    private Vector3 originalScale;
    private Vector3 targetScale;

    private void Awake()
    {
        originalScale = transform.localScale;
        targetScale = originalScale;
    }

    private void Update()
    {
        // Animasi perubahan ukuran secara halus.
        transform.localScale = Vector3.Lerp(
            transform.localScale,
            targetScale,
            Time.unscaledDeltaTime * animationSpeed
        );
    }

    // Ketika kursor masuk ke area card.
    public void OnPointerEnter(PointerEventData eventData)
    {
        targetScale = originalScale * hoverScale;
    }

    // Ketika kursor keluar dari area card.
    public void OnPointerExit(PointerEventData eventData)
    {
        targetScale = originalScale;
    }
}
