using UnityEngine;

public class Basket_GoalTrigger : MonoBehaviour
{
    public Basket_NetSwish net;
    public float referenceSpeed = 8f;     // kecepatan bola yang dianggap "kuat"
    public System.Action onScore;

    private float lastScoreTime = -1f;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!(other.CompareTag("Ball") || other.name == "ball")) return;

        Rigidbody2D rb = other.attachedRigidbody;
        float speed = rb != null ? rb.velocity.magnitude : referenceSpeed;

        // Posisi bola menentukan kolom jaring mana yang bergerak lebih dulu dan lebih kuat
        if (net != null) net.Swish(other.transform.position, speed / referenceSpeed);

        // Hanya hitung masuk/skor jika bola jatuh dari atas ring & melewati cooldown 1 detik
        if (rb != null && rb.velocity.y < 0f && Time.time - lastScoreTime >= 1f)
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