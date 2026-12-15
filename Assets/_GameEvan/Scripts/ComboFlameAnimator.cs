using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class ComboFlameAnimator : MonoBehaviour
{
    [Header("Efek Pop-In Awal")]
    public float popStartScale = 1.45f;
    public float popSpeed = 10f;

    [Header("Efek Denyut & Goyang Api")]
    public float pulseSpeed = 10f;
    public float pulseAmount = 0.08f;
    public float wobbleSpeed = 14f;
    public float wobbleAngle = 3.5f;

    [Header("Efek Kilau Warna Api")]
    public bool animateFlameColor = true;
    public Color flameColorA = Color.white;
    public Color flameColorB = new Color(1f, 0.82f, 0.45f, 1f);
    public float colorFlickerSpeed = 16f;

    private RectTransform rectTransform;
    private Graphic uiGraphic;
    private Vector3 baseScale;
    private float currentPopMultiplier;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        uiGraphic = GetComponent<Graphic>();
        baseScale = rectTransform.localScale;
    }

    private void OnEnable()
    {
        // Mulai dari ukuran besar setiap kali kartu combo baru muncul (pop-in)
        currentPopMultiplier = popStartScale;
        rectTransform.localScale = baseScale * currentPopMultiplier;
        rectTransform.localRotation = Quaternion.identity;
        if (uiGraphic != null) uiGraphic.color = flameColorA;
    }

    private void Update()
    {
        // 1. Haluskan efek pop-in kembali ke skala normal (1.0)
        currentPopMultiplier = Mathf.Lerp(currentPopMultiplier, 1f, Time.deltaTime * popSpeed);

        // 2. Denyut skala berirama cepat seperti kobaran api
        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        rectTransform.localScale = baseScale * (currentPopMultiplier * pulse);

        // 3. Goyangan rotasi tipis kiri-kanan
        float angle = Mathf.Sin(Time.time * wobbleSpeed) * wobbleAngle;
        rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);

        // 4. Kilau warna api berdenyut pada gambar kartu combo
        if (animateFlameColor && uiGraphic != null)
        {
            float t = (Mathf.Sin(Time.time * colorFlickerSpeed) + 1f) * 0.5f;
            uiGraphic.color = Color.Lerp(flameColorA, flameColorB, t);
        }
    }

    private void OnDisable()
    {
        // Pastikan skala dan rotasi kembali bersih saat streak putus
        if (rectTransform != null)
        {
            rectTransform.localScale = baseScale;
            rectTransform.localRotation = Quaternion.identity;
        }
        if (uiGraphic != null)
            uiGraphic.color = flameColorA;
    }
}
