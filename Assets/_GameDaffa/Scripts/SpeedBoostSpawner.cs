using System.Collections;
using UnityEngine;

// Script untuk memunculkan item Speed Boost secara berkala
// pada posisi acak di dalam arena.
public class SpeedBoostSpawner : MonoBehaviour
{
    [Header("Speed Boost Prefab")]
    public GameObject speedBoostPrefab; // Prefab item Speed Boost.

    [Header("Spawn Settings")]
    public float spawnInterval = 12f;   // Jeda antar kemunculan item (detik).
    public int maxActiveItems = 1;      // Jumlah maksimal item yang ada bersamaan.

    [Header("Spawn Area")]
    public float minX = -8f;            // Batas kiri area kemunculan.
    public float maxX = 8f;             // Batas kanan area kemunculan.
    public float minY = -4f;            // Batas bawah area kemunculan.
    public float maxY = 4f;             // Batas atas area kemunculan.

    private int activeItems = 0;        // Jumlah item yang sedang aktif.

    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Pastikan prefab sudah dihubungkan melalui Inspector.
        if (speedBoostPrefab == null)
        {
            Debug.LogError("Speed Boost Prefab belum diatur!");

            // Nonaktifkan script ini.
            enabled = false;
            return;
        }

        StartCoroutine(SpawnSpeedBoost());
    }

    // Coroutine: memunculkan item secara berulang.
    private IEnumerator SpawnSpeedBoost()
    {
        while (true)
        {
            // Tunggu sesuai jeda (ikut berhenti saat Time.timeScale = 0).
            yield return new WaitForSeconds(spawnInterval);

            // Lewati jika permainan sedang berhenti.
            if (Time.timeScale == 0f)
                continue;

            // Lewati jika item sudah mencapai batas maksimal.
            if (activeItems >= maxActiveItems)
                continue;

            // Tentukan posisi acak di dalam area.
            Vector2 spawnPosition = new Vector2(
                Random.Range(minX, maxX),
                Random.Range(minY, maxY)
            );

            // Buat item tanpa rotasi.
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

    // Mengurangi jumlah item aktif setelah item hilang.
    private IEnumerator TrackItem(GameObject item)
    {
        // Menunggu setiap frame selama item masih ada.
        while (item != null)
        {
            yield return null;
        }

        // Mathf.Max memastikan jumlahnya tidak menjadi negatif.
        activeItems = Mathf.Max(0, activeItems - 1);
    }
}