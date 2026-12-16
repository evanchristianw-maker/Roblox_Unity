using UnityEngine;

// Script untuk menggerakkan gelembung ke atas
// dan menghapusnya setelah keluar dari batas atas kamera.
public class BubbleMovement : MonoBehaviour
{
    public float speed = 1f;  // Kecepatan naik (satuan unit per detik).
    public Camera cameraRef;  // Kamera acuan untuk menentukan batas atas layar.

    // Dipanggil setiap frame.
    void Update()
    {
        // Gerakkan gelembung ke atas.
        // Time.deltaTime membuat kecepatan tidak bergantung pada frame rate.
        transform.Translate(
            Vector3.up * speed * Time.deltaTime
        );

        // Jika kamera belum diatur, lewati pengecekan batas.
        if (cameraRef == null)
            return;

        // Hitung posisi Y batas atas kamera (berlaku untuk kamera Orthographic).
        // orthographicSize adalah setengah tinggi area pandang kamera.
        float cameraTop =
            cameraRef.transform.position.y +
            cameraRef.orthographicSize;

        // Hapus gelembung jika sudah melewati batas atas sejauh 1 unit.
        if (transform.position.y > cameraTop + 1f)
        {
            Destroy(gameObject);
        }
    }
}