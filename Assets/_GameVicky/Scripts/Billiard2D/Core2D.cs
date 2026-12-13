using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    public enum Difficulty { Mudah, Normal, Sulit, Master }
    public enum GState { Menu, PlacingCue, Aiming, Shooting, BallsMoving, AIThinking, AIAiming, GameOver }

    /// <summary>Konstanta meja & fisika. Satuan dunia: meja 10 x 5, bola berjari-jari 0.16.</summary>
    public static class Cfg
    {
        public const float L = 10f;            // panjang area main (X)
        public const float W = 5f;             // lebar area main (Y)
        public const float R = 0.16f;          // jari-jari bola
        public const float Cush = 0.40f;       // tebal bantalan (visual)
        public const float Rail = 0.75f;       // tebal kayu (visual)
        public const float HeadX = -2.5f;      // head string
        public const float FootX = 2.5f;       // foot spot

        public const float G = 38.6f;          // "gravitasi" (unit/s^2)
        public const float MuSlide = 0.2f;     // gesekan saat bola tergelincir
        public const float RollDecel = 1.6f;   // perlambatan saat menggelinding
        public const float StopSpeed = 0.035f;
        public const float PivotDecel = 30f;   // peluruhan putaran samping
        public const float EBall = 0.96f;      // pantulan bola-bola
        public const float MuWall = 0.2f;      // gesekan bola-bantalan
        public const float MinSpeed = 1.2f;
        public const float MaxSpeed = 32f;
        public const float OffMax = 0.55f;     // offset maksimum pukulan (dalam jari-jari bola)
        public const float Step = 1f / 600f;   // langkah fisika

        public static float PowerToSpeed(float p)
        {
            return Mathf.Lerp(MinSpeed, MaxSpeed, Mathf.Pow(Mathf.Clamp01(p), 1.5f));
        }

        public static float SpeedToPower(float s)
        {
            return Mathf.Pow(Mathf.Clamp01((s - MinSpeed) / (MaxSpeed - MinSpeed)), 1f / 1.5f);
        }

        public static Vector2 Dir(float angleDeg)
        {
            float r = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        }

        public static float AngleOf(Vector2 d)
        {
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        public static float Gauss()
        {
            float u1 = 1f - Random.value;
            float u2 = Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }

        public static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }
    }
}
