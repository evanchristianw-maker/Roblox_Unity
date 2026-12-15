using System.Collections;
using UnityEngine;

public class SpeedBoostSpawner : MonoBehaviour
{
    [Header("Speed Boost Prefab")]
    public GameObject speedBoostPrefab;

    [Header("Spawn Settings")]
    public float spawnInterval = 12f;
    public int maxActiveItems = 1;

    [Header("Spawn Area")]
    public float minX = -8f;
    public float maxX = 8f;
    public float minY = -4f;
    public float maxY = 4f;

    private int activeItems = 0;

    private void Start()
    {
        if (speedBoostPrefab == null)
        {
            Debug.LogError("Speed Boost Prefab belum diatur!");
            enabled = false;
            return;
        }

        StartCoroutine(SpawnSpeedBoost());
    }

    private IEnumerator SpawnSpeedBoost()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (Time.timeScale == 0f)
                continue;

            if (activeItems >= maxActiveItems)
                continue;

            Vector2 spawnPosition = new Vector2(
                Random.Range(minX, maxX),
                Random.Range(minY, maxY)
            );

            GameObject item = Instantiate(
                speedBoostPrefab,
                spawnPosition,
                Quaternion.identity
            );

            activeItems++;

            Debug.Log("SPEED BOOST MUNCUL!");

            // Pantau item sampai diambil atau dihancurkan.
            StartCoroutine(TrackItem(item));
        }
    }

    private IEnumerator TrackItem(GameObject item)
    {
        while (item != null)
        {
            yield return null;
        }

        activeItems = Mathf.Max(0, activeItems - 1);
    }
}