using UnityEngine;

public class Basket_GoalTrigger : MonoBehaviour
{
    public Basket_NetSwish net;
    public float referenceSpeed = 8f;        // kecepatan bola yang dianggap "kuat"
    public float maxHorizontalOffset = 0.55f; // batas toleransi jarak X pusat bola dari tengah ring
    public System.Action onScore;

    private float lastScoreTime = -1f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!(other.CompareTag("Ball") || other.name == "ball")) return;

        Rigidbody2D rb = other.attachedRigidbody;
        float speed = rb != null ? rb.velocity.magnitude : referenceSpeed;

        // Efek goyangan jaring tetap aktif meski bola hanya menyerempet
        if (net != null) net.Swish(other.transform.position, speed / referenceSpeed);

        if (rb == null) return;

        // 1. Bola harus bergerak turun cukup jelas (bukan nyenggol samping/bawah)
        if (rb.velocity.y >= -0.8f) return;

        // 2. Pusat bola harus masuk lewat tengah lubang ring, bukan nyerempet sisi luar jaring
        float dx = Mathf.Abs(other.transform.position.x - transform.position.x);
        if (dx > maxHorizontalOffset) return;

        // 3. Posisi bola saat menyentuh trigger tidak boleh sudah berada di bawah jaring
        if (other.transform.position.y < transform.position.y - 0.1f) return;

        // 4. Cooldown 1 detik agar tidak double score dalam satu lemparan
        if (Time.time - lastScoreTime >= 1f)
        {
            lastScoreTime = Time.time;

            BallSlingshot slingshot = other.GetComponent<BallSlingshot>();
            if (slingshot != null)
            {
                slingshot.StartGoalReset();
            }

            onScore?.Invoke();
        }
    }
}