// =====================================================================================
//  Ball2D.cs  -  DATA SATU BOLA (class Ball)
// -------------------------------------------------------------------------------------
//  Class ini hanya menyimpan DATA bola (posisi, kecepatan, putaran, status).
//  - Perhitungan geraknya ada di PoolPhysics.cs
//  - Objek yang tampak di layar (gambar bola, bayangan) ada di BallView.cs
//    dan sudah dibuat sebagai objek di Hierarchy (Ball_0 ... Ball_15).
// =====================================================================================
using UnityEngine;

namespace Billiard2D
{
    public class Ball
    {
        // ---- identitas ----
        public int number;                       // 0 = bola putih, 1-7 solid, 8 hitam, 9-15 stripe

        // ---- keadaan fisika ----
        public Vector2 pos, vel, preVel;         // posisi, kecepatan, kecepatan langkah sebelumnya
        public float wx, wy, wz;                 // kecepatan sudut (rad/detik). wx,wy = putaran atas/bawah, wz = putaran samping
        public bool pocketed;                    // true = sudah masuk kantong
        public bool sliding;                     // true = masih tergelincir (belum menggelinding murni)
        public int pocketIndex = -1;             // masuk ke kantong nomor berapa (0-5)

        // ---- orientasi bola (supaya angka ikut berputar saat menggelinding) ----
        // Tiga sumbu lokal bola dalam koordinat dunia. Dikirim ke shader tiap frame.
        public Vector3 ex = Vector3.right, ey = Vector3.up, ez = Vector3.forward;

        // ---- animasi jatuh ke kantong ----
        public float dropT = -1f;                // -1 = tidak sedang jatuh; >=0 = waktu animasi
        public Vector2 dropFrom, dropTo;

        // ---- tautan ke objek visual di scene (diisi oleh PoolGame2D.MakeBall) ----
        public BallView view;
        public Transform tr, shadowTr;
        public SpriteRenderer shadowSr;
        public Material mat;                     // material bola (shader BallSphere)
        public GameObject root;

        // ---- properti bantu (dibaca oleh aturan permainan) ----
        public bool IsCue { get { return number == 0; } }
        public bool IsSolid { get { return number >= 1 && number <= 7; } }
        public bool IsStripe { get { return number >= 9; } }
        public bool IsEight { get { return number == 8; } }
        // Bola dianggap "bergerak" jika masih punya kecepatan atau masih tergelincir.
        public bool Moving { get { return vel.sqrMagnitude > 1e-8f || sliding; } }

        // ---- matematika rotasi (rumus Rodrigues) ----
        // Memutar vektor v mengelilingi sumbu k (satuan) sebesar sudut ang (radian).
        public static Vector3 Rotate(Vector3 v, Vector3 k, float ang)
        {
            return RotateCS(v, k, Mathf.Cos(ang), Mathf.Sin(ang));
        }

        // Versi cepat: cos & sin sudah dihitung (dipanggil 3x per langkah fisika per bola).
        public static Vector3 RotateCS(Vector3 v, Vector3 k, float c, float s)
        {
            return v * c + Vector3.Cross(k, v) * s + k * (Vector3.Dot(k, v) * (1f - c));
        }

        /// <summary>Orientasi awal: angka menghadap penonton + sedikit rotasi acak supaya tiap bola berbeda.</summary>
        public void InitOrientation()
        {
            Vector3 x = new Vector3(0f, 0f, 1f), y = new Vector3(0f, 1f, 0f), z = new Vector3(-1f, 0f, 0f);
            float roll = Random.Range(0f, Mathf.PI * 2f);
            float tx = Random.Range(-0.4f, 0.4f), ty = Random.Range(-0.4f, 0.4f);
            Vector3 kz = new Vector3(0f, 0f, 1f), kx = new Vector3(1f, 0f, 0f), ky = new Vector3(0f, 1f, 0f);
            x = Rotate(Rotate(Rotate(x, kz, roll), kx, tx), ky, ty);
            y = Rotate(Rotate(Rotate(y, kz, roll), kx, tx), ky, ty);
            z = Rotate(Rotate(Rotate(z, kz, roll), kx, tx), ky, ty);
            ex = x; ey = y; ez = z;
        }

        // Merapikan sumbu agar tetap saling tegak lurus (kesalahan hitung kecil menumpuk seiring waktu).
        public void Renormalize()
        {
            ex.Normalize();
            ey = (ey - ex * Vector3.Dot(ex, ey)).normalized;
            ez = Vector3.Cross(ex, ey);
        }
    }
}
