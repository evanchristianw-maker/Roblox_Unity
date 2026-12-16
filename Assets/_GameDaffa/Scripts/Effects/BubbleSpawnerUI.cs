using UnityEngine;
using System.Collections;

// Script untuk memunculkan gelembung UI secara berkala
// di dalam sebuah Container, dengan ukuran dan posisi acak.
public class BubbleSpawnerUI : MonoBehaviour
{
    [Header("Bubble Settings")]
    public GameObject bubblePrefab;       // Prefab gelembung yang akan dibuat.
    public RectTransform bubbleContainer; // Tempat (parent) gelembung dimunculkan.

    [Header("Spawn Settings")]
    public float spawnInterval = 0.5f;    // Jeda antar kemunculan gelembung (detik).
    public int maxBubbles = 25;           // Jumlah maksimal gelembung di dalam Container.

    [Header("Size Settings")]
    public float minSize = 15f;           // Ukuran gelembung terkecil.
    public float maxSize = 40f;           // Ukuran gelembung terbesar.

    private Coroutine spawnCoroutine;     // Menyimpan coroutine agar bisa dihentikan.
    private bool isSpawning = false;      // Penanda apakah spawn sedang berjalan.


    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Memastikan Prefab dan Container sudah diatur.
        if (bubblePrefab == null || bubbleContainer == null)
        {
            Debug.LogError(
                "BubbleSpawnerUI: Prefab atau Container belum diatur!"
            );

            // Nonaktifkan script ini agar tidak berjalan.
            enabled = false;
            return;
        }

        // Memulai spawn gelembung.
        StartSpawning();
    }


    // Dipanggil setiap kali script atau objeknya diaktifkan.
    private void OnEnable()
    {
        // Memulai kembali spawn ketika Container diaktifkan.
        if (bubblePrefab != null && bubbleContainer != null)
        {
            StartSpawning();
        }
    }


    // Dipanggil setiap kali script atau objeknya dinonaktifkan.
    private void OnDisable()
    {
        // Menghentikan spawn ketika Container dinonaktifkan.
        StopSpawning();
    }


    // Memulai proses spawn gelembung.
    public void StartSpawning()
    {
        // Batalkan jika spawn sudah berjalan atau referensi belum lengkap.
        if (isSpawning ||
            bubblePrefab == null ||
            bubbleContainer == null)
        {
            return;
        }

        isSpawning = true;

        spawnCoroutine = StartCoroutine(SpawnBubbles());
    }


    // Proses pembuatan gelembung.
    private IEnumerator SpawnBubbles()
    {
        // Berulang terus selama spawn masih aktif.
        while (isSpawning)
        {
            // Membuat gelembung jika belum mencapai batas maksimal.
            if (bubbleContainer.childCount < maxBubbles)
            {
                // Buat gelembung baru sebagai anak dari Container.
                // Nilai false berarti posisinya mengikuti posisi lokal terhadap parent.
                GameObject bubble = Instantiate(
                    bubblePrefab,
                    bubbleContainer,
                    false
                );

                // Ambil RectTransform untuk mengatur ukuran dan posisi.
                RectTransform rect =
                    bubble.GetComponent<RectTransform>();

                if (rect != null)
                {
                    // Ukuran area Container.
                    float width = bubbleContainer.rect.width;
                    float height = bubbleContainer.rect.height;

                    // Ukuran gelembung dipilih secara acak.
                    float size = Random.Range(minSize, maxSize);

                    // Batas kiri dan kanan agar gelembung tidak keluar Container.
                    float minX = -width / 2f + size / 2f;
                    float maxX = width / 2f - size / 2f;

                    // Menentukan posisi horizontal secara acak.
                    float x = Random.Range(
                        Mathf.Min(minX, maxX),
                        Mathf.Max(minX, maxX)
                    );

                    // Memulai gelembung dari bawah layar.
                    float y = -height / 2f - size / 2f;

                    // Terapkan ukuran dan posisi ke gelembung.
                    rect.sizeDelta = new Vector2(size, size);
                    rect.anchoredPosition = new Vector2(x, y);

                    // Tampilkan gelembung di depan gelembung lainnya.
                    bubble.transform.SetAsLastSibling();
                }

                Debug.Log("Bubble UI berhasil dibuat.");
            }

            // Menggunakan waktu nyata.
            // Tetap berjalan meskipun Time.timeScale = 0.
            // Jeda minimal dibatasi 0.05 detik.
            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.05f, spawnInterval)
            );
        }

        spawnCoroutine = null;
    }


    // Menghentikan proses spawn.
    public void StopSpawning()
    {
        isSpawning = false;

        // Hentikan coroutine jika masih berjalan.
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }


    // Menghentikan spawn sekaligus menghapus semua gelembung.
    public void StopAndClearBubbles()
    {
        StopSpawning();

        if (bubbleContainer != null)
        {
            // Hapus semua anak Container, dimulai dari yang terakhir.
            for (int i = bubbleContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(
                    bubbleContainer.GetChild(i).gameObject
                );
            }
        }
    }
}