using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    /// <summary>Semua gambar dibuat lewat kode (tanpa aset): meja, bola bernomor, tongkat, bayangan, ikon HUD.</summary>
    public static class Art
    {
        public const float PPU = 150f;

        static readonly Color[] Palette =
        {
            Color.white,
            new Color32(247, 201, 0, 255),
            new Color32(0, 72, 186, 255),
            new Color32(222, 28, 28, 255),
            new Color32(106, 34, 148, 255),
            new Color32(248, 118, 10, 255),
            new Color32(0, 130, 58, 255),
            new Color32(132, 28, 28, 255),
            new Color32(20, 20, 20, 255)
        };

        public static Color BallColor(int n)
        {
            if (n == 0) return new Color(0.97f, 0.97f, 0.94f);
            return Palette[n <= 8 ? n : n - 8];
        }

        // ------------------------------------------------------------ util
        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(Vector2.Dot(ab, ab), 1e-6f));
            return (a + ab * t - p).magnitude;
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        static Vector2[] Ell(float cx, float cy, float rx, float ry, int n)
        {
            Vector2[] pts = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                pts[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            }
            return pts;
        }

        static Vector2[] P(params float[] xy)
        {
            Vector2[] r = new Vector2[xy.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return r;
        }

        static Vector2[][] Glyph(int d)
        {
            switch (d)
            {
                case 0: return new Vector2[][] { Ell(0.5f, 0.5f, 0.36f, 0.5f, 28) };
                case 1: return new Vector2[][] { P(0.25f, 0.78f, 0.55f, 1f, 0.55f, 0f) };
                case 2: return new Vector2[][] { P(0.08f, 0.78f, 0.2f, 0.94f, 0.5f, 1f, 0.8f, 0.94f, 0.92f, 0.76f, 0.82f, 0.56f, 0.08f, 0f, 0.95f, 0f) };
                case 3: return new Vector2[][] { P(0.08f, 0.9f, 0.4f, 1f, 0.78f, 0.96f, 0.9f, 0.76f, 0.78f, 0.57f, 0.42f, 0.52f, 0.8f, 0.47f, 0.93f, 0.27f, 0.8f, 0.06f, 0.45f, 0f, 0.08f, 0.1f) };
                case 4: return new Vector2[][] { P(0.72f, 0f, 0.72f, 1f, 0.04f, 0.3f, 0.97f, 0.3f) };
                case 5: return new Vector2[][] { P(0.88f, 1f, 0.2f, 1f, 0.14f, 0.55f, 0.5f, 0.62f, 0.82f, 0.5f, 0.92f, 0.28f, 0.8f, 0.06f, 0.45f, 0f, 0.08f, 0.1f) };
                case 6: return new Vector2[][] { P(0.85f, 0.92f, 0.5f, 1f, 0.2f, 0.8f, 0.1f, 0.4f, 0.18f, 0.1f, 0.5f, 0f, 0.82f, 0.12f, 0.9f, 0.34f, 0.78f, 0.54f, 0.45f, 0.6f, 0.15f, 0.46f) };
                case 7: return new Vector2[][] { P(0.06f, 1f, 0.94f, 1f, 0.38f, 0f) };
                case 8: return new Vector2[][] { Ell(0.5f, 0.75f, 0.3f, 0.25f, 24), Ell(0.5f, 0.27f, 0.37f, 0.27f, 24) };
                default:
                    {
                        Vector2[][] g = Glyph(6);
                        Vector2[][] r = new Vector2[g.Length][];
                        for (int i = 0; i < g.Length; i++)
                        {
                            r[i] = new Vector2[g[i].Length];
                            for (int k = 0; k < g[i].Length; k++) r[i][k] = new Vector2(1f - g[i][k].x, 1f - g[i][k].y);
                        }
                        return r;
                    }
            }
        }

        static void StampNumber(Color32[] px, int W, int H, float cx, float cy, float hgt, int n, float stroke, Color col)
        {
            string s = n.ToString();
            float gw = hgt * 0.62f, gap = hgt * 0.14f;
            float total = s.Length * gw + (s.Length - 1) * gap;
            float x0 = cx - total * 0.5f;
            List<Vector2> segs = new List<Vector2>();
            for (int i = 0; i < s.Length; i++)
            {
                Vector2[][] g = Glyph(s[i] - '0');
                for (int pi = 0; pi < g.Length; pi++)
                {
                    Vector2[] poly = g[pi];
                    for (int k = 0; k < poly.Length - 1; k++)
                    {
                        segs.Add(new Vector2(x0 + i * (gw + gap) + poly[k].x * gw, cy - hgt * 0.5f + poly[k].y * hgt));
                        segs.Add(new Vector2(x0 + i * (gw + gap) + poly[k + 1].x * gw, cy - hgt * 0.5f + poly[k + 1].y * hgt));
                    }
                }
            }
            int xmin = Mathf.Max(0, Mathf.FloorToInt(x0 - stroke - 2));
            int xmax = Mathf.Min(W - 1, Mathf.CeilToInt(x0 + total + stroke + 2));
            int ymin = Mathf.Max(0, Mathf.FloorToInt(cy - hgt * 0.5f - stroke - 2));
            int ymax = Mathf.Min(H - 1, Mathf.CeilToInt(cy + hgt * 0.5f + stroke + 2));
            for (int y = ymin; y <= ymax; y++)
            {
                for (int x = xmin; x <= xmax; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = 1e9f;
                    for (int k = 0; k < segs.Count; k += 2) d = Mathf.Min(d, SegDist(p, segs[k], segs[k + 1]));
                    float a = Mathf.Clamp01(stroke * 0.5f - d + 0.5f);
                    if (a > 0f)
                    {
                        Color old = px[y * W + x];
                        px[y * W + x] = Color.Lerp(old, col, a);
                    }
                }
            }
        }

        // ------------------------------------------------------------ bola
        static Color32[] BallPixels(int n, int W, int H)
        {
            Color32[] px = new Color32[W * H];
            Color baseC = BallColor(n);
            Color white = new Color(0.97f, 0.97f, 0.94f);
            bool stripe = n > 8;
            for (int y = 0; y < H; y++)
            {
                float band = Mathf.Abs((y + 0.5f) / H - 0.5f);
                float a = Mathf.Clamp01((0.2f - band) * H + 0.5f);
                Color c = (n == 0 || !stripe) ? baseC : Color.Lerp(white, baseC, a);
                Color32 c32 = c;
                for (int x = 0; x < W; x++) px[y * W + x] = c32;
            }
            if (n > 0)
            {
                float pxRad = W / (Mathf.PI * 2f);
                float spotR = 0.34f * pxRad;
                float[] cxs = { W * 0.25f, W * 0.75f };
                float cy = H * 0.5f;
                for (int s = 0; s < 2; s++)
                {
                    float cx = cxs[s];
                    int x0 = Mathf.FloorToInt(cx - spotR - 2), x1 = Mathf.CeilToInt(cx + spotR + 2);
                    int y0 = Mathf.FloorToInt(cy - spotR - 2), y1 = Mathf.CeilToInt(cy + spotR + 2);
                    for (int y = y0; y <= y1; y++)
                    {
                        for (int x = x0; x <= x1; x++)
                        {
                            if (x < 0 || x >= W || y < 0 || y >= H) continue;
                            float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                            float a = Mathf.Clamp01(spotR - d + 0.5f);
                            if (a > 0f) px[y * W + x] = Color.Lerp(px[y * W + x], white, a);
                        }
                    }
                    float hgt = n >= 10 ? spotR * 1.0f : spotR * 1.2f;
                    StampNumber(px, W, H, cx, cy, hgt, n, hgt * 0.13f, new Color(0.05f, 0.05f, 0.05f));
                }
            }
            return px;
        }

        public static Texture2D BallTexture(int n, int W = 768)
        {
            int H = W / 2;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, true);
            tex.SetPixels32(BallPixels(n, W, H));
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 2;
            tex.Apply(true);
            return tex;
        }

        /// <summary>Cadangan jika shader tidak didukung: bola statis yang sudah diberi cahaya.</summary>
        public static Sprite BallBaked(int n, int size = 128)
        {
            int TW = 512, TH = 256;
            Color32[] tp = BallPixels(n, TW, TH);
            Color32[] px = new Color32[size * size];
            Vector3 Lg = new Vector3(-0.45f, 0.55f, 0.7f).normalized;
            Vector3 Hh = (Lg + Vector3.forward).normalized;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size * 2f - 1f) * 1.06f;
                    float ny = ((y + 0.5f) / size * 2f - 1f) * 1.06f;
                    float r2 = nx * nx + ny * ny, r = Mathf.Sqrt(r2);
                    float alpha = Mathf.Clamp01((1f - r) * size * 0.5f / 1.06f);
                    if (alpha <= 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float z = Mathf.Sqrt(Mathf.Max(0f, 1f - r2));
                    Vector3 nn = new Vector3(nx, ny, z);
                    Vector3 q = new Vector3(z, ny, -nx);
                    float u = Mathf.Atan2(q.x, q.z) / (Mathf.PI * 2f) + 0.5f;
                    float v = Mathf.Asin(Mathf.Clamp(q.y, -1f, 1f)) / Mathf.PI + 0.5f;
                    int tx = Mathf.Clamp((int)(u * TW), 0, TW - 1), ty = Mathf.Clamp((int)(v * TH), 0, TH - 1);
                    Color t = tp[ty * TW + tx];
                    float diff = Mathf.Clamp01(Vector3.Dot(nn, Lg));
                    float nh = Mathf.Clamp01(Vector3.Dot(nn, Hh));
                    float spec = Mathf.Pow(nh, 90f), spec2 = Mathf.Pow(nh, 14f);
                    float k = (0.40f + 0.74f * diff) * Mathf.Lerp(1f, 0.6f, Mathf.Pow(r, 5f));
                    float add = (spec * 0.95f + spec2 * 0.10f);
                    px[y * size + x] = new Color(Mathf.Clamp01(t.r * k + add), Mathf.Clamp01(t.g * k + add), Mathf.Clamp01(t.b * k + add), alpha);
                }
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / (2f * Cfg.R * 1.06f));
        }

        public static Texture2D BallIcon(int n, int size = 64)
        {
            Color32[] px = new Color32[size * size];
            Color baseC = BallColor(n);
            Color white = new Color(0.97f, 0.97f, 0.94f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01((1f - d) * size * 0.5f);
                    if (a <= 0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    Color c = baseC;
                    if (n > 8) c = Color.Lerp(white, baseC, Mathf.Clamp01((0.55f - Mathf.Abs(ny)) * size * 0.5f + 0.5f));
                    float shade = 0.74f + 0.26f * (1f - d * d);
                    float hl = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt((nx + 0.35f) * (nx + 0.35f) + (ny - 0.4f) * (ny - 0.4f)) * 2.2f), 2f) * 0.5f;
                    px[y * size + x] = new Color(Mathf.Clamp01(c.r * shade + hl), Mathf.Clamp01(c.g * shade + hl), Mathf.Clamp01(c.b * shade + hl), a);
                }
            }
            if (n > 0)
            {
                float cx = size * 0.5f, cy = size * 0.5f, rr = size * 0.24f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        float a = Mathf.Clamp01(rr - d + 0.5f);
                        if (a > 0f) px[y * size + x] = Color.Lerp(px[y * size + x], white, a);
                    }
                }
                float hgt = n >= 10 ? rr * 1.05f : rr * 1.3f;
                StampNumber(px, size, size, cx, cy, hgt, n, hgt * 0.16f, new Color(0.05f, 0.05f, 0.05f));
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Trilinear;
            tex.Apply(true);
            return tex;
        }

        public static Texture2D CircleTex(int size = 128)
        {
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * size * 0.5f));
                }
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return tex;
        }

        public static Sprite ShadowSprite(float worldSize)
        {
            int size = 128;
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = 1f - Mathf.SmoothStep(0.35f, 1f, d);
                    px[y * size + x] = new Color(0f, 0f, 0f, a);
                }
            }
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / worldSize);
        }

        // ------------------------------------------------------------ tongkat
        public static Sprite CueSprite(float lengthUnits)
        {
            int W = 1024, H = 32;
            Color32[] px = new Color32[W * H];
            for (int x = 0; x < W; x++)
            {
                float t = x / (float)(W - 1);
                float half = Mathf.Lerp(0.34f, 1f, Mathf.SmoothStep(0.1f, 1f, t)) * (H * 0.5f - 1.5f);
                Color baseC;
                if (t < 0.012f) baseC = new Color(0.35f, 0.62f, 0.92f);
                else if (t < 0.032f) baseC = new Color(0.95f, 0.95f, 0.92f);
                else if (t < 0.60f) baseC = Color.Lerp(new Color(0.95f, 0.83f, 0.58f), new Color(0.88f, 0.72f, 0.45f), t / 0.6f);
                else if (t < 0.62f) baseC = new Color(0.86f, 0.70f, 0.22f);
                else if (t < 0.95f)
                {
                    baseC = new Color(0.24f, 0.11f, 0.05f);
                    if ((t > 0.70f && t < 0.715f) || (t > 0.74f && t < 0.75f) || (t > 0.86f && t < 0.875f)) baseC = new Color(0.92f, 0.85f, 0.7f);
                }
                else baseC = new Color(0.05f, 0.05f, 0.06f);
                for (int y = 0; y < H; y++)
                {
                    float dy = (y + 0.5f) - H * 0.5f;
                    float a = Mathf.Clamp01(half - Mathf.Abs(dy) + 0.5f);
                    if (a <= 0f) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                    float s = dy / Mathf.Max(half, 0.01f);
                    float shade = 0.72f + 0.28f * (1f - s * s) + Mathf.Clamp01(-s - 0.1f) * 0.25f;
                    px[y * W + x] = new Color(Mathf.Clamp01(baseC.r * shade), Mathf.Clamp01(baseC.g * shade), Mathf.Clamp01(baseC.b * shade), a);
                }
            }
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0f, 0.5f), W / lengthUnits);
        }

        // ------------------------------------------------------------ meja
        static Vector2[] vcS = new Vector2[6];
        static float[] vrS = new float[6];

        public static Sprite TableSprite(out Vector2 sizeUnits)
        {
            float hx = Cfg.L * 0.5f, hy = Cfg.W * 0.5f;
            float outX = hx + Cfg.Cush + Cfg.Rail, outY = hy + Cfg.Cush + Cfg.Rail;
            float margin = 0.5f;
            int w = Mathf.CeilToInt((outX + margin) * 2f * PPU);
            int h = Mathf.CeilToInt((outY + margin) * 2f * PPU);
            sizeUnits = new Vector2(w / PPU, h / PPU);

            int i = 0;
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    vcS[i] = new Vector2(sx * (hx + 0.10f), sz * (hy + 0.10f));
                    vrS[i] = 0.44f;
                    i++;
                }
            for (int sz = -1; sz <= 1; sz += 2)
            {
                vcS[i] = new Vector2(0f, sz * (hy + 0.09f));
                vrS[i] = 0.36f;
                i++;
            }

            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float Y = ((y + 0.5f) - h * 0.5f) / PPU;
                for (int x = 0; x < w; x++)
                {
                    float X = ((x + 0.5f) - w * 0.5f) / PPU;
                    px[y * w + x] = TablePixel(X, Y, x, y, outX, outY);
                }
            }
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PPU);
        }

        static Color TablePixel(float X, float Y, int xi, int yi, float outX, float outY)
        {
            float ax = Mathf.Abs(X), ay = Mathf.Abs(Y);
            float rc = 0.22f;
            float qx = ax - (outX - rc), qy = ay - (outY - rc);
            float so = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - rc;
            float rr = Mathf.Sqrt(X * X + Y * Y);
            Color bg = new Color(0.050f, 0.056f, 0.078f) * (1f - 0.5f * Mathf.Clamp01(rr / 9f));
            if (so > 0.01f)
            {
                float sh = Mathf.Exp(-so * 4.5f);
                bg = bg * (1f - 0.6f * sh);
                bg.a = 1f;
                return bg;
            }
            Color t = TableColor(X, Y, ax, ay, xi, yi);
            if (so > -0.01f)
            {
                Color b2 = bg * 0.45f; b2.a = 1f;
                t = Color.Lerp(t, b2, Mathf.Clamp01((so + 0.01f) / 0.02f));
            }
            t.a = 1f;
            return t;
        }

        static Color TableColor(float X, float Y, float ax, float ay, int xi, int yi)
        {
            float hx = Cfg.L * 0.5f, hy = Cfg.W * 0.5f, cu = Cfg.Cush, rl = Cfg.Rail;
            float aa = 1.3f / PPU;
            float qx = ax - hx, qy = ay - hy;
            float mx = Mathf.Max(qx, 0f), my = Mathf.Max(qy, 0f);
            float sd = Mathf.Sqrt(mx * mx + my * my) + Mathf.Min(Mathf.Max(qx, qy), 0f);

            Color col;
            float cushCov = Mathf.Clamp01(sd / aa + 0.5f);
            float railCov = Mathf.Clamp01((sd - cu) / aa + 0.5f);

            // ---- kain (felt)
            Color felt = Color.black;
            if (cushCov < 1f)
            {
                float nx = X / hx, ny = Y / hy;
                float rad = Mathf.Sqrt(nx * nx * 0.55f + ny * ny * 0.9f);
                float light = 1.14f - 0.36f * rad * rad;
                float n1 = Hash(xi, yi);
                float low = Mathf.PerlinNoise(X * 3.1f + 20f, Y * 3.1f + 7f);
                float f = light * (0.965f + 0.07f * n1 + 0.06f * (low - 0.5f));
                float ao = Mathf.Clamp01(1f + sd / 0.22f);
                f *= 1f - 0.30f * ao * ao;
                felt = new Color(0.050f * f, 0.470f * f, 0.340f * f);
                float hl = Mathf.Clamp01(1f - Mathf.Abs(X - Cfg.HeadX) * PPU * 0.6f);
                if (hl > 0f) felt += new Color(0.05f, 0.1f, 0.08f) * hl * 0.55f;
                float spotD = Mathf.Min(Mathf.Sqrt((X - Cfg.HeadX) * (X - Cfg.HeadX) + Y * Y), Mathf.Sqrt((X - Cfg.FootX) * (X - Cfg.FootX) + Y * Y));
                float spotA = Mathf.Clamp01((0.028f - spotD) * PPU + 0.5f);
                felt = Color.Lerp(felt, new Color(0.02f, 0.2f, 0.14f), spotA * 0.9f);
            }
            col = felt;

            // ---- bantalan
            if (cushCov > 0f && railCov < 1f)
            {
                float tt = Mathf.Clamp01(sd / cu);
                float n1 = Hash(xi + 7, yi + 3);
                float f = (1.2f - 0.6f * tt) * (0.97f + 0.05f * n1);
                Color cush = new Color(0.035f * f, 0.355f * f, 0.255f * f);
                float nose = Mathf.Clamp01(1f - sd / 0.025f);
                cush += new Color(0.10f, 0.16f, 0.13f) * nose;
                col = Color.Lerp(col, cush, cushCov);
            }

            // ---- kayu
            if (railCov > 0f)
            {
                bool horiz = (ay - hy) > (ax - hx);
                float g1 = horiz ? Mathf.PerlinNoise(X * 0.7f + 5f, Y * 16f + 3f) : Mathf.PerlinNoise(X * 16f + 9f, Y * 0.7f + 11f);
                float g2 = horiz ? Mathf.PerlinNoise(X * 2.1f + 40f, Y * 60f) : Mathf.PerlinNoise(X * 60f, Y * 2.1f + 25f);
                float rt = Mathf.Clamp01((sd - cu) / rl);
                float f = 0.68f + 0.5f * g1 + 0.12f * g2;
                f *= 1f - 0.45f * Mathf.Clamp01(1f - rt / 0.05f);
                f += 0.14f * Mathf.Clamp01(1f - Mathf.Abs(rt - 0.18f) / 0.12f);
                f *= 1f - 0.4f * Mathf.Clamp01((rt - 0.9f) / 0.1f);
                Color wood = new Color(0.40f * f, 0.19f * f, 0.08f * f);

                // berlian (diamond sight)
                float dxc, dyc;
                if (horiz)
                {
                    float xm = Mathf.Round(ax / 1.25f) * 1.25f;
                    dxc = Mathf.Abs(ax - xm);
                    dyc = Mathf.Abs(ay - (hy + cu + rl * 0.5f));
                    if (xm < 1.2f || xm > 3.8f) dxc = 9f;
                }
                else
                {
                    float ym = Mathf.Round(ay / 1.25f) * 1.25f;
                    dxc = Mathf.Abs(ay - ym);
                    dyc = Mathf.Abs(ax - (hx + cu + rl * 0.5f));
                    if (ym > 1.3f) dxc = 9f;
                }
                float dm = (dxc + dyc);
                float dA = Mathf.Clamp01((0.075f - dm) * PPU * 0.7f + 0.5f);
                if (dA > 0f) wood = Color.Lerp(wood, new Color(0.96f, 0.93f, 0.84f), dA);
                float dR = Mathf.Clamp01((0.095f - dm) * PPU * 0.7f + 0.5f) - dA;
                if (dR > 0f) wood = Color.Lerp(wood, new Color(0.85f, 0.68f, 0.25f), dR);
                col = Color.Lerp(col, wood, railCov);
            }

            // ---- kantong
            if (sd > -0.9f)
            {
                float sp = 1e9f;
                for (int k = 0; k < 6; k++)
                {
                    float dx = X - vcS[k].x, dy = Y - vcS[k].y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) - vrS[k];
                    if (d < sp) sp = d;
                }
                if (sp < 0.07f)
                {
                    float ringCov = Mathf.Clamp01((0.05f - sp) / aa + 0.5f);
                    float holeCov = Mathf.Clamp01(-sp / aa + 0.5f);
                    float shine = 0.75f + 0.25f * Mathf.Sin((X * 0.8f + Y) * 11f);
                    Color brass = new Color(0.82f * shine, 0.65f * shine, 0.26f * shine);
                    float depth = Mathf.Clamp01(-sp / 0.3f);
                    Color hole = Color.Lerp(new Color(0.11f, 0.09f, 0.09f), new Color(0f, 0f, 0f), depth);
                    col = Color.Lerp(col, brass, ringCov);
                    col = Color.Lerp(col, hole, holeCov);
                }
            }
            col.a = 1f;
            return col;
        }
    }
}
