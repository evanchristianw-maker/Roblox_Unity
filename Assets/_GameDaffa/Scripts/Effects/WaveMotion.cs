using UnityEngine;

// Script untuk membuat objek bergerak seperti ombak:
// naik-turun, bergoyang, dan membesar-mengecil.
public class WaveMotion : MonoBehaviour
{
    [Header("Wave Movement")]
    public float moveSpeed = 1f;      // Kecepatan gerak naik-turun (juga memengaruhi kecepatan goyangan).
    public float moveAmount = 0.12f;  // Jarak maksimum gerak naik-turun dari posisi awal.

    [Header("Wave Rotation")]
    public float rotationAmount = 2f; // Sudut maksimum goyangan (dalam derajat).

    [Header("Wave Scale")]
    public float scaleAmount = 0.08f; // Besar perubahan ukuran (0.08 = 8% dari ukuran awal).
    public float scaleSpeed = 0.8f;   // Kecepatan perubahan ukuran.

    private Vector3 startPosition;    // Menyimpan posisi awal objek.
    private Vector3 startScale;       // Menyimpan ukuran awal objek.
    private Quaternion startRotation; // Menyimpan rotasi awal objek.

    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Simpan kondisi awal (relatif terhadap parent) sebagai acuan animasi.
        startPosition = transform.localPosition;
        startScale = transform.localScale;
        startRotation = transform.localRotation;
    }

    // Dipanggil setiap frame.
    private void Update()
    {
        // Hentikan animasi ketika permainan selesai.
        if (Time.timeScale == 0f)
            return;

        // Nilai sinus bergerak bolak-balik antara -1 dan 1 seiring waktu.
        float wave = Mathf.Sin(Time.time * moveSpeed);

        // Gerakan naik dan turun.
        transform.localPosition = startPosition +
            new Vector3(0f, wave * moveAmount, 0f);

        // Gerakan bergoyang.
        // Dikali 0.7 agar goyangan lebih lambat daripada gerak naik-turun.
        float rotation = Mathf.Sin(Time.time * moveSpeed * 0.7f)
                         * rotationAmount;

        // Tambahkan goyangan pada sumbu Z ke rotasi awal.
        transform.localRotation = startRotation *
            Quaternion.Euler(0f, 0f, rotation);

        // Perubahan ukuran secara perlahan.
        float scaleWave = Mathf.Sin(Time.time * scaleSpeed);

        // Ukuran berubah di sekitar ukuran awal (lebih besar dan lebih kecil).
        transform.localScale = startScale *
            (1f + scaleWave * scaleAmount);
    }
}