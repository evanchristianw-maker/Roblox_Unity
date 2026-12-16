using UnityEngine;

// Script untuk animasi gelembung pada UI:
// bergerak ke atas, lalu terhapus setelah waktu hidupnya habis.
public class BubbleUIAnimator : MonoBehaviour
{
    [Header("Bubble Animation Settings")]
    public float speed = 70f;    // Kecepatan naik (satuan UI per detik).
    public float lifetime = 10f; // Lama gelembung hidup (detik).

    private RectTransform rectTransform; // Komponen posisi dan ukuran elemen UI.


    // Dipanggil sekali saat objek dimuat, sebelum Start.
    private void Awake()
    {
        // Ambil komponen RectTransform dari objek ini.
        rectTransform = GetComponent<RectTransform>();
    }


    // Dipanggil setiap frame.
    private void Update()
    {
        // Jika objek tidak memiliki RectTransform, hentikan proses.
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