// =====================================================================================
//  Core2D.cs  -  PENGATURAN UTAMA GAME (angka-angka yang bisa kamu ubah)
// -------------------------------------------------------------------------------------
//  Isi file ini:
//    1. enum Difficulty  -> 4 tingkat kesulitan komputer
//    2. enum GState      -> "status" game (menu, membidik, bola bergerak, dst.)
//    3. class Cfg        -> semua konstanta: ukuran meja, gesekan, kecepatan, dll.
//
//  Kalau dosen bertanya "ini angka-angka fisikanya di mana?"  -> jawabannya di class Cfg.
// =====================================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    // ---- [1] TINGKAT KESULITAN -------------------------------------------------------
    // Dipakai oleh menu (pilih level) dan oleh PoolAI2D (semakin tinggi, semakin akurat).
    public enum Difficulty { Mudah, Normal, Sulit, Master }

    // ---- [2] STATUS GAME (state machine) ---------------------------------------------
    // Game selalu berada di salah satu status ini. Perpindahan status diatur di PoolGame2D.
    public enum GState
    {
        Menu,         // menu utama (di belakangnya ada demo break otomatis)
        PlacingCue,   // pemain menaruh bola putih ("bola di tangan")
        Aiming,       // giliran pemain: membidik & menarik tongkat
        Shooting,     // animasi tongkat bergerak maju (sesaat sebelum bola terpukul)
        BallsMoving,  // bola-bola bergerak, fisika berjalan
        AIThinking,   // komputer "berpikir" (jeda sebentar)
        AIAiming,     // komputer memutar bidikan & menarik tongkat
        GameOver      // layar menang/kalah
    }

    // ---- [3] KONSTANTA ---------------------------------------------------------------
    /// <summary>
    /// Satuan dunia: meja area-main 10 x 5 unit, jari-jari bola 0.16 unit.
    /// CATATAN: ukuran meja di sini harus sama dengan Tools/generate_assets.py
    /// (gambar meja dibuat dengan ukuran yang sama).
    /// </summary>
    public static class Cfg
    {
        // --- ukuran meja ---
        public const float L = 10f;            // panjang area main (sumbu X)
        public const float W = 5f;             // lebar area main (sumbu Y)
        public const float R = 0.16f;          // jari-jari bola
        public const float Cush = 0.40f;       // tebal bantalan (hanya untuk gambar)
        public const float Rail = 0.75f;       // tebal kayu pinggir (hanya untuk gambar)
        public const float HeadX = -2.5f;      // garis "head string" (batas area break)
        public const float FootX = 2.5f;       // "foot spot" = posisi ujung segitiga bola

        // --- fisika (ubah di sini kalau bola terasa terlalu licin / berat) ---
        public const float G = 38.6f;          // "gravitasi" skala meja (unit/detik^2)
        public const float MuSlide = 0.2f;     // gesekan saat bola TERGELINCIR di kain
        public const float RollDecel = 1.6f;   // perlambatan saat bola MENGGELINDING (makin besar = berhenti lebih cepat)
        public const float StopSpeed = 0.035f; // di bawah kecepatan ini bola dianggap berhenti
        public const float PivotDecel = 30f;   // seberapa cepat putaran samping (side spin) hilang
        public const float EBall = 0.96f;      // kekenyalan tumbukan bola-bola (1 = lenting sempurna)
        public const float MuWall = 0.2f;      // gesekan bola dengan bantalan (membuat side spin berpengaruh)
        public const float MinSpeed = 1.2f;    // kecepatan pukulan paling lemah
        public const float MaxSpeed = 32f;     // kecepatan pukulan paling kuat (power 100%)
        public const float OffMax = 0.55f;     // titik pukul maksimum dari tengah bola (dalam jari-jari)
        public const float Step = 1f / 600f;   // langkah fisika: 600 kali per detik (supaya bola cepat tidak menembus bantalan)

        // --- konversi power (0..1) <-> kecepatan ---
        // Pangkat 1.5 membuat power rendah lebih halus (lebih mudah mengatur pukulan pelan).
        public static float PowerToSpeed(float p)
        {
            return Mathf.Lerp(MinSpeed, MaxSpeed, Mathf.Pow(Mathf.Clamp01(p), 1.5f));
        }

        public static float SpeedToPower(float s)
        {
            return Mathf.Pow(Mathf.Clamp01((s - MinSpeed) / (MaxSpeed - MinSpeed)), 1f / 1.5f);
        }

        // --- alat bantu sudut ---
        // Sudut (derajat) -> vektor arah. 0 derajat = ke kanan, 90 = ke atas.
        public static Vector2 Dir(float angleDeg)
        {
            float r = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
        }

        // Kebalikannya: vektor arah -> sudut (derajat).
        public static float AngleOf(Vector2 d)
        {
            return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }

        // Angka acak berdistribusi normal (lonceng). Dipakai AI untuk membuat "kesalahan bidikan".
        public static float Gauss()
        {
            float u1 = 1f - Random.value;
            float u2 = Random.value;
            return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
        }

        // Mengacak urutan list (dipakai saat menyusun bola di segitiga).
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
