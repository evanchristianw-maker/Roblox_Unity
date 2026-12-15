using UnityEngine;

public class BallCollisionAudio : MonoBehaviour
{
    public float minImpactSpeed = 1.5f;
    public float maxImpactSpeed = 12f;
    public float cooldown = 0.08f;

    private float lastHitTime;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (Time.time - lastHitTime < cooldown) return;

        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;

        lastHitTime = Time.time;
        if (AudioManagerEvan.Instance != null)
        {
            float intensity = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, speed);
            AudioManagerEvan.Instance.PlayRimHit(Mathf.Lerp(0.35f, 1f, intensity));
        }
    }
}
