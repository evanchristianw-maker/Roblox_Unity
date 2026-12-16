using UnityEngine;

// Script untuk item Magic Shield yang bisa diambil oleh Player.
public class MagicShieldPickup : MonoBehaviour
{
    // Dipanggil otomatis saat ada Collider2D lain masuk ke area trigger item ini.
    private void OnTriggerEnter2D(Collider2D other)
    {
        // Cek apakah objek yang menyentuh memiliki tag "Player".
        if (other.CompareTag("Player"))
        {
            // Ambil komponen PlayerShield dari objek Player.
            PlayerShield playerShield = other.GetComponent<PlayerShield>();

            // Pastikan komponen PlayerShield ditemukan agar tidak terjadi error.
            if (playerShield != null)
            {
                // Aktifkan perisai pada Player.
                playerShield.ActivateShield();

                // Tampilkan pesan di Console Unity.
                Debug.Log("MAGIC SHIELD BERHASIL DIAMBIL!");

                // Hapus item dari scene setelah diambil.
                Destroy(gameObject);
            }
        }
    }
}