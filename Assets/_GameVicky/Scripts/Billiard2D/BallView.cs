// =====================================================================================
//  BallView.cs  -  OBJEK BOLA DI SCENE (komponen yang menempel di Ball_0 ... Ball_15)
// -------------------------------------------------------------------------------------
//  Setiap bola adalah GameObject di Hierarchy:
//      Balls/Ball_1
//        └─ Sphere   (Quad dengan material bola + shader BallSphere + tekstur ball_01.png)
//      Balls/Shadows/Shadow_1  (sprite bayangan)
//  Script ini hanya "penyimpan tautan" supaya PoolGame2D tahu bola nomor berapa
//  memakai objek mana. Tidak ada logika di sini.
// =====================================================================================
using UnityEngine;

namespace Billiard2D
{
    public class BallView : MonoBehaviour
    {
        public int number;            // nomor bola (0 = putih)
        public Renderer rend;         // renderer Quad bola (berisi material shader BallSphere)
        public Transform shadow;      // objek bayangan bola
        public SpriteRenderer shadowSr;
    }
}
