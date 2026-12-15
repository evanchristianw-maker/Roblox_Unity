using UnityEngine;

public class WaveMotion : MonoBehaviour
{
    [Header("Wave Movement")]
    public float moveSpeed = 1f;
    public float moveAmount = 0.12f;

    [Header("Wave Rotation")]
    public float rotationAmount = 2f;

    [Header("Wave Scale")]
    public float scaleAmount = 0.08f;
    public float scaleSpeed = 0.8f;

    private Vector3 startPosition;
    private Vector3 startScale;
    private Quaternion startRotation;

    private void Start()
    {
        startPosition = transform.localPosition;
        startScale = transform.localScale;
        startRotation = transform.localRotation;
    }

    private void Update()
    {
        // Hentikan animasi ketika permainan selesai.
        if (Time.timeScale == 0f)
            return;

        float wave = Mathf.Sin(Time.time * moveSpeed);

        // Gerakan naik dan turun.
        transform.localPosition = startPosition +
            new Vector3(0f, wave * moveAmount, 0f);

        // Gerakan bergoyang.
        float rotation = Mathf.Sin(Time.time * moveSpeed * 0.7f)
                         * rotationAmount;

        transform.localRotation = startRotation *
            Quaternion.Euler(0f, 0f, rotation);

        // Perubahan ukuran secara perlahan.
        float scaleWave = Mathf.Sin(Time.time * scaleSpeed);

        transform.localScale = startScale *
            (1f + scaleWave * scaleAmount);
    }
}