// =====================================================================================
//  PoolPhysics.cs  -  MESIN FISIKA BILLIARD (buatan sendiri, tidak memakai Rigidbody Unity)
// -------------------------------------------------------------------------------------
//  Alasan tidak memakai fisika bawaan Unity: spin (putaran) bola perlu dikontrol penuh.
//
//  Urutan kerja setiap langkah (Step, 600x per detik):
//    1. Integrate()     -> gesekan kain + gerakkan bola + putar orientasi bola
//    2. CollideBalls()  -> tumbukan bola dengan bola
//    3. Cushions()      -> pantulan bola dengan bantalan (dinding)
//    4. Pockets()       -> cek bola masuk kantong
//
//  Fungsi lain:
//    Strike()  -> pukulan tongkat (mengatur kecepatan + spin awal bola putih)
//    Sweep()   -> "sinar" untuk garis bidik (mencari benturan pertama)
// =====================================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    // Satu ruas dinding bantalan: dari titik a ke b, n = arah normal (menghadap ke dalam meja).
    public struct Seg
    {
        public Vector2 a, b, n;
        public Seg(Vector2 a, Vector2 b, Vector2 n) { this.a = a; this.b = b; this.n = n; }
    }

    public class PoolPhysics
    {
        // ---- data meja ----
        public readonly List<Ball> balls;                       // semua bola (diisi oleh PoolGame2D)
        public readonly List<Seg> segs = new List<Seg>();       // dinding bantalan (6 ruas, ada celah di kantong)
        public readonly Vector2[] pocketPos = new Vector2[6];   // pusat tiap kantong
        public readonly float[] pocketCap = new float[6];       // radius tangkap tiap kantong
        public readonly Vector2[] pocketAim = new Vector2[6];   // titik bidik AI untuk tiap kantong
        public readonly Vector2[] pocketIn = new Vector2[6];    // arah "masuk" kantong (menuju ke dalam meja)

        // ---- event: PoolGame2D mendaftar di sini untuk suara & aturan ----
        public System.Action<Ball, Ball, float> BallHit;   // bola a menabrak bola b dengan kecepatan tertentu
        public System.Action<Ball, float> CushionHit;      // bola menabrak bantalan
        public System.Action<Ball, int> Pocketed;          // bola masuk kantong nomor i

        int stepCount;                                      // penghitung langkah (untuk merapikan orientasi berkala)

        // ---- [A] MEMBUAT DINDING & KANTONG ----------------------------------------------
        public PoolPhysics(List<Ball> balls)
        {
            this.balls = balls;
            float hx = Cfg.L * 0.5f, hy = Cfg.W * 0.5f;
            float gc = 0.46f;   // lebar celah di pojok (kantong pojok)
            float gs = 0.30f;   // setengah lebar celah di kantong samping

            // 6 ruas dinding: atas (2 ruas), bawah (2 ruas), kiri (1), kanan (1).
            segs.Add(new Seg(new Vector2(-hx + gc, hy), new Vector2(-gs, hy), new Vector2(0f, -1f)));
            segs.Add(new Seg(new Vector2(gs, hy), new Vector2(hx - gc, hy), new Vector2(0f, -1f)));
            segs.Add(new Seg(new Vector2(-hx + gc, -hy), new Vector2(-gs, -hy), new Vector2(0f, 1f)));
            segs.Add(new Seg(new Vector2(gs, -hy), new Vector2(hx - gc, -hy), new Vector2(0f, 1f)));
            segs.Add(new Seg(new Vector2(-hx, -hy + gc), new Vector2(-hx, hy - gc), new Vector2(1f, 0f)));
            segs.Add(new Seg(new Vector2(hx, -hy + gc), new Vector2(hx, hy - gc), new Vector2(-1f, 0f)));

            // Kantong 0-3 = pojok, 4-5 = tengah (atas & bawah).
            int i = 0;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    pocketPos[i] = new Vector2(sx * (hx + 0.04f), sz * (hy + 0.04f));
                    pocketCap[i] = 0.34f;
                    pocketAim[i] = new Vector2(sx * (hx + 0.05f), sz * (hy + 0.05f));
                    pocketIn[i] = new Vector2(-sx, -sz).normalized;
                    i++;
                }
            }
            for (int sz = -1; sz <= 1; sz += 2)
            {
                pocketPos[i] = new Vector2(0f, sz * (hy + 0.04f));
                pocketCap[i] = 0.28f;
                pocketAim[i] = new Vector2(0f, sz * (hy + 0.06f));
                pocketIn[i] = new Vector2(0f, -sz);
                i++;
            }
        }

        // ---- [B] PUKULAN TONGKAT --------------------------------------------------------
        /// <summary>
        /// Memberi bola putih kecepatan + spin awal.
        ///   a = titik pukul kiri/kanan (-1..1)  -> putaran samping (side spin)
        ///   b = titik pukul atas/bawah (-1..1)  -> topspin (+) / backspin (-)
        /// Pukulan tepat di tengah (a=b=0) membuat bola tergelincir dulu baru menggelinding.
        /// </summary>
        public static void Strike(Ball cue, Vector2 dir, float speed, float a, float b)
        {
            cue.vel = dir * speed;
            float k = 1.375f * speed / Cfg.R;   // faktor fisika bola pejal (2.5 x OffMax)
            cue.wx = -dir.y * k * b;
            cue.wy = dir.x * k * b;
            cue.wz = k * a;
            cue.sliding = true;
        }

        // ---- [C] SATU LANGKAH SIMULASI --------------------------------------------------
        /// <summary>Memajukan simulasi sebesar dt detik. Mengembalikan true jika masih ada bola bergerak.</summary>
        public bool Step(float dt)
        {
            int n = balls.Count;

            // 1. gesekan + gerak
            for (int i = 0; i < n; i++)
            {
                Ball b = balls[i];
                if (!b.pocketed) Integrate(b, dt);
            }
            // 2. tumbukan bola-bola (2 putaran supaya tumpukan bola di segitiga stabil)
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    Ball a = balls[i];
                    if (a.pocketed) continue;
                    for (int j = i + 1; j < n; j++)
                    {
                        Ball c = balls[j];
                        if (c.pocketed) continue;
                        CollideBalls(a, c);
                    }
                }
            }
            // 3 & 4. bantalan dan kantong
            for (int i = 0; i < n; i++)
            {
                Ball b = balls[i];
                if (b.pocketed) continue;
                Cushions(b);
                Pockets(b);
            }
            stepCount++;
            if ((stepCount & 255) == 0)
                for (int i = 0; i < n; i++) balls[i].Renormalize();

            bool any = false;
            for (int i = 0; i < n; i++) if (!balls[i].pocketed && balls[i].Moving) { any = true; break; }
            return any;
        }

        // ---- [D] GESEKAN KAIN: TERGELINCIR -> MENGGELINDING -----------------------------
        // u = kecepatan titik bola yang menyentuh kain.
        //   u != 0  -> bola TERGELINCIR: gesekan memperlambat bola dan mempercepat putarannya
        //   u == 0  -> bola MENGGELINDING murni: hanya ada hambatan kecil (RollDecel)
        // Inilah yang membuat efek follow (topspin) dan draw (backspin) terjadi secara alami.
        void Integrate(Ball b, float dt)
        {
            float R = Cfg.R;
            Vector2 v = b.vel;
            b.preVel = v;
            float ux = v.x - R * b.wy;
            float uy = v.y + R * b.wx;
            float um = Mathf.Sqrt(ux * ux + uy * uy);

            if (um > 0.03f)
            {
                // --- masih tergelincir ---
                b.sliding = true;
                float ix = ux / um, iy = uy / um;                    // arah gesekan
                float du = 3.5f * Cfg.MuSlide * Cfg.G * dt;           // seberapa banyak u berkurang dalam langkah ini
                float f = du > um ? um / du : 1f;                    // jika u habis di tengah langkah, hanya sebagian waktu yang tergelincir
                float dte = dt * f;
                v.x -= ix * Cfg.MuSlide * Cfg.G * dte;               // bola melambat
                v.y -= iy * Cfg.MuSlide * Cfg.G * dte;
                float aw = 2.5f * Cfg.MuSlide * Cfg.G / R * dte;     // putaran bertambah
                b.wx += -iy * aw;
                b.wy += ix * aw;
                if (f < 1f) { b.wy = v.x / R; b.wx = -v.y / R; }     // sudah menggelinding murni
            }
            else
            {
                // --- menggelinding murni ---
                b.sliding = false;
                float sp = v.magnitude;
                if (sp > 0f)
                {
                    float ns = sp - Cfg.RollDecel * dt;              // hambatan konstan
                    if (ns < Cfg.StopSpeed) { v = Vector2.zero; b.wx = 0f; b.wy = 0f; }   // berhenti
                    else { v *= ns / sp; b.wy = v.x / R; b.wx = -v.y / R; }
                }
                else { b.wx = 0f; b.wy = 0f; }
            }

            // putaran samping (side spin) pelan-pelan hilang
            float az = Cfg.PivotDecel * dt;
            if (Mathf.Abs(b.wz) <= az) b.wz = 0f; else b.wz -= Mathf.Sign(b.wz) * az;

            // gerakkan bola
            b.vel = v;
            b.pos += v * dt;

            // putar orientasi bola (untuk tampilan angka yang berputar)
            float wm = Mathf.Sqrt(b.wx * b.wx + b.wy * b.wy + b.wz * b.wz);
            if (wm > 0.05f)
            {
                Vector3 k = new Vector3(b.wx, b.wy, b.wz) / wm;
                float ang = wm * dt;
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                b.ex = Ball.RotateCS(b.ex, k, c, s);
                b.ey = Ball.RotateCS(b.ey, k, c, s);
                b.ez = Ball.RotateCS(b.ez, k, c, s);
            }
        }

        // ---- [E] TUMBUKAN BOLA vs BOLA --------------------------------------------------
        // Dua bola bermassa sama: hanya komponen kecepatan di sepanjang garis penghubung pusat yang dipertukarkan.
        // Putaran (spin) TIDAK diubah; setelah tumbukan gesekan kain yang menyesuaikan (itulah draw/follow).
        void CollideBalls(Ball a, Ball b)
        {
            Vector2 d = b.pos - a.pos;
            float min = 2f * Cfg.R;
            float sq = d.sqrMagnitude;
            if (sq >= min * min) return;                         // tidak bersentuhan
            float dist = Mathf.Sqrt(sq);
            Vector2 n = dist > 1e-6f ? d / dist : Vector2.right; // arah tumbukan
            float rel = Vector2.Dot(a.vel - b.vel, n);           // kecepatan saling mendekat
            if (rel > 0f)
            {
                float j = (1f + Cfg.EBall) * rel * 0.5f;         // impuls
                a.vel -= n * j;
                b.vel += n * j;
                if (BallHit != null) BallHit(a, b, rel);         // kabari game (suara + aturan)
            }
            // dorong keluar supaya tidak saling menumpuk
            float pen = min - dist;
            a.pos -= n * (pen * 0.5f);
            b.pos += n * (pen * 0.5f);
        }

        // ---- [F] PANTULAN DI BANTALAN ---------------------------------------------------
        // Untuk tiap dinding: cari titik terdekat, jika jaraknya < jari-jari bola berarti menabrak.
        // Pantulan normal kehilangan sebagian energi (semakin cepat bola, semakin banyak yang hilang).
        // Ada juga gesekan kecil di dinding: inilah yang membuat side spin membelokkan bola.
        void Cushions(Ball b)
        {
            float R = Cfg.R;
            for (int i = 0; i < segs.Count; i++)
            {
                Seg s = segs[i];
                Vector2 ab = s.b - s.a;
                float t = Mathf.Clamp01(Vector2.Dot(b.pos - s.a, ab) / Vector2.Dot(ab, ab));
                Vector2 c = s.a + ab * t;              // titik terdekat pada dinding
                Vector2 d = b.pos - c;
                float dist = d.magnitude;
                if (dist >= R) continue;               // belum menabrak
                Vector2 n = dist > 1e-6f ? d / dist : s.n;
                float vn = Vector2.Dot(b.vel, n);
                if (vn < 0f)                           // sedang menuju dinding
                {
                    float speed = -vn;
                    float e = Mathf.Lerp(0.86f, 0.62f, Mathf.Clamp01(speed / 18f));   // kekenyalan
                    float jn = -(1f + e) * vn;
                    b.vel += n * jn;                   // pantulan

                    // gesekan di dinding (menyebabkan efek side spin)
                    Vector2 tg = new Vector2(-n.y, n.x);
                    float ut = Vector2.Dot(b.vel, tg) - R * b.wz;
                    float jt = -ut / 3.5f;
                    float lim = Cfg.MuWall * jn;
                    jt = Mathf.Clamp(jt, -lim, lim);
                    b.vel += tg * jt;
                    b.wz += -2.5f * jt / R;

                    if (CushionHit != null) CushionHit(b, speed);   // kabari game (suara + aturan)
                }
                b.pos += n * (R - dist);               // dorong keluar dari dinding
            }
        }

        // ---- [G] KANTONG ----------------------------------------------------------------
        // Bola masuk kantong jika (1) cukup dekat ke pusat kantong, atau
        // (2) pusat bola sudah melewati garis dinding lewat celah kantong.
        void Pockets(Ball b)
        {
            float hx = Cfg.L * 0.5f, hy = Cfg.W * 0.5f;
            bool outside = Mathf.Abs(b.pos.x) > hx || Mathf.Abs(b.pos.y) > hy;
            int bi = 0;
            float bd = 1e9f;
            for (int i = 0; i < 6; i++)                  // cari kantong terdekat
            {
                float d = (pocketPos[i] - b.pos).magnitude;
                if (d < bd) { bd = d; bi = i; }
            }
            if (bd < pocketCap[bi] || (outside && bd < 1.2f))
            {
                b.pocketed = true;
                b.pocketIndex = bi;
                b.vel = Vector2.zero;
                b.sliding = false;
                if (Pocketed != null) Pocketed(b, bi);   // kabari game
            }
            else if (outside)
            {
                // pengaman: kalau bola entah bagaimana keluar meja bukan lewat kantong, kembalikan ke dalam
                b.pos = new Vector2(Mathf.Clamp(b.pos.x, -hx + Cfg.R, hx - Cfg.R), Mathf.Clamp(b.pos.y, -hy + Cfg.R, hy - Cfg.R));
                b.vel = Vector2.zero;
            }
        }

        // ---- [H] SINAR UNTUK GARIS BIDIK ------------------------------------------------
        /// <summary>
        /// Menggeser lingkaran (sebesar bola) dari titik o ke arah dir, lalu mencari benturan pertama
        /// dengan bola lain atau dinding. Dipakai menggambar garis bidik, ghost ball, dan garis pantul.
        /// </summary>
        public bool Sweep(Vector2 o, Vector2 dir, Ball ignore, out float tHit, out Ball hitBall, out Vector2 normal)
        {
            float R = Cfg.R;
            tHit = 1e9f; hitBall = null; normal = Vector2.zero;
            bool got = false;

            // a. benturan dengan bola lain (jarak pusat = 2R)
            for (int i = 0; i < balls.Count; i++)
            {
                Ball c = balls[i];
                if (c == ignore || c.pocketed) continue;
                float t;
                if (SweepPoint(o, dir, c.pos, 2f * R, out t) && t < tHit)
                {
                    tHit = t; hitBall = c; got = true;
                    normal = (o + dir * t - c.pos).normalized;
                }
            }
            // b. benturan dengan dinding (sisi datar) dan ujung dinding (sudut kantong)
            for (int i = 0; i < segs.Count; i++)
            {
                Seg s = segs[i];
                float t;
                Vector2 ab = s.b - s.a;
                float len = ab.magnitude;
                Vector2 ad = ab / len;
                float s0 = Vector2.Dot(o - s.a, s.n);
                float dn = Vector2.Dot(dir, s.n);
                if (dn < -1e-6f)
                {
                    t = (R - s0) / dn;
                    if (t >= 0f && t < tHit)
                    {
                        float proj = Vector2.Dot(o + dir * t - s.a, ad);
                        if (proj >= 0f && proj <= len) { tHit = t; hitBall = null; normal = s.n; got = true; }
                    }
                }
                Vector2[] ends = { s.a, s.b };
                for (int e = 0; e < 2; e++)
                {
                    if (SweepPoint(o, dir, ends[e], R, out t) && t < tHit)
                    {
                        tHit = t; hitBall = null; got = true;
                        normal = (o + dir * t - ends[e]).normalized;
                    }
                }
            }
            return got;
        }

        // Titik pertama di mana lingkaran yang bergerak (dari o, arah dir) menyentuh lingkaran diam
        // berpusat di c dengan jarak pusat rad. (Persamaan kuadrat jarak.)
        static bool SweepPoint(Vector2 o, Vector2 dir, Vector2 c, float rad, out float t)
        {
            Vector2 f = o - c;
            float b = Vector2.Dot(f, dir);
            float cc = Vector2.Dot(f, f) - rad * rad;
            float disc = b * b - cc;
            t = 0f;
            if (disc < 0f) return false;
            t = -b - Mathf.Sqrt(disc);
            return t >= 0f;
        }
    }
}
