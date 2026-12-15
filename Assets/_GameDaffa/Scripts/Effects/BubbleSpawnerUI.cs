
using UnityEngine;
using System.Collections;

public class BubbleSpawnerUI : MonoBehaviour
{
    [Header("Bubble Settings")]
    public GameObject bubblePrefab;
    public RectTransform bubbleContainer;

    [Header("Spawn Settings")]
    public float spawnInterval = 0.5f;
    public int maxBubbles = 25;

    [Header("Size Settings")]
    public float minSize = 15f;
    public float maxSize = 40f;

    private Coroutine spawnCoroutine;
    private bool isSpawning = false;


    private void Start()
    {
        // Memastikan Prefab dan Container sudah diatur.
        if (bubblePrefab == null || bubbleContainer == null)
        {
            Debug.LogError(
                "BubbleSpawnerUI: Prefab atau Container belum diatur!"
            );

            enabled = false;
            return;
        }

        // Memulai spawn gelembung.
        StartSpawning();
    }


    private void OnEnable()
    {
        // Memulai kembali spawn ketika Container diaktifkan.
        if (bubblePrefab != null && bubbleContainer != null)
        {
            StartSpawning();
        }
    }


    private void OnDisable()
    {
        // Menghentikan spawn ketika Container dinonaktifkan.
        StopSpawning();
    }


    // Memulai proses spawn gelembung.
    public void StartSpawning()
    {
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
        while (isSpawning)
        {
            // Membuat gelembung jika belum mencapai batas maksimal.
            if (bubbleContainer.childCount < maxBubbles)
            {
                GameObject bubble = Instantiate(
                    bubblePrefab,
                    bubbleContainer,
                    false
                );

                RectTransform rect =
                    bubble.GetComponent<RectTransform>();

                if (rect != null)
                {
                    float width = bubbleContainer.rect.width;
                    float height = bubbleContainer.rect.height;

                    float size = Random.Range(minSize, maxSize);

                    float minX = -width / 2f + size / 2f;
                    float maxX = width / 2f - size / 2f;

                    // Menentukan posisi horizontal secara acak.
                    float x = Random.Range(
                        Mathf.Min(minX, maxX),
                        Mathf.Max(minX, maxX)
                    );

                    // Memulai gelembung dari bawah layar.
                    float y = -height / 2f - size / 2f;

                    rect.sizeDelta = new Vector2(size, size);
                    rect.anchoredPosition = new Vector2(x, y);

                    bubble.transform.SetAsLastSibling();
                }

                Debug.Log("Bubble UI berhasil dibuat.");
            }

            // Menggunakan waktu nyata.
            // Tetap berjalan meskipun Time.timeScale = 0.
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
            for (int i = bubbleContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(
                    bubbleContainer.GetChild(i).gameObject
                );
            }
        }
    }
}
