using UnityEngine;

// Script untuk item Power-Up Speed Boost yang bisa diambil oleh Player.
public class SpeedBoostPickup : MonoBehaviour
{
    private bool isCollected = false; // Mencegah item diambil lebih dari sekali.

    // Dipanggil saat ada Collider2D masuk ke area trigger item.
    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPickup(other);
    }

    // Dipanggil selama Collider2D masih berada di area trigger.
    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPickup(other);
    }

    // Memeriksa apakah item disentuh Player, lalu memberikan efeknya.
    private void CheckPickup(Collider2D other)
    {
        if (isCollected)
            return;

        // Cari PlayerMovement pada objek yang bersentuhan.
        PlayerMovement playerMovement =
            other.GetComponentInParent<PlayerMovement>();

        if (playerMovement == null)
            return;

        // Pastikan objek tersebut adalah Player.
        if (!playerMovement.gameObject.CompareTag("Player"))
            return;

        // Tandai bahwa Power-Up sudah diambil.
        isCollected = true;

        Debug.Log("POWER-UP SPEED BOOST BERHASIL DIAMBIL!");

        // Aktifkan efek Speed Boost pada Player.
        playerMovement.ActivateSpeedBoost();

        // Putar suara ketika Power-Up diambil.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySpeedBoostSound();
        }

        // Hilangkan Power-Up dari permainan.
        Destroy(gameObject);
    }
}