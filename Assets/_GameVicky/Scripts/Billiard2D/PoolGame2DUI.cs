// =====================================================================================
//  PoolGame2DUI.cs  -  TAMPILAN ANTARMUKA (menu, HUD, pause, game over) dengan IMGUI
// -------------------------------------------------------------------------------------
//  Ini bagian kedua dari class PoolGame2D (partial class), khusus menggambar UI.
//  IMGUI = sistem UI bawaan Unity yang digambar lewat kode di fungsi OnGUI().
//  Koordinat UI dibuat "virtual" 720 piksel tinggi lalu diskalakan, sehingga tampil
//  sama di resolusi layar apa pun.
//
//  PETA ISI FILE:
//    InitStyles / alat gambar (RFill, Fill, Text, Btn)  -> gaya teks & tombol
//    OnGUI                                              -> pintu masuk, memilih layar sesuai status game
//    DrawMenu / DrawHelp                                -> menu utama & cara bermain
//    DrawHUD / DrawPlayerPanel                          -> panel pemain, status giliran, pesan
//    DrawPower                                          -> slider kekuatan di kiri
//    DrawSpin                                           -> pad spin (kanan bawah)
//    DrawPause / DrawGameOver                           -> layar jeda & menang/kalah
//  Gambar ikon bola & lingkaran pad spin adalah ASET (Assets/Art/Icons, Assets/Art/UI).
// =====================================================================================
using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    public partial class PoolGame2D
    {
        GUIStyle sTitle, sBig, sMid, sSmall, sBtn, sCenter, sWrap;
        readonly List<Rect> uiRects = new List<Rect>();
        float uiScale = 1f;
        bool draggingPower, draggingSpin, showHelp;
        Rect powerRect;
        float powerShown;
        float uiPulse;

        static readonly Color Gold = new Color(0.98f, 0.74f, 0.16f);
        static readonly Color PanelCol = new Color(0.04f, 0.05f, 0.08f, 0.78f);

        // Membuat gaya teks (ukuran huruf) sekali saja.
        void InitStyles()
        {
            sTitle = new GUIStyle(GUI.skin.label) { fontSize = 68, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sBig = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sMid = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            sSmall = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleLeft };
            sBtn = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sCenter = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sWrap = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.UpperLeft, wordWrap = true };
        }

        // Ikon bola diambil dari aset Assets/Art/Icons (ditautkan di Inspector PoolGame2D).
        Texture2D GetIcon(int n)
        {
            return (ballIcons != null && n >= 0 && n < ballIcons.Length) ? ballIcons[n] : null;
        }

        // Apakah mouse sedang di atas elemen UI? (supaya klik UI tidak ikut menembak/menaruh bola)
        bool OverUI(Vector3 mouse)
        {
            Vector2 g = new Vector2(mouse.x / uiScale, (Screen.height - mouse.y) / uiScale);
            for (int i = 0; i < uiRects.Count; i++) if (uiRects[i].Contains(g)) return true;
            return false;
        }

        // Kotak berwarna dengan sudut membulat.
        void RFill(Rect r, Color c, float rad)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, c, Vector4.zero, new Vector4(rad, rad, rad, rad));
        }

        // Kotak berwarna biasa.
        void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // Teks dengan bayangan hitam tipis (supaya mudah dibaca di atas gambar apa pun).
        void Text(Rect r, string t, GUIStyle st, Color c)
        {
            Color old = st.normal.textColor;
            st.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), t, st);
            st.normal.textColor = c;
            GUI.Label(r, t, st);
            st.normal.textColor = old;
        }

        // Tombol: mengembalikan true saat diklik. 'selected' = tombol disorot (mis. level terpilih).
        bool Btn(Rect r, string label, bool selected = false)
        {
            if (Event.current.type == EventType.Layout) uiRects.Add(r);
            bool hover = r.Contains(Event.current.mousePosition) && GUI.enabled;
            Color bg = selected ? new Color(0.92f, 0.58f, 0.06f, 0.96f) : new Color(0.10f, 0.13f, 0.20f, 0.94f);
            RFill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(1f, 1f, 1f, hover ? 0.35f : 0.12f), 14f);
            RFill(r, bg, 12f);
            if (hover) RFill(r, new Color(1f, 1f, 1f, 0.12f), 12f);
            Text(r, label, sBtn, Color.white);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // PINTU MASUK UI: dipanggil Unity berkali-kali per frame. Memilih layar sesuai status game.
        void OnGUI()
        {
            if (!Application.isPlaying) return;
            if (sTitle == null) InitStyles();
            uiScale = Screen.height / 720f;
            float vw = Screen.width / uiScale;
            uiPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            if (Event.current.type == EventType.Layout) uiRects.Clear();

            if (state == GState.Menu) DrawMenu(vw);
            else
            {
                if (paused) GUI.enabled = false;
                DrawHUD(vw);
                GUI.enabled = true;
                if (state == GState.GameOver) DrawGameOver(vw);
                if (paused) DrawPause(vw);
            }
            GUI.matrix = Matrix4x4.identity;
        }

        // ------------------------------------------------------------ menu
        // Teks penjelasan di bawah tombol level.
        string DifficultyDesc(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Mudah: return "Komputer sering meleset dan kekuatan tembakannya tidak stabil.";
                case Difficulty.Normal: return "Komputer cukup akurat, tapi kadang salah memilih bola.";
                case Difficulty.Sulit: return "Komputer jarang meleset dan memilih tembakan terbaik.";
                default: return "Hampir sempurna. Siap-siap kalah!";
            }
        }

        // MENU UTAMA: judul, pilihan level, tombol Mulai / Cara Bermain / Keluar.
        void DrawMenu(float vw)
        {
            float cx = vw * 0.5f;
            Fill(new Rect(0, 0, vw, 720), new Color(0f, 0f, 0f, 0.46f));
            Text(new Rect(cx - 500, 44, 1000, 90), "8 BALL POOL", sTitle, Gold);
            Text(new Rect(cx - 400, 124, 800, 36), "Billiard 2D melawan Komputer", sCenter, Color.white);

            if (showHelp) { DrawHelp(vw); return; }

            Text(new Rect(cx - 300, 205, 600, 30), "Pilih tingkat kesulitan", sCenter, Color.white);
            Difficulty[] ds = { Difficulty.Mudah, Difficulty.Normal, Difficulty.Sulit, Difficulty.Master };
            float bw = 170, gap = 14, total = bw * 4 + gap * 3;
            for (int i = 0; i < 4; i++)
            {
                if (Btn(new Rect(cx - total / 2 + i * (bw + gap), 245, bw, 54), ds[i].ToString().ToUpper(), difficulty == ds[i]))
                    difficulty = ds[i];
            }
            Text(new Rect(cx - 400, 306, 800, 30), DifficultyDesc(difficulty), sCenter, new Color(0.92f, 0.92f, 0.92f));

            if (Btn(new Rect(cx - 200, 365, 400, 64), "MULAI MAIN")) StartGame(difficulty);
            if (Btn(new Rect(cx - 200, 442, 400, 48), "Cara Bermain")) showHelp = true;
            float y = 502;
            if (HasExitListeners)
            {
                if (Btn(new Rect(cx - 200, y, 400, 48), "Kembali ke Menu Game")) RequestExit();
                y += 60;
            }
            if (Btn(new Rect(cx - 200, y, 400, 48), "Keluar"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }

        // Layar 'Cara Bermain' (kontrol + aturan).
        void DrawHelp(float vw)
        {
            float cx = vw * 0.5f;
            Rect r = new Rect(cx - 480, 175, 960, 450);
            if (Event.current.type == EventType.Layout) uiRects.Add(r);
            RFill(r, PanelCol, 18f);
            string t =
                "KONTROL\n" +
                "- Gerakkan mouse : membidik (tongkat mengikuti kursor). A/D atau panah kiri/kanan : bidik halus (Shift = lebih halus).\n" +
                "- Tembak : tekan & tahan klik kiri, TARIK mouse menjauhi arah bidik (seperti menarik tongkat), lepas untuk menembak. Klik kanan = batal.\n" +
                "- Alternatif : slider POWER di kiri, atau W/S lalu Space.\n" +
                "- SPIN : geser titik merah (kanan bawah). Atas = topspin/follow, bawah = backspin/draw, kiri/kanan = putaran samping. Efeknya nyata di fisika.\n" +
                "- Bola putih di tangan : gerakkan mouse, klik untuk menaruh.  Esc : jeda.\n\n" +
                "ATURAN (seperti 8 Ball Pool)\n" +
                "- Setelah break meja terbuka; bola pertama yang masuk menentukan grup SOLID (1-7) atau STRIPE (9-15).\n" +
                "- Masukkan semua bola grupmu, lalu bola 8 ke kantong yang kamu pilih (klik kantongnya).\n" +
                "- Foul: bola putih masuk, tidak kena bola, bola pertama yang kena salah, atau tidak ada bola menyentuh bantalan. Lawan mendapat bola di tangan.\n" +
                "- Bola 8 masuk lebih awal / salah kantong / disertai foul = KALAH. Bola 8 masuk saat break = susun ulang.";
            GUI.Label(new Rect(r.x + 24, r.y + 14, r.width - 48, r.height - 80), t, sWrap);
            if (Btn(new Rect(cx - 100, r.yMax - 62, 200, 44), "Tutup")) showHelp = false;
        }

        // ------------------------------------------------------------ HUD
        // Teks status giliran di tengah atas.
        string StatusText()
        {
            switch (state)
            {
                case GState.PlacingCue: return current == 0 ? "Letakkan bola putih" : "Komputer menaruh bola putih";
                case GState.Aiming: return "Giliran KAMU";
                case GState.Shooting:
                case GState.BallsMoving: return current == 0 ? "Giliran KAMU" : "Giliran KOMPUTER";
                case GState.AIThinking:
                case GState.AIAiming: return "Giliran KOMPUTER";
                case GState.GameOver: return "Permainan selesai";
            }
            return "";
        }

        // Kartu pemain: nama, grup (solid/stripe), dan ikon bola yang tersisa/sudah masuk.
        void DrawPlayerPanel(Rect r, int who, string name)
        {
            bool active = current == who && state != GState.GameOver;
            RFill(r, active ? new Color(0.30f, 0.20f, 0.04f, 0.88f) : PanelCol, 14f);
            if (active) RFill(new Rect(r.x, r.yMax - 5, r.width, 5), new Color(Gold.r, Gold.g, Gold.b, 0.6f + 0.4f * uiPulse), 3f);
            Text(new Rect(r.x + 14, r.y + 4, r.width - 20, 28), name, sMid, Color.white);
            if (group[who] < 0)
            {
                Text(new Rect(r.x + 14, r.y + 40, r.width - 20, 30), "Meja terbuka", sSmall, new Color(0.85f, 0.85f, 0.85f));
                return;
            }
            Text(new Rect(r.xMax - 100, r.y + 6, 90, 24), group[who] == 0 ? "SOLID" : "STRIPE", sSmall, Gold);
            for (int i = 0; i < 8; i++)
            {
                int n = (i < 7) ? (group[who] == 0 ? i + 1 : i + 9) : 8;
                Ball b = FindBall(n);
                bool gone = b != null && b.pocketed;
                float a = gone ? 0.2f : 1f;
                if (n == 8 && !EightPhase(who) && !gone) a = 0.45f;
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.DrawTexture(new Rect(r.x + 14 + i * 38, r.y + 38, 32, 32), GetIcon(n));
                GUI.color = Color.white;
            }
        }

        // HUD saat bermain: dua kartu pemain, status giliran, pesan, power, spin, tombol jeda.
        void DrawHUD(float vw)
        {
            DrawPlayerPanel(new Rect(16, 12, 336, 80), 0, "KAMU");
            DrawPlayerPanel(new Rect(vw - 352, 12, 336, 80), 1, "KOMPUTER - " + difficulty.ToString().ToUpper());

            Text(new Rect(vw * 0.5f - 250, 14, 500, 36), StatusText(), sCenter, Color.white);
            if (toastTime > 0f)
            {
                float fade = Mathf.Clamp01(toastTime / 0.4f);
                Rect tr = new Rect(vw * 0.5f - 330, 56, 660, 40);
                RFill(tr, new Color(0f, 0f, 0f, 0.62f * fade), 12f);
                Color tc = toastWarn ? new Color(1f, 0.5f, 0.4f) : new Color(1f, 0.93f, 0.55f);
                tc.a = fade;
                Text(tr, toast, sBtn, tc);
            }

            bool humanTurn = current == 0 && (state == GState.Aiming || state == GState.Shooting);
            if (humanTurn || state == GState.AIAiming)
            {
                DrawPower(humanTurn);
                if (humanTurn) DrawSpin(vw);
            }

            if (Btn(new Rect(vw - 168, 104, 152, 36), "Jeda (Esc)")) TogglePause();

            if (state == GState.Aiming && EightPhase(0) && calledPocket < 0)
            {
                Rect br = new Rect(vw * 0.5f - 250, 654, 500, 40);
                RFill(br, new Color(0.9f, 0.55f, 0.05f, 0.7f + 0.2f * uiPulse), 12f);
                Text(br, "Klik kantong untuk bola 8", sBtn, Color.white);
            }
            else if (state == GState.Aiming)
            {
                Text(new Rect(vw * 0.5f - 480, 684, 960, 28), "Gerakkan mouse = bidik   |   Tahan klik & tarik ke belakang = kekuatan, lepas = tembak   |   Space = tembak", sSmall, new Color(1f, 1f, 1f, 0.75f));
            }
        }

        // SLIDER KEKUATAN (kiri). Bisa ditarik dengan mouse; lepas = tembak. Juga menampilkan kekuatan saat mouse menarik tongkat.
        void DrawPower(bool interactive)
        {
            powerShown = Mathf.Lerp(powerShown, power, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
            powerRect = new Rect(30, 160, 40, 380);
            if (Event.current.type == EventType.Layout)
                uiRects.Add(new Rect(powerRect.x - 16, powerRect.y - 40, powerRect.width + 32, powerRect.height + 90));
            RFill(new Rect(powerRect.x - 8, powerRect.y - 8, powerRect.width + 16, powerRect.height + 16), PanelCol, 14f);
            Text(new Rect(powerRect.x - 12, powerRect.y - 38, 90, 28), "POWER", sSmall, Color.white);
            RFill(powerRect, new Color(0f, 0f, 0f, 0.55f), 8f);
            float h = powerRect.height * powerShown;
            if (h > 4f)
            {
                Color c = Color.Lerp(new Color(0.2f, 0.85f, 0.3f), new Color(0.95f, 0.2f, 0.15f), powerShown);
                RFill(new Rect(powerRect.x + 3, powerRect.y + 3, powerRect.width - 6, Mathf.Max(2f, h - 6f)), c, 6f);
            }
            RFill(new Rect(powerRect.x - 6, powerRect.y + h - 4f, powerRect.width + 12, 8), Color.white, 4f);
            Text(new Rect(powerRect.x - 4, powerRect.yMax + 12, 70, 26), Mathf.RoundToInt(power * 100f) + "%", sSmall, Color.white);

            Event e = Event.current;
            if (!interactive || paused || state != GState.Aiming || pulling) { draggingPower = false; return; }
            Rect hit = new Rect(powerRect.x - 16, powerRect.y - 12, powerRect.width + 32, powerRect.height + 24);
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition)) draggingPower = true;
            if (draggingPower && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                power = Mathf.Clamp01((e.mousePosition.y - powerRect.y) / powerRect.height);
                e.Use();
            }
            else if (draggingPower && e.type == EventType.MouseUp)
            {
                draggingPower = false;
                e.Use();
                if (power > 0.04f) TryShoot();
            }
        }

        // PAD SPIN (kanan bawah): geser titik merah. Atas = topspin/follow, bawah = backspin/draw, kiri-kanan = putaran samping.
        void DrawSpin(float vw)
        {
            Vector2 ctr = new Vector2(vw - 76f, 596f);
            float rad = 50f;
            Rect area = new Rect(ctr.x - rad - 10, ctr.y - rad - 30, rad * 2 + 20, rad * 2 + 70);
            if (Event.current.type == EventType.Layout) uiRects.Add(area);
            RFill(area, new Color(0f, 0f, 0f, 0.35f), 14f);
            Text(new Rect(ctr.x - 24, ctr.y - rad - 28, 80, 24), "SPIN", sSmall, Color.white);
            GUI.color = new Color(0.95f, 0.95f, 0.95f, 0.95f);
            GUI.DrawTexture(new Rect(ctr.x - rad, ctr.y - rad, rad * 2, rad * 2), circleTex);
            GUI.color = new Color(0.82f, 0.82f, 0.82f, 0.95f);
            GUI.DrawTexture(new Rect(ctr.x - rad * 0.55f, ctr.y - rad * 0.55f, rad * 1.1f, rad * 1.1f), circleTex);
            GUI.color = Color.white;
            Fill(new Rect(ctr.x - rad, ctr.y - 0.5f, rad * 2, 1f), new Color(0f, 0f, 0f, 0.25f));
            Fill(new Rect(ctr.x - 0.5f, ctr.y - rad, 1f, rad * 2), new Color(0f, 0f, 0f, 0.25f));
            Vector2 dot = new Vector2(ctr.x + spin.x * rad * 0.78f, ctr.y - spin.y * rad * 0.78f);
            GUI.color = new Color(0.9f, 0.1f, 0.1f);
            GUI.DrawTexture(new Rect(dot.x - 8, dot.y - 8, 16, 16), circleTex);
            GUI.color = Color.white;
            if (Btn(new Rect(ctr.x - 36, ctr.y + rad + 6, 72, 22), "reset")) spin = Vector2.zero;

            Event e = Event.current;
            if (paused || state != GState.Aiming) { draggingSpin = false; return; }
            Rect hit = new Rect(ctr.x - rad - 6, ctr.y - rad - 6, rad * 2 + 12, rad * 2 + 12);
            if (e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition)) draggingSpin = true;
            if (draggingSpin && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                Vector2 v = new Vector2((e.mousePosition.x - ctr.x) / (rad * 0.78f), -(e.mousePosition.y - ctr.y) / (rad * 0.78f));
                spin = Vector2.ClampMagnitude(v, 1f);
                e.Use();
            }
            else if (draggingSpin && e.type == EventType.MouseUp)
            {
                draggingSpin = false;
                e.Use();
            }
        }

        // Layar jeda (Esc).
        void DrawPause(float vw)
        {
            float cx = vw * 0.5f;
            Fill(new Rect(0, 0, vw, 720), new Color(0f, 0f, 0f, 0.6f));
            Text(new Rect(cx - 300, 170, 600, 70), "JEDA", sBig, Gold);
            if (Btn(new Rect(cx - 180, 270, 360, 54), "Lanjutkan")) TogglePause();
            if (Btn(new Rect(cx - 180, 336, 360, 54), "Mulai Ulang")) StartGame(difficulty);
            if (Btn(new Rect(cx - 180, 402, 360, 54), "Menu Utama")) GoToMenu();
        }

        // Layar menang / kalah beserta alasannya.
        void DrawGameOver(float vw)
        {
            float cx = vw * 0.5f;
            Fill(new Rect(0, 0, vw, 720), new Color(0f, 0f, 0f, 0.55f));
            bool win = winner == 0;
            Text(new Rect(cx - 450, 190, 900, 80), win ? "KAMU MENANG!" : "KOMPUTER MENANG", sTitle, win ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.5f, 0.45f));
            Text(new Rect(cx - 450, 275, 900, 40), endReason, sCenter, Color.white);
            if (Btn(new Rect(cx - 180, 350, 360, 56), "Main Lagi")) StartGame(difficulty);
            if (Btn(new Rect(cx - 180, 418, 360, 56), "Menu Utama")) GoToMenu();
        }
    }
}
