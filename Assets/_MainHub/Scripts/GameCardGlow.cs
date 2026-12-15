
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GameCardGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Glow Settings")]
    public Color normalColor = new Color(0.03f, 0.12f, 0.28f, 1f);
    public Color hoverColor = new Color(0.02f, 0.45f, 0.75f, 1f);

    [Header("Animation")]
    public float transitionSpeed = 6f;

    private Image cardImage;
    private Color targetColor;

    private void Awake()
    {
        cardImage = GetComponent<Image>();

        if (cardImage == null)
        {
            Debug.LogWarning("GameCardGlow membutuhkan komponen Image pada GameObject.");
            enabled = false;
            return;
        }

        targetColor = normalColor;
        cardImage.color = normalColor;
    }

    private void Update()
    {
        cardImage.color = Color.Lerp(
            cardImage.color,
            targetColor,
            Time.unscaledDeltaTime * transitionSpeed
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetColor = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetColor = normalColor;
    }
}
