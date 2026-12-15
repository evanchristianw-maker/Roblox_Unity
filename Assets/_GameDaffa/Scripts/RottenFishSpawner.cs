using UnityEngine;
using System.Collections;

public class RottenFishSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [Tooltip("Prefab ikan busuk yang akan dimunculkan.")]
    public GameObject rottenFishPrefab;

    [Tooltip("Jeda waktu antar kemunculan ikan.")]
    public float spawnInterval = 15f;

    [Tooltip("Jumlah maksimal ikan busuk aktif.")]
    public int maxActiveFish = 2;

    [Header("Spawn Position")]
    [Tooltip("Posisi kemunculan di luar layar sebelah kiri.")]
    public float spawnLeftX = -10f;

    [Tooltip("Posisi kemunculan di luar layar sebelah kanan.")]
    public float spawnRightX = 10f;

    [Tooltip("Batas bawah posisi kemunculan.")]
    public float minY = -4f;

    [Tooltip("Batas atas posisi kemunculan.")]
    public float maxY = 4f;

    private int activeFishCount;

    private void Start()
    {
        StartCoroutine(SpawnRoutine());
    }

    // Menjalankan proses spawn ikan secara berulang.
    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (activeFishCount < maxActiveFish)
            {
                SpawnRottenFish();
            }
        }
    }

    // Membuat ikan busuk dari salah satu sisi layar.
    private void SpawnRottenFish()
    {
        if (rottenFishPrefab == null)
        {
            Debug.LogWarning("Prefab RottenFish belum dihubungkan!");
            return;
        }

        // Menentukan apakah ikan muncul dari kiri atau kanan.
        bool spawnFromLeft = Random.value > 0.5f;

        // Menentukan posisi kemunculan berdasarkan sisi.
        float spawnX = spawnFromLeft
            ? spawnLeftX
            : spawnRightX;

        float spawnY = Random.Range(minY, maxY);

        Vector3 spawnPosition = new Vector3(
            spawnX,
            spawnY,
            0f
        );

        // Membuat objek ikan busuk.
        GameObject fish = Instantiate(
            rottenFishPrefab,
            spawnPosition,
            Quaternion.identity
        );

        // Menentukan arah berenang.
        // Dari kiri bergerak ke kanan.
        // Dari kanan bergerak ke kiri.
        int direction = spawnFromLeft ? 1 : -1;

        RottenFishAI fishAI = fish.GetComponent<RottenFishAI>();

        if (fishAI != null)
        {
            fishAI.SetDirection(direction);
        }

        activeFishCount++;

        // Memantau ikan sampai dihancurkan.
        StartCoroutine(TrackFish(fish));

        Debug.Log("IKAN BUSUK MUNCUL DARI " +
            (spawnFromLeft ? "KIRI" : "KANAN"));
    }

    // Mengurangi jumlah ikan aktif setelah ikan dihancurkan.
    private IEnumerator TrackFish(GameObject fish)
    {
        while (fish != null)
        {
            yield return null;
        }

        activeFishCount = Mathf.Max(0, activeFishCount - 1);
    }
}