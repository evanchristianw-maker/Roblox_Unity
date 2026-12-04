
using UnityEngine;

public class MagicShieldPickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerShield playerShield = other.GetComponent<PlayerShield>();

            if (playerShield != null)
            {
                playerShield.ActivateShield();

                Debug.Log("MAGIC SHIELD BERHASIL DIAMBIL!");

                Destroy(gameObject);
            }
        }
    }
}
