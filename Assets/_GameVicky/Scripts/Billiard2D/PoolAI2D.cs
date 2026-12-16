// =====================================================================================
//  PoolAI2D.cs  -  LAWAN KOMPUTER
// -------------------------------------------------------------------------------------
//  Cara komputer memilih tembakan (fungsi Plan):
//    1. Collect()  : untuk setiap (bola target, kantong) cek apakah tembakan MUNGKIN:
//                    - sudut masuk ke kantong masuk akal
//                    - jalur bola putih -> "ghost ball" tidak terhalang bola lain
//                    - jalur bola target -> kantong tidak terhalang
//                    Tiap kandidat diberi skor (sudut kecil & jarak dekat = skor tinggi).
//    2. Plan()     : pilih kandidat (level rendah memilih acak, level tinggi memilih skor terbaik),
//                    hitung arah tembak + kekuatan, lalu TAMBAHKAN KESALAHAN ACAK sesuai level.
//  "Ghost ball" = posisi bola putih saat tepat menyentuh bola target, sejajar dengan arah menuju kantong.
//
//  TINGKAT KESULITAN dibuat dari: besar kesalahan bidikan (Sigma), kesalahan kekuatan (PowerNoise),
//  dan cara memilih tembakan. Lihat fungsi Sigma() dan PowerNoise() di bawah.
// =====================================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    // Hasil rencana tembakan komputer.
    public struct AIShot
    {
        public float angle;        // arah tembak (derajat)
        public float power;        // kekuatan 0..1
        public int calledPocket;   // kantong yang dipanggil (hanya untuk bola 8), -1 = tidak ada
        public Vector2 spin;       // spin (saat ini selalu nol)
    }

    // Satu kemungkinan tembakan (bola target + kantong).
    public struct Cand
    {
        public Ball target;
        public int pocket;
        public float score;        // makin besar makin baik
        public Vector2 ghost;      // posisi ghost ball
        public float dCG, dBP, cosCut;   // jarak putih->ghost, jarak target->kantong, kosinus sudut potong
    }

    public static class PoolAI2D
    {
        static readonly List<Cand> tmp = new List<Cand>();   // list sementara (dipakai ulang agar hemat memori)

        // ---- [1] PENGATUR TINGKAT KESULITAN ----------------------------------------
        // Kesalahan bidikan (derajat). Makin kecil = makin akurat.
        static float Sigma(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Mudah: return 3.0f;
                case Difficulty.Normal: return 1.0f;
                case Difficulty.Sulit: return 0.35f;
                default: return 0.08f;     // Master
            }
        }

        // Kesalahan kekuatan (persen). Makin kecil = tembakan makin pas.
        static float PowerNoise(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Mudah: return 0.20f;
                case Difficulty.Normal: return 0.07f;
                case Difficulty.Sulit: return 0.03f;
                default: return 0.01f;
            }
        }

        // ---- [2] ALAT BANTU GEOMETRI ----------------------------------------------
        // Jarak titik p ke ruas garis a-b (dipakai untuk memeriksa jalur terhalang).
        static float SegDist(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(Vector2.Dot(ab, ab), 1e-6f));
            return (a + ab * t - p).magnitude;
        }

        // Memperkirakan power yang dibutuhkan: bola target harus cukup cepat untuk sampai ke kantong,
        // ditambah kehilangan energi karena gesekan dan sudut potong.
        static float PowerFor(float dCG, float dBP, float cosCut)
        {
            float vb = (Mathf.Sqrt(2f * Cfg.RollDecel * dBP) + 0.9f) / 0.70f;
            float vcImp = vb / Mathf.Clamp(cosCut * 0.93f, 0.25f, 1f);
            float v0 = Mathf.Sqrt(vcImp * vcImp + 2f * 1.7f * dCG) / 0.80f + 0.4f;
            v0 = Mathf.Clamp(v0 * 1.04f, Cfg.MinSpeed, Cfg.MaxSpeed);
            return Cfg.SpeedToPower(v0);
        }

        // ---- [3] MENCARI SEMUA TEMBAKAN YANG MUNGKIN -------------------------------
        public static void Collect(Vector2 C, List<Ball> objs, List<Ball> targets, PoolPhysics ph, List<Cand> list)
        {
            list.Clear();
            float clear = 2f * Cfg.R * 1.04f;                     // jarak minimum agar jalur dianggap bersih
            float hx = Cfg.L * 0.5f - Cfg.R, hy = Cfg.W * 0.5f - Cfg.R;
            for (int ti = 0; ti < targets.Count; ti++)
            {
                Ball tb = targets[ti];
                Vector2 B = tb.pos;
                for (int i = 0; i < 6; i++)                       // coba tiap kantong
                {
                    Vector2 P = ph.pocketAim[i];
                    Vector2 BP = P - B;
                    float dBP = BP.magnitude;
                    if (dBP < 0.2f) continue;
                    Vector2 tdir = BP / dBP;                      // arah bola target menuju kantong
                    float cosEntry = Vector2.Dot(tdir, -ph.pocketIn[i]);   // seberapa lurus masuk ke kantong
                    float minEntry = i < 4 ? 0.55f : 0.65f;
                    if (cosEntry < minEntry) continue;            // terlalu miring: sulit masuk
                    Vector2 G = B - tdir * (2f * Cfg.R);          // posisi ghost ball
                    if (Mathf.Abs(G.x) > hx || Mathf.Abs(G.y) > hy) continue;   // ghost di luar meja
                    Vector2 CG = G - C;
                    float dCG = CG.magnitude;
                    if (dCG < 0.1f) continue;
                    float cosCut = Vector2.Dot(CG / dCG, tdir);   // 1 = tembakan lurus, makin kecil = potongan makin tipis
                    if (cosCut < 0.3f) continue;
                    // jalur terhalang bola lain?
                    bool blocked = false;
                    for (int oi = 0; oi < objs.Count; oi++)
                    {
                        Ball o = objs[oi];
                        if (o == tb) continue;
                        if (SegDist(C, G, o.pos) < clear || SegDist(B, P, o.pos) < clear) { blocked = true; break; }
                    }
                    if (blocked) continue;
                    // simpan kandidat + skor
                    Cand c = new Cand();
                    c.target = tb; c.pocket = i; c.ghost = G; c.dCG = dCG; c.dBP = dBP; c.cosCut = cosCut;
                    c.score = cosCut * 100f - dCG * 3f - dBP * 5f + cosEntry * 25f - (i >= 4 ? 6f : 0f);
                    list.Add(c);
                }
            }
        }

        // Skor tembakan terbaik jika bola putih berada di posisi p (dipakai saat memilih posisi "bola di tangan").
        static float BestScoreFrom(Vector2 p, List<Ball> objs, List<Ball> targets, PoolPhysics ph)
        {
            Collect(p, objs, targets, ph, tmp);
            float best = -1000f;
            for (int i = 0; i < tmp.Count; i++) if (tmp[i].score > best) best = tmp[i].score;
            return best;
        }

        // Apakah titik p menimpa salah satu bola?
        static bool Overlaps(Vector2 p, List<Ball> objs)
        {
            for (int i = 0; i < objs.Count; i++)
                if ((objs[i].pos - p).sqrMagnitude < (2.3f * Cfg.R) * (2.3f * Cfg.R)) return true;
            return false;
        }

        // ---- [4] MEMILIH POSISI BOLA PUTIH SAAT "BOLA DI TANGAN" -------------------
        // Level Mudah: acak. Level lain: coba banyak titik di meja, pilih yang memberi tembakan terbaik.
        public static Vector2 ChoosePlacement(List<Ball> objs, List<Ball> targets, PoolPhysics ph, Difficulty d, bool kitchenOnly, bool isBreak)
        {
            float xMin = -Cfg.L * 0.5f + Cfg.R + 0.05f;
            float xMax = kitchenOnly ? Cfg.HeadX : Cfg.L * 0.5f - Cfg.R - 0.05f;
            float yMax = Cfg.W * 0.5f - Cfg.R - 0.05f;
            if (isBreak)   // posisi break: di belakang garis, dekat tengah
            {
                float yr = (d == Difficulty.Mudah) ? Random.Range(-1f, 1f) : Random.Range(-0.4f, 0.4f);
                return new Vector2(Cfg.HeadX - Random.Range(0f, 0.4f), yr);
            }
            Vector2 best = new Vector2(Mathf.Min(Cfg.HeadX, xMax), 0f);
            float bestScore = -99999f;
            List<Vector2> valid = new List<Vector2>();
            for (float x = xMin; x <= xMax; x += 0.28f)
            {
                for (float y = -yMax; y <= yMax; y += 0.28f)
                {
                    Vector2 p = new Vector2(x, y);
                    if (Overlaps(p, objs)) continue;
                    valid.Add(p);
                    if (d == Difficulty.Mudah) continue;
                    float s = BestScoreFrom(p, objs, targets, ph);
                    if (s > bestScore) { bestScore = s; best = p; }
                }
            }
            if (valid.Count == 0) return best;
            if (d == Difficulty.Mudah || bestScore < -900f) return valid[Random.Range(0, valid.Count)];
            return best;
        }

        // Kantong yang paling dekat dengan titik B (dipakai untuk "memanggil" kantong bola 8).
        static int NearestPocket(Vector2 B, PoolPhysics ph)
        {
            int bi = 0; float bd = 1e9f;
            for (int i = 0; i < 6; i++)
            {
                float d = (ph.pocketPos[i] - B).sqrMagnitude;
                if (d < bd) { bd = d; bi = i; }
            }
            return bi;
        }

        // ---- [5] RENCANA TEMBAKAN (fungsi utama AI) --------------------------------
        public static AIShot Plan(Vector2 cuePos, List<Ball> objs, List<Ball> targets, PoolPhysics ph, Difficulty d, bool isBreak)
        {
            AIShot s = new AIShot();
            s.calledPocket = -1;
            s.spin = Vector2.zero;
            s.power = 0.5f;
            float sigma = Sigma(d);

            // a. BREAK: tembak ujung segitiga dengan kuat
            if (isBreak)
            {
                Vector2 dir = (new Vector2(Cfg.FootX, 0f) - cuePos).normalized;
                s.angle = Cfg.AngleOf(dir) + Cfg.Gauss() * sigma * 0.6f;
                s.power = (d == Difficulty.Mudah) ? Random.Range(0.72f, 0.92f) : Random.Range(0.9f, 1f);
                return s;
            }

            // b. cari tembakan yang mungkin
            List<Cand> cands = new List<Cand>();
            Collect(cuePos, objs, targets, ph, cands);
            bool useCand = cands.Count > 0;
            if (d == Difficulty.Mudah && useCand && Random.value < 0.25f) useCand = false;   // level Mudah kadang "asal tembak"

            if (useCand)
            {
                cands.Sort((a, b) => b.score.CompareTo(a.score));     // skor terbaik di depan
                int idx = 0;
                if (d == Difficulty.Mudah) idx = Random.Range(0, cands.Count);   // Mudah: acak
                else if (d == Difficulty.Normal) idx = Random.value < 0.35f ? Mathf.Min(cands.Count - 1, Random.Range(1, 3)) : 0;   // Normal: kadang tidak memilih yang terbaik
                Cand c = cands[idx];                                   // Sulit & Master: selalu yang terbaik
                Vector2 dir = (c.ghost - cuePos).normalized;
                s.angle = Cfg.AngleOf(dir) + Cfg.Gauss() * sigma;      // arah + kesalahan acak
                float p = PowerFor(c.dCG, c.dBP, c.cosCut);
                p *= 1f + Random.Range(-1f, 1f) * PowerNoise(d);       // kekuatan + kesalahan acak
                s.power = Mathf.Clamp(p, 0.1f, 1f);
                if (c.target.IsEight) s.calledPocket = c.pocket;       // bola 8 harus dipanggil
                return s;
            }

            // c. tidak ada tembakan bersih: tembak bola target terdekat (utamakan yang jalurnya bebas)
            Ball pick = null;
            float bestKey = 1e9f;
            for (int ti = 0; ti < targets.Count; ti++)
            {
                Ball tb = targets[ti];
                float dist = (tb.pos - cuePos).magnitude;
                bool free = true;
                for (int oi = 0; oi < objs.Count; oi++)
                {
                    if (objs[oi] == tb) continue;
                    if (SegDist(cuePos, tb.pos, objs[oi].pos) < 2f * Cfg.R * 1.04f) { free = false; break; }
                }
                float key = dist + (free ? 0f : 1000f);
                if (key < bestKey) { bestKey = key; pick = tb; }
            }
            if (pick == null && objs.Count > 0) pick = objs[0];
            if (pick == null) { s.angle = Random.Range(0f, 360f); s.power = 0.3f; return s; }

            Vector2 d2 = pick.pos - cuePos;
            float dist2 = d2.magnitude;
            d2 /= Mathf.Max(dist2, 0.001f);
            s.angle = Cfg.AngleOf(d2) + Cfg.Gauss() * sigma * 1.3f;
            float sp = Mathf.Clamp(Mathf.Sqrt(2f * 1.8f * (dist2 + 0.5f)) / 0.8f + 0.5f, Cfg.MinSpeed, 10f);
            s.power = Mathf.Clamp(Cfg.SpeedToPower(sp) * (1f + Random.Range(-1f, 1f) * PowerNoise(d)), 0.1f, 1f);
            if (pick.IsEight) s.calledPocket = NearestPocket(pick.pos, ph);
            return s;
        }
    }
}
