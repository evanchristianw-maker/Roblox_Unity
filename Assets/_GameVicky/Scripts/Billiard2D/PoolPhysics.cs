using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    public struct Seg
    {
        public Vector2 a, b, n;   // n = normal mengarah ke dalam meja
        public Seg(Vector2 a, Vector2 b, Vector2 n) { this.a = a; this.b = b; this.n = n; }
    }

    /// <summary>
    /// Fisika billiard buatan sendiri: tergelincir vs menggelinding, spin (top/back/side),
    /// tumbukan bola, pantulan bantalan dengan gesekan, dan kantong. Langkah tetap 1/600 detik.
    /// </summary>
    public class PoolPhysics
    {
        public readonly List<Ball> balls;
        public readonly List<Seg> segs = new List<Seg>();
        public readonly Vector2[] pocketPos = new Vector2[6];
        public readonly float[] pocketCap = new float[6];
        public readonly Vector2[] pocketAim = new Vector2[6];
        public readonly Vector2[] pocketIn = new Vector2[6];

        public System.Action<Ball, Ball, float> BallHit;   // a, b, kecepatan benturan
        public System.Action<Ball, float> CushionHit;      // bola, kecepatan benturan
        public System.Action<Ball, int> Pocketed;          // bola, indeks kantong

        int stepCount;

        public PoolPhysics(List<Ball> balls)
        {
            this.balls = balls;
            float hx = Cfg.L * 0.5f, hy = Cfg.W * 0.5f;
            float gc = 0.46f, gs = 0.30f;
            segs.Add(new Seg(new Vector2(-hx + gc, hy), new Vector2(-gs, hy), new Vector2(0f, -1f)));
            segs.Add(new Seg(new Vector2(gs, hy), new Vector2(hx - gc, hy), new Vector2(0f, -1f)));
            segs.Add(new Seg(new Vector2(-hx + gc, -hy), new Vector2(-gs, -hy), new Vector2(0f, 1f)));
            segs.Add(new Seg(new Vector2(gs, -hy), new Vector2(hx - gc, -hy), new Vector2(0f, 1f)));
            segs.Add(new Seg(new Vector2(-hx, -hy + gc), new Vector2(-hx, hy - gc), new Vector2(1f, 0f)));
            segs.Add(new Seg(new Vector2(hx, -hy + gc), new Vector2(hx, hy - gc), new Vector2(-1f, 0f)));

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

        /// <summary>Pukulan tongkat: kecepatan + spin. a = samping (kanan +), b = atas(+)/bawah(-).</summary>
        public static void Strike(Ball cue, Vector2 dir, float speed, float a, float b)
        {
            cue.vel = dir * speed;
            float k = 1.375f * speed / Cfg.R;
            cue.wx = -dir.y * k * b;
            cue.wy = dir.x * k * b;
            cue.wz = k * a;
            cue.sliding = true;
        }

        public bool Step(float dt)
        {
            int n = balls.Count;
            for (int i = 0; i < n; i++)
            {
                Ball b = balls[i];
                if (!b.pocketed) Integrate(b, dt);
            }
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
                b.sliding = true;
                float ix = ux / um, iy = uy / um;
                float du = 3.5f * Cfg.MuSlide * Cfg.G * dt;
                float f = du > um ? um / du : 1f;
                float dte = dt * f;
                v.x -= ix * Cfg.MuSlide * Cfg.G * dte;
                v.y -= iy * Cfg.MuSlide * Cfg.G * dte;
                float aw = 2.5f * Cfg.MuSlide * Cfg.G / R * dte;
                b.wx += -iy * aw;
                b.wy += ix * aw;
                if (f < 1f) { b.wy = v.x / R; b.wx = -v.y / R; }
            }
            else
            {
                b.sliding = false;
                float sp = v.magnitude;
                if (sp > 0f)
                {
                    float ns = sp - Cfg.RollDecel * dt;
                    if (ns < Cfg.StopSpeed) { v = Vector2.zero; b.wx = 0f; b.wy = 0f; }
                    else { v *= ns / sp; b.wy = v.x / R; b.wx = -v.y / R; }
                }
                else { b.wx = 0f; b.wy = 0f; }
            }
            float az = Cfg.PivotDecel * dt;
            if (Mathf.Abs(b.wz) <= az) b.wz = 0f; else b.wz -= Mathf.Sign(b.wz) * az;

            b.vel = v;
            b.pos += v * dt;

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

        void CollideBalls(Ball a, Ball b)
        {
            Vector2 d = b.pos - a.pos;
            float min = 2f * Cfg.R;
            float sq = d.sqrMagnitude;
            if (sq >= min * min) return;
            float dist = Mathf.Sqrt(sq);
            Vector2 n = dist > 1e-6f ? d / dist : Vector2.right;
            float rel = Vector2.Dot(a.vel - b.vel, n);
            if (rel > 0f)
            {
                float j = (1f + Cfg.EBall) * rel * 0.5f;
                a.vel -= n * j;
                b.vel += n * j;
                if (BallHit != null) BallHit(a, b, rel);
            }
            float pen = min - dist;
            a.pos -= n * (pen * 0.5f);
            b.pos += n * (pen * 0.5f);
        }

        void Cushions(Ball b)
        {
            float R = Cfg.R;
            for (int i = 0; i < segs.Count; i++)
            {
                Seg s = segs[i];
                Vector2 ab = s.b - s.a;
                float t = Mathf.Clamp01(Vector2.Dot(b.pos - s.a, ab) / Vector2.Dot(ab, ab));
                Vector2 c = s.a + ab * t;
                Vector2 d = b.pos - c;
                float dist = d.magnitude;
                if (dist >= R) continue;
                Vector2 n = dist > 1e-6f ? d / dist : s.n;
                float vn = Vector2.Dot(b.vel, n);
                if (vn < 0f)
                {
                    float speed = -vn;
                    float e = Mathf.Lerp(0.86f, 0.62f, Mathf.Clamp01(speed / 18f));
                    float jn = -(1f + e) * vn;
                    b.vel += n * jn;
                    Vector2 tg = new Vector2(-n.y, n.x);
                    float ut = Vector2.Dot(b.vel, tg) - R * b.wz;
                    float jt = -ut / 3.5f;
                    float lim = Cfg.MuWall * jn;
                    jt = Mathf.Clamp(jt, -lim, lim);
                    b.vel += tg * jt;
                    b.wz += -2.5f * jt / R;
                    if (CushionHit != null) CushionHit(b, speed);
                }
                b.pos += n * (R - dist);
            }
        }

        void Pockets(Ball b)
        {
            float hx = Cfg.L * 0.5f, hy = Cfg.W * 0.5f;
            bool outside = Mathf.Abs(b.pos.x) > hx || Mathf.Abs(b.pos.y) > hy;
            int bi = 0;
            float bd = 1e9f;
            for (int i = 0; i < 6; i++)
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
                if (Pocketed != null) Pocketed(b, bi);
            }
            else if (outside)
            {
                b.pos = new Vector2(Mathf.Clamp(b.pos.x, -hx + Cfg.R, hx - Cfg.R), Mathf.Clamp(b.pos.y, -hy + Cfg.R, hy - Cfg.R));
                b.vel = Vector2.zero;
            }
        }

        // ---------------------------------------------------------------- sapuan lingkaran (untuk garis bidik)
        /// <summary>Menggerakkan lingkaran (jari-jari bola) dari o searah dir; cari benturan pertama dengan bola lain / bantalan.</summary>
        public bool Sweep(Vector2 o, Vector2 dir, Ball ignore, out float tHit, out Ball hitBall, out Vector2 normal)
        {
            float R = Cfg.R;
            tHit = 1e9f; hitBall = null; normal = Vector2.zero;
            bool got = false;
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
