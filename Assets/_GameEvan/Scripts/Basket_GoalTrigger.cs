using UnityEngine;

public class Basket_GoalTrigger : MonoBehaviour
{
    public Basket_NetSwish net;
    public float referenceSpeed = 8f;     // kecepatan bola yang dianggap "kuat"
    public System.Action onScore;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!(other.CompareTag("Ball") || other.name == "ball")) return;

        Rigidbody2D rb = other.attachedRigidbody;
        float speed = rb != null ? rb.velocity.magnitude : referenceSpeed;

        // posisi bola menentukan kolom mana yang bergerak lebih dulu dan lebih kuat
        if (net != null) net.Swish(other.transform.position, speed / referenceSpeed);

        if (rb != null && rb.velocity.y < 0f) onScore?.Invoke();   // skor hanya jika jatuh dari atas
    }

    // UJI SEMENTARA: tekan Space untuk menggoyang jaring. Hapus setelah selesai.
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && net != null) net.Swish();
    }
}