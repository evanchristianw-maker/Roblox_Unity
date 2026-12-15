using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    public struct AIShot
    {
        public float angle;
        public float power;
        public int calledPocket;
        public Vector2 spin;
    }

    public struct Cand
    {
        public Ball target;
        public int pocket;
        public float score;
        public Vector2 ghost;
        public float dCG, dBP, cosCut;
    }

    /// <summary>Lawan komputer: mencari kombinasi (bola, kantong) dengan jalur bersih dan menembak ke ghost ball.</summary>
    public static class PoolAI2D
    {
        static readonly List<Cand> tmp = new List<Cand>();

        static float Sigma(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Mudah: return 3.0f;
                case Difficulty.Normal: return 1.0f;
                case Difficulty.Sulit: return 0.35f;
                default: return 0.08f;
            }
        }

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

        static float SegDist(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(Vector2.Dot(ab, ab), 1e-6f));
            return (a + ab * t - p).magnitude;
        }

        static float PowerFor(float dCG, float dBP, float cosCut)
        {
            float vb = (Mathf.Sqrt(2f * Cfg.RollDecel * dBP) + 0.9f) / 0.70f;
            float vcImp = vb / Mathf.Clamp(cosCut * 0.93f, 0.25f, 1f);
            float v0 = Mathf.Sqrt(vcImp * vcImp + 2f * 1.7f * dCG) / 0.80f + 0.4f;
            v0 = Mathf.Clamp(v0 * 1.04f, Cfg.MinSpeed, Cfg.MaxSpeed);
            return Cfg.SpeedToPower(v0);
        }

        public static void Collect(Vector2 C, List<Ball> objs, List<Ball> targets, PoolPhysics ph, List<Cand> list)
        {
            list.Clear();
            float clear = 2f * Cfg.R * 1.04f;
            float hx = Cfg.L * 0.5f - Cfg.R, hy = Cfg.W * 0.5f - Cfg.R;
            for (int ti = 0; ti < targets.Count; ti++)
            {
                Ball tb = targets[ti];
                Vector2 B = tb.pos;
                for (int i = 0; i < 6; i++)
                {
                    Vector2 P = ph.pocketAim[i];
                    Vector2 BP = P - B;
                    float dBP = BP.magnitude;
                    if (dBP < 0.2f) continue;
                    Vector2 tdir = BP / dBP;
                    float cosEntry = Vector2.Dot(tdir, -ph.pocketIn[i]);
                    float minEntry = i < 4 ? 0.55f : 0.65f;
                    if (cosEntry < minEntry) continue;
                    Vector2 G = B - tdir * (2f * Cfg.R);
                    if (Mathf.Abs(G.x) > hx || Mathf.Abs(G.y) > hy) continue;
                    Vector2 CG = G - C;
                    float dCG = CG.magnitude;
                    if (dCG < 0.1f) continue;
                    float cosCut = Vector2.Dot(CG / dCG, tdir);
                    if (cosCut < 0.3f) continue;
                    bool blocked = false;
                    for (int oi = 0; oi < objs.Count; oi++)
                    {
                        Ball o = objs[oi];
                        if (o == tb) continue;
                        if (SegDist(C, G, o.pos) < clear || SegDist(B, P, o.pos) < clear) { blocked = true; break; }
                    }
                    if (blocked) continue;
                    Cand c = new Cand();
                    c.target = tb; c.pocket = i; c.ghost = G; c.dCG = dCG; c.dBP = dBP; c.cosCut = cosCut;
                    c.score = cosCut * 100f - dCG * 3f - dBP * 5f + cosEntry * 25f - (i >= 4 ? 6f : 0f);
                    list.Add(c);
                }
            }
        }

        static float BestScoreFrom(Vector2 p, List<Ball> objs, List<Ball> targets, PoolPhysics ph)
        {
            Collect(p, objs, targets, ph, tmp);
            float best = -1000f;
            for (int i = 0; i < tmp.Count; i++) if (tmp[i].score > best) best = tmp[i].score;
            return best;
        }

        static bool Overlaps(Vector2 p, List<Ball> objs)
        {
            for (int i = 0; i < objs.Count; i++)
                if ((objs[i].pos - p).sqrMagnitude < (2.3f * Cfg.R) * (2.3f * Cfg.R)) return true;
            return false;
        }

        public static Vector2 ChoosePlacement(List<Ball> objs, List<Ball> targets, PoolPhysics ph, Difficulty d, bool kitchenOnly, bool isBreak)
        {
            float xMin = -Cfg.L * 0.5f + Cfg.R + 0.05f;
            float xMax = kitchenOnly ? Cfg.HeadX : Cfg.L * 0.5f - Cfg.R - 0.05f;
            float yMax = Cfg.W * 0.5f - Cfg.R - 0.05f;
            if (isBreak)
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

        public static AIShot Plan(Vector2 cuePos, List<Ball> objs, List<Ball> targets, PoolPhysics ph, Difficulty d, bool isBreak)
        {
            AIShot s = new AIShot();
            s.calledPocket = -1;
            s.spin = Vector2.zero;
            s.power = 0.5f;
            float sigma = Sigma(d);

            if (isBreak)
            {
                Vector2 dir = (new Vector2(Cfg.FootX, 0f) - cuePos).normalized;
                s.angle = Cfg.AngleOf(dir) + Cfg.Gauss() * sigma * 0.6f;
                s.power = (d == Difficulty.Mudah) ? Random.Range(0.72f, 0.92f) : Random.Range(0.9f, 1f);
                return s;
            }

            List<Cand> cands = new List<Cand>();
            Collect(cuePos, objs, targets, ph, cands);
            bool useCand = cands.Count > 0;
            if (d == Difficulty.Mudah && useCand && Random.value < 0.25f) useCand = false;

            if (useCand)
            {
                cands.Sort((a, b) => b.score.CompareTo(a.score));
                int idx = 0;
                if (d == Difficulty.Mudah) idx = Random.Range(0, cands.Count);
                else if (d == Difficulty.Normal) idx = Random.value < 0.35f ? Mathf.Min(cands.Count - 1, Random.Range(1, 3)) : 0;
                Cand c = cands[idx];
                Vector2 dir = (c.ghost - cuePos).normalized;
                s.angle = Cfg.AngleOf(dir) + Cfg.Gauss() * sigma;
                float p = PowerFor(c.dCG, c.dBP, c.cosCut);
                p *= 1f + Random.Range(-1f, 1f) * PowerNoise(d);
                s.power = Mathf.Clamp(p, 0.1f, 1f);
                if (c.target.IsEight) s.calledPocket = c.pocket;
                return s;
            }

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
