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
    private bool isSpawning;

    private void Start()
    {
        if (bubblePrefab == null || bubbleContainer == null)
        {
            Debug.LogError("Prefab atau Container belum diatur!");
            enabled = false;
            return;
        }

        StartSpawning();
    }

    private void Update()
    {
        // Hentikan proses spawn ketika Win atau Lose.
        if (Time.timeScale == 0f)
        {
            StopSpawning();
        }
        else if (!isSpawning)
        {
            StartSpawning();
        }
    }

    public void StartSpawning()
    {
        if (isSpawning || bubblePrefab == null || bubbleContainer == null)
            return;

        isSpawning = true;
        spawnCoroutine = StartCoroutine(SpawnBubbles());
    }

    private IEnumerator SpawnBubbles()
    {
        while (isSpawning)
        {
            if (Time.timeScale == 0f)
                break;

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

                    float x = Random.Range(
                        -width / 2f + size / 2f,
                        width / 2f - size / 2f
                    );

                    float y = -height / 2f - size / 2f;

                    rect.sizeDelta = new Vector2(size, size);
                    rect.anchoredPosition = new Vector2(x, y);

                    bubble.transform.SetAsLastSibling();
                }
            }

            yield return new WaitForSeconds(spawnInterval);
        }

        isSpawning = false;
        spawnCoroutine = null;
    }

    public void StopSpawning()
    {
        isSpawning = false;

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    public void StopAndClearBubbles()
    {
        StopSpawning();

        if (bubbleContainer != null)
        {
            for (int i = bubbleContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(bubbleContainer.GetChild(i).gameObject);
            }
        }
    }
}