using UnityEngine;

public class Basket_GoalTrigger : MonoBehaviour
{
    [Header("Referensi Objek")]
    public Basket_NetSwish net;
    [Tooltip("Letakkan Empty Object tepat di titik tengah mulut ring besi bagian atas")]
    public Transform rimEntryPoint;

    [Header("Pengaturan Deteksi Masuk Ring")]
    public float referenceSpeed = 8f;
    public float rimInnerRadius = 0.42f; // setengah lebar lubang dalam ring besi
    public float maxEntryDuration = 0.8f; // toleransi waktu bola memantul bibir ring lalu masuk
    public System.Action onScore;

    private float lastScoreTime = -1f;
    private float enteredRimTime = -10f;
    private Rigidbody2D trackedBallRb;

    private void FixedUpdate()
    {
        if (trackedBallRb == null)
        {
            GameObject ballObj = GameObject.FindGameObjectWithTag("Ball");
            if (ballObj == null) ballObj = GameObject.Find("ball");
            if (ballObj != null) trackedBallRb = ballObj.GetComponent<Rigidbody2D>();
        }

        if (trackedBallRb == null) return;

        Vector3 gatePos = rimEntryPoint != null ? rimEntryPoint.position : (transform.position + Vector3.up * 0.45f);
        float dx = Mathf.Abs(trackedBallRb.transform.position.x - gatePos.x);
        float dy = trackedBallRb.transform.position.y - gatePos.y;

        // Tahap 1: Bola melewati tepat di atas/mulut bibir ring besi
        if (dx <= rimInnerRadius && dy >= -0.05f && dy <= 0.45f)
        {
            enteredRimTime = Time.time;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!(other.CompareTag("Ball") || other.name == "ball")) return;

        Rigidbody2D rb = other.attachedRigidbody;
        float speed = rb != null ? rb.velocity.magnitude : referenceSpeed;

        // Jaring tetap bergoyang jika tersenggol dari luar
        if (net != null) net.Swish(other.transform.position, speed / referenceSpeed);

        if (rb == null) return;

        // Tahap 2: Bola wajib sudah melewati mulut ring atas sebelum menyentuh bagian dalam jaring
        if (Time.time - enteredRimTime > maxEntryDuration) return;

        // Bola wajib bergerak turun menembus ring
        if (rb.velocity.y >= -0.3f) return;

        // Pusat bola wajib berada di dalam lubang ring (bukan menyenggol sisi luar jaring)
        Vector3 gatePos = rimEntryPoint != null ? rimEntryPoint.position : transform.position;
        if (Mathf.Abs(other.transform.position.x - gatePos.x) > rimInnerRadius) return;

        if (Time.time - lastScoreTime >= 1f)
        {
            lastScoreTime = Time.time;
            enteredRimTime = -10f; // kunci agar tidak terhitung dua kali

            BallSlingshot slingshot = other.GetComponent<BallSlingshot>();
            if (slingshot != null)
            {
                slingshot.StartGoalReset();
            }

            onScore?.Invoke();
        }
    }
}
