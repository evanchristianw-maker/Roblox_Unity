using UnityEngine;

public class SpeedBoostPickup : MonoBehaviour
{
    private bool isCollected = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckPickup(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        CheckPickup(other);
    }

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