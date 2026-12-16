using UnityEngine;

// Script untuk menggerakkan item Magic Shield jatuh dari atas ke bawah,
// lalu memunculkannya kembali di atas pada posisi X acak.
public class MagicShieldMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float fallSpeed = 2f; // Kecepatan jatuh (satuan unit per detik).

    [Header("Spawn Area")]
    public float topY = 6f;      // Posisi Y tempat item muncul (bagian atas).
    public float bottomY = -6f;  // Batas bawah, jika tercapai item dikembalikan ke atas.
    public float minX = -8f;     // Batas kiri area kemunculan.
    public float maxX = 8f;      // Batas kanan area kemunculan.

    // Dipanggil setiap frame.
    void Update()
    {
        // Gerakkan item ke bawah.
        // Time.deltaTime membuat kecepatan tidak bergantung pada frame rate.
        // Space.World membuat arah gerak mengikuti sumbu dunia, bukan rotasi objek.
        transform.Translate(
            Vector3.down * fallSpeed * Time.deltaTime,
            Space.World
        );

        // Jika item sudah mencapai batas bawah, kembalikan ke atas.
        if (transform.position.y <= bottomY)
        {
            ResetPosition();
        }
    }

    // Dipanggil sekali sebelum Update pertama.
    void Start()
    {
        // Tempatkan item di posisi awal saat permainan dimulai.
        ResetPosition();
    }

    // Memindahkan item ke atas dengan posisi X acak.
    void ResetPosition()
    {
        // Pilih posisi X secara acak antara minX dan maxX.
        float randomX = Random.Range(minX, maxX);

        // Atur posisi baru, nilai Z tetap seperti sebelumnya.
        transform.position = new Vector3(
            randomX,
            topY,
            transform.position.z
        );
    }
}