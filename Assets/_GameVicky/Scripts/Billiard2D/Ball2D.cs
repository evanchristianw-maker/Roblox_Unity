using UnityEngine;

namespace Billiard2D
{
    /// <summary>Data satu bola: posisi, kecepatan, putaran 3D (omega) dan orientasi untuk efek menggelinding.</summary>
    public class Ball
    {
        public int number;                       // 0 = putih, 1-7 solid, 8 hitam, 9-15 stripe
        public Vector2 pos, vel, preVel;
        public float wx, wy, wz;                 // kecepatan sudut (rad/s); z = putaran samping
        public Vector3 ex = Vector3.right, ey = Vector3.up, ez = Vector3.forward;  // sumbu lokal dalam dunia
        public bool pocketed, sliding;
        public int pocketIndex = -1;
        public float dropT = -1f;
        public Vector2 dropFrom, dropTo;

        // visual
        public GameObject root;
        public Transform tr, shadowTr;
        public Renderer rend;
        public SpriteRenderer spriteRend, shadowSr;
        public Material mat;

        public bool IsCue { get { return number == 0; } }
        public bool IsSolid { get { return number >= 1 && number <= 7; } }
        public bool IsStripe { get { return number >= 9; } }
        public bool IsEight { get { return number == 8; } }
        public bool Moving { get { return vel.sqrMagnitude > 1e-8f || sliding; } }

        public static Vector3 Rotate(Vector3 v, Vector3 k, float ang)
        {
            return RotateCS(v, k, Mathf.Cos(ang), Mathf.Sin(ang));
        }

        public static Vector3 RotateCS(Vector3 v, Vector3 k, float c, float s)
        {
            return v * c + Vector3.Cross(k, v) * s + k * (Vector3.Dot(k, v) * (1f - c));
        }

        /// <summary>Angka menghadap penonton, dengan sedikit rotasi acak supaya tiap bola berbeda.</summary>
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

        public void Renormalize()
        {
            ex.Normalize();
            ey = (ey - ex * Vector3.Dot(ex, ey)).normalized;
            ez = Vector3.Cross(ex, ey);
        }
    }
}
