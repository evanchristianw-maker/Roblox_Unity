using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class BackgroundFit : MonoBehaviour
{
    private void Start()
    {
        Fit();
    }

    private void Fit()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr.sprite == null) return;

        // Ukuran layar dalam unit dunia
        float camH = cam.orthographicSize * 2f;
        float camW = camH * cam.aspect;

        // Ukuran gambar dalam unit dunia (saat scale = 1)
        Vector2 size = sr.sprite.bounds.size;

        // Besarkan sampai menutupi seluruh layar
        float scale = Mathf.Max(camW / size.x, camH / size.y);

        transform.localScale = new Vector3(scale, scale, 1f);
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
    }
}