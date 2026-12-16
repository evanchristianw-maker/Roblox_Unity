// =====================================================================================
//  PoolGame2D.cs  -  OTAK GAME: alur giliran, aturan 8 Ball Pool, input, tampilan bidikan
// -------------------------------------------------------------------------------------
//  Script ini menempel di objek "Billiard2D_Game" di Hierarchy.
//  Semua objek visual (meja, bola, tongkat, garis bidik, suara) SUDAH ADA di scene dan
//  ditautkan lewat kolom Inspector di bawah. Script ini hanya menggerakkannya.
//
//  PETA ISI FILE (cari dengan Ctrl+F pada kode "[Bagian ...]"):
//    [Bagian 1]  Tautan objek scene (kolom Inspector)
//    [Bagian 2]  Variabel status game
//    [Bagian 3]  Awake / persiapan
//    [Bagian 4]  Bola: membuat, menyusun segitiga (RackBalls), daftar bola/target
//    [Bagian 5]  Alur permainan: menu, mulai game, giliran (BeginTurn), giliran komputer (AITurn), menembak (DoShot)
//    [Bagian 6]  Event dari fisika (suara + pencatat aturan)
//    [Bagian 7]  ATURAN 8 BALL POOL: CheckSettled, EndShot (foul, grup solid/stripe, menang/kalah)
//    [Bagian 8]  Update & input pemain (membidik, menarik tongkat, menaruh bola putih)
//    [Bagian 9]  Tampilan: sinkron posisi bola, tongkat, garis bidik
//
//  Untuk digabung ke game hub: berlangganan event PoolGame2D.ExitRequested.
// =====================================================================================
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    public partial class PoolGame2D : MonoBehaviour
    {
        public static PoolGame2D Instance;
        public static event System.Action ExitRequested;          // dipicu tombol "Kembali ke Menu Game"
        public static bool HasExitListeners { get { return ExitRequested != null; } }

        public Difficulty difficulty = Difficulty.Normal;         // level yang dipilih di menu

        // ============================================================================
        // [Bagian 1]  TAUTAN OBJEK SCENE (otomatis terisi oleh menu Billiard 2D > Bangun Scene)
        // ============================================================================
        [Header("Kamera")]
        public Camera cam;                                        // kamera orthographic (2D)

        [Header("Bola: urutan harus nomor 0 (putih) sampai 15")]
        public BallView[] ballViews = new BallView[16];

        [Header("Tongkat")]
        public Transform cueRoot;                                 // ujung tongkat (titik putar)
        public Transform cueShadowRoot;                           // bayangan tongkat

        [Header("Garis bidik & penanda")]
        public LineRenderer aimLine;                              // garis dari bola putih ke ghost ball
        public LineRenderer objLine;                              // arah bola target setelah dipukul
        public LineRenderer cueLine;                              // arah bola putih setelah tumbukan/pantulan
        public LineRenderer ghostRing;                            // lingkaran ghost ball / penanda penempatan
        public LineRenderer headLine;                             // garis batas area break
        public LineRenderer calledRing;                           // penanda kantong yang dipanggil komputer
        public LineRenderer[] pocketRings = new LineRenderer[6];  // lingkaran pilihan kantong (bola 8)

        [Header("Suara (boleh diganti dengan file audio lain)")]
        public AudioSource sfx;
        public AudioClip clipBall;                                // bola menabrak bola
        public AudioClip clipCushion;                             // bola menabrak bantalan
        public AudioClip clipPocket;                              // bola masuk kantong
        public AudioClip clipCue;                                 // tongkat memukul bola putih

        [Header("Gambar untuk UI (HUD)")]
        public Texture2D[] ballIcons = new Texture2D[16];         // ikon bola di panel pemain
        public Texture2D circleTex;                               // lingkaran untuk pad spin

        // ============================================================================
        // [Bagian 2]  VARIABEL STATUS GAME
        // ============================================================================
        PoolPhysics phys;                                         // mesin fisika
        readonly List<Ball> balls = new List<Ball>();             // data semua bola yang aktif
        Ball cue;                                                 // bola putih
        readonly Material[] ballMats = new Material[16];          // salinan material tiap bola (untuk memutar angka)

        float acc;                                                // sisa waktu yang belum dipakai fisika
        bool anyMoving;                                           // masih ada bola bergerak?

        GState state = GState.Menu;
        bool paused;
        int current;                                              // yang sedang jalan: 0 = pemain, 1 = komputer
        readonly int[] group = { -1, -1 };                        // grup tiap pemain: -1 belum ada (meja terbuka), 0 solid, 1 stripe
        bool breakShot = true;                                    // true = tembakan pertama (break)
        bool ballInHand, kitchenOnly, placeValid = true;          // bola di tangan; hanya boleh di area break; posisi valid?
        int winner = -1;
        string endReason = "";
        int dropping;                                             // jumlah bola yang sedang animasi jatuh

        float aimAngle;                                           // arah bidik (derajat)
        float power = 0.5f;                                       // kekuatan 0..1
        Vector2 spin, spinUsed;                                   // spin pilihan pemain (x = samping, y = atas/bawah)
        bool pulling;                                             // sedang menarik tongkat dengan mouse?
        Vector2 pullStart, pullDir;
        int calledPocket = -1;                                    // kantong yang dipanggil untuk bola 8
        float cuePull = 0.1f;                                     // jarak tongkat ditarik ke belakang (animasi)

        // pencatat satu tembakan (dipakai EndShot untuk menilai aturan)
        readonly List<Ball> pocketedThisShot = new List<Ball>();  // bola yang masuk pada tembakan ini
        Ball firstHit;                                            // bola pertama yang disentuh bola putih
        bool railAfterContact;                                    // ada bola menyentuh bantalan setelah tumbukan?
        int ownRemainingAtStart;                                  // sisa bola grup sendiri sebelum menembak
        float shotTimer, stillTime;

        Vector3 prevMouse;
        string toast = "";                                        // pesan singkat di layar
        float toastTime;
        bool toastWarn;

        float demoT;                                              // demo break otomatis di menu
        bool demoRunning;

        // ============================================================================
        // [Bagian 3]  PERSIAPAN
        // ============================================================================
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 1;           // sinkron dengan refresh monitor (gerak mulus)
            QualitySettings.antiAliasing = 4;         // tepi garis lebih halus

            if (cam == null) cam = Camera.main;
            if (cam == null || ballViews == null || ballViews.Length < 16 || ballViews[0] == null)
            {
                Debug.LogError("[Billiard2D] Scene belum lengkap. Pakai menu: Billiard 2D > Bangun Ulang Scene dari Aset.");
                enabled = false;
                return;
            }
            // buat salinan material tiap bola, supaya setiap bola bisa punya orientasi sendiri
            for (int i = 0; i < 16; i++) ballMats[i] = ballViews[i].rend.material;

            phys = new PoolPhysics(balls);
            phys.BallHit = OnBallBall;                // daftarkan event fisika
            phys.CushionHit = OnCushion;
            phys.Pocketed = OnPocket;

            GoToMenu();
        
            ExitRequested -= ReturnToMainMenu;
            ExitRequested += ReturnToMainMenu;}

        void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
        void OnDestroy()
        {
            ExitRequested -= ReturnToMainMenu;
            Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        // ============================================================================
        // [Bagian 4]  BOLA
        // ============================================================================
        // Mengaktifkan objek bola nomor n di scene dan mengisinya dengan data awal.
        Ball MakeBall(int n, Vector2 pos)
        {
            BallView v = ballViews[n];
            Ball b = new Ball();
            b.number = n;
            b.pos = pos;
            b.InitOrientation();
            b.view = v;
            b.root = v.gameObject;
            b.tr = v.transform;
            b.mat = ballMats[n];
            b.shadowTr = v.shadow;
            b.shadowSr = v.shadowSr;
            v.gameObject.SetActive(true);
            v.shadow.gameObject.SetActive(true);
            b.tr.localScale = Vector3.one;
            b.shadowSr.color = new Color(0f, 0f, 0f, 0.42f);
            balls.Add(b);
            return b;
        }

        // Mengosongkan data bola (objek tetap ada di scene, hanya dipakai ulang).
        void ClearBalls()
        {
            StopAllCoroutines();
            balls.Clear();
            dropping = 0;
            pocketedThisShot.Clear();
            firstHit = null;
            anyMoving = false;
            acc = 0f;
        }

        // Menyusun 15 bola dalam segitiga + bola putih di head spot.
        // Aturan susunan: bola 8 di tengah baris ke-3, dua sudut belakang = satu solid & satu stripe, sisanya acak.
        void RackBalls()
        {
            ClearBalls();
            List<int> solids = new List<int> { 1, 2, 3, 4, 5, 6, 7 };
            List<int> stripes = new List<int> { 9, 10, 11, 12, 13, 14, 15 };
            int cornerA = solids[Random.Range(0, solids.Count)];
            int cornerB = stripes[Random.Range(0, stripes.Count)];
            solids.Remove(cornerA);
            stripes.Remove(cornerB);
            List<int> rest = new List<int>();
            rest.AddRange(solids);
            rest.AddRange(stripes);
            Cfg.Shuffle(rest);
            int[] layout = new int[15];
            layout[4] = 8;                                                     // bola 8 di tengah
            if (Random.value < 0.5f) { layout[10] = cornerA; layout[14] = cornerB; }
            else { layout[10] = cornerB; layout[14] = cornerA; }               // dua sudut belakang
            int ri = 0;
            for (int i = 0; i < 15; i++) if (layout[i] == 0) layout[i] = rest[ri++];

            float dx = 2f * Cfg.R * 0.8660254f * 1.002f;                       // jarak antar baris (segitiga sama sisi)
            float dy = 2f * Cfg.R * 1.002f;                                    // jarak antar bola satu baris
            int idx = 0;
            for (int row = 0; row < 5; row++)
                for (int j = 0; j <= row; j++)
                    MakeBall(layout[idx++], new Vector2(Cfg.FootX + row * dx, (j - row * 0.5f) * dy));
            cue = MakeBall(0, new Vector2(Cfg.HeadX, 0f));
        }

        Ball FindBall(int n)
        {
            for (int i = 0; i < balls.Count; i++) if (balls[i].number == n) return balls[i];
            return null;
        }

        // Semua bola selain putih yang masih di meja.
        List<Ball> ObjectBalls()
        {
            List<Ball> l = new List<Ball>();
            for (int i = 0; i < balls.Count; i++) if (!balls[i].pocketed && !balls[i].IsCue) l.Add(balls[i]);
            return l;
        }

        // Sisa bola grup g (0 solid / 1 stripe) di meja.
        int RemainingOf(int g)
        {
            int c = 0;
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b.pocketed) continue;
                if (g == 0 && b.IsSolid) c++;
                else if (g == 1 && b.IsStripe) c++;
            }
            return c;
        }

        // Apakah bola b milik pemain who (sesuai grupnya)?
        bool IsOwn(int who, Ball b)
        {
            if (group[who] == 0) return b.IsSolid;
            if (group[who] == 1) return b.IsStripe;
            return false;
        }

        // Fase bola 8: semua bola grup sendiri sudah habis, tinggal bola 8.
        bool EightPhase(int who)
        {
            if (group[who] < 0) return false;
            if (RemainingOf(group[who]) != 0) return false;
            Ball e = FindBall(8);
            return e != null && !e.pocketed;
        }

        // Bola yang BOLEH dipukul pertama oleh pemain who.
        List<Ball> TargetsFor(int who)
        {
            List<Ball> l = new List<Ball>();
            bool eight = EightPhase(who);
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b.pocketed || b.IsCue) continue;
                if (group[who] < 0) { if (!b.IsEight) l.Add(b); }       // meja terbuka: semua kecuali bola 8
                else if (eight) { if (b.IsEight) l.Add(b); }            // fase akhir: hanya bola 8
                else if (IsOwn(who, b)) l.Add(b);                       // normal: bola grup sendiri
            }
            return l;
        }

        // ============================================================================
        // [Bagian 5]  ALUR PERMAINAN
        // ============================================================================
        // Kembali ke menu utama (bola disusun ulang untuk demo break).
        public void GoToMenu()
        {
            StopAllCoroutines();
            paused = false;
            Time.timeScale = 1f;
            RackBalls();
            state = GState.Menu;
            group[0] = group[1] = -1;
            breakShot = true;
            demoT = 0f;
            demoRunning = false;
            HideAimVisuals();
            cueRoot.gameObject.SetActive(false);
            cueShadowRoot.gameObject.SetActive(false);
        }

        // Dipanggil tombol "MULAI MAIN".
        public void StartGame(Difficulty d)
        {
            difficulty = d;
            paused = false;
            demoRunning = false;
            Time.timeScale = 1f;
            winner = -1;
            endReason = "";
            group[0] = group[1] = -1;
            breakShot = true;
            current = 0;                       // pemain break lebih dulu
            RackBalls();
            ballInHand = true;                 // bola putih ditaruh di area break
            kitchenOnly = true;
            aimAngle = 0f;
            BeginTurn();
        }

        // Memunculkan kembali bola putih (setelah masuk kantong) di head spot.
        void ReviveCue()
        {
            if (cue.pocketed)
            {
                cue.pocketed = false;
                cue.pocketIndex = -1;
                cue.dropT = -1f;
                cue.root.SetActive(true);
                cue.shadowTr.gameObject.SetActive(true);
                cue.tr.localScale = Vector3.one;
                cue.pos = new Vector2(Cfg.HeadX, 0f);
            }
            cue.vel = Vector2.zero;
            cue.wx = cue.wy = cue.wz = 0f;
            cue.sliding = false;
        }

        // Memulai giliran pemain "current". Dipanggil setelah EndShot.
        void BeginTurn()
        {
            calledPocket = -1;
            spin = Vector2.zero;
            power = 0.5f;
            pulling = false;
            cuePull = 0.5f;
            if (current == 0)
            {
                if (ballInHand)
                {
                    ReviveCue();
                    state = GState.PlacingCue;
                    Toast(kitchenOnly ? "Letakkan bola putih di belakang garis (klik)" : "Bola di tangan! Klik untuk menaruh bola putih", 3f, false);
                }
                else
                {
                    state = GState.Aiming;
                    OnAimStart();
                }
            }
            else StartCoroutine(AITurn());     // giliran komputer
        }

        // Mengarahkan bidikan awal ke bola target terdekat (atau ke segitiga saat break).
        void OnAimStart()
        {
            List<Ball> targets = TargetsFor(current);
            Ball nearest = null;
            float bd = 1e9f;
            for (int i = 0; i < targets.Count; i++)
            {
                float d = (targets[i].pos - cue.pos).sqrMagnitude;
                if (d < bd) { bd = d; nearest = targets[i]; }
            }
            if (breakShot) aimAngle = Cfg.AngleOf(new Vector2(Cfg.FootX, 0f) - cue.pos);
            else if (nearest != null) aimAngle = Cfg.AngleOf(nearest.pos - cue.pos);
            if (current == 0 && EightPhase(0)) Toast("Bola 8! Klik sebuah kantong untuk memanggilnya", 3.5f, false);
        }

        // ---- GILIRAN KOMPUTER (coroutine = berjalan bertahap lintas frame) ----
        IEnumerator AITurn()
        {
            state = GState.AIThinking;
            yield return new WaitForSeconds(0.9f);                             // "berpikir"
            List<Ball> targets = TargetsFor(1);
            List<Ball> objs = ObjectBalls();
            if (ballInHand)                                                    // komputer menaruh bola putih
            {
                ReviveCue();
                cue.pos = PoolAI2D.ChoosePlacement(objs, targets, phys, difficulty, kitchenOnly, breakShot);
                ballInHand = false;
                yield return new WaitForSeconds(0.5f);
            }
            AIShot plan = PoolAI2D.Plan(cue.pos, objs, targets, phys, difficulty, breakShot);   // rencana tembakan (PoolAI2D)
            state = GState.AIAiming;
            calledPocket = plan.calledPocket;

            // memutar bidikan perlahan ke arah tembakan
            float startA = aimAngle;
            float delta = Mathf.DeltaAngle(startA, plan.angle);
            float t = 0f, dur = 1.0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                aimAngle = startA + delta * Mathf.SmoothStep(0f, 1f, t / dur);
                yield return null;
            }
            aimAngle = startA + delta;

            // menarik tongkat ke belakang sesuai kekuatan
            power = plan.power;
            float pullTo = 0.08f + power * 1.0f;
            float from = cuePull;
            t = 0f; dur = 0.7f;
            while (t < dur)
            {
                t += Time.deltaTime;
                cuePull = Mathf.Lerp(from, pullTo, Mathf.SmoothStep(0f, 1f, t / dur));
                yield return null;
            }
            yield return new WaitForSeconds(0.25f);
            yield return StartCoroutine(DoShot(aimAngle, plan.power, plan.spin));   // tembak
        }

        // Dipanggil saat pemain melepas klik / menekan Space.
        public void TryShoot()
        {
            if (state != GState.Aiming || paused) return;
            if (EightPhase(0) && calledPocket < 0)    // bola 8 wajib memilih kantong
            {
                Toast("Pilih kantong untuk bola 8 dulu (klik kantong)", 2.5f, true);
                return;
            }
            StartCoroutine(DoShot(aimAngle, power, spin));
        }

        // Animasi tongkat maju, lalu bola putih dipukul dan fisika dimulai.
        IEnumerator DoShot(float angle, float p, Vector2 sp)
        {
            state = GState.Shooting;
            aimAngle = angle;
            pulling = false;
            float startPull = cuePull;
            float t = 0f;
            const float dur = 0.09f;
            while (t < dur)                           // tongkat bergerak maju dengan cepat
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                cuePull = Mathf.Lerp(startPull, -0.02f, k * k);
                yield return null;
            }
            // reset pencatat tembakan
            pocketedThisShot.Clear();
            firstHit = null;
            railAfterContact = false;
            spinUsed = sp;
            ownRemainingAtStart = group[current] >= 0 ? RemainingOf(group[current]) : -1;
            shotTimer = 0f;
            stillTime = 0f;
            // PUKULAN: beri kecepatan + spin pada bola putih (PoolPhysics.Strike)
            PoolPhysics.Strike(cue, Cfg.Dir(angle), Cfg.PowerToSpeed(p), sp.x, sp.y);
            anyMoving = true;
            acc = 0f;
            PlayClip(clipCue, 0.35f + 0.65f * p);
            state = GState.BallsMoving;
        }

        // ============================================================================
        // [Bagian 6]  EVENT DARI FISIKA (suara + pencatat aturan)
        // ============================================================================
        void PlayClip(AudioClip c, float vol)
        {
            if (sfx != null && c != null) sfx.PlayOneShot(c, Mathf.Clamp01(vol));
        }

        // Bola menabrak bola: bunyikan suara; catat bola pertama yang disentuh bola putih.
        void OnBallBall(Ball a, Ball b, float rel)
        {
            PlayClip(clipBall, Mathf.Clamp01(rel / 12f) * 0.9f + 0.05f);      // makin keras tabrakan, makin keras suara
            if (state != GState.BallsMoving) return;
            if (firstHit != null) return;
            if (a.IsCue) firstHit = b;
            else if (b.IsCue) firstHit = a;
        }

        // Bola menabrak bantalan: bunyikan suara; catat bahwa ada bola menyentuh bantalan setelah tumbukan.
        void OnCushion(Ball b, float speed)
        {
            PlayClip(clipCushion, Mathf.Clamp01(speed / 9f) * 0.8f + 0.05f);
            if (state == GState.BallsMoving && firstHit != null) railAfterContact = true;
        }

        // Bola masuk kantong: mulai animasi jatuh; catat bola yang masuk.
        void OnPocket(Ball b, int pi)
        {
            b.dropT = 0f;
            b.dropFrom = b.pos;
            b.dropTo = phys.pocketPos[pi];
            dropping++;
            PlayClip(clipPocket, 0.9f);
            if (state == GState.BallsMoving && !b.IsCue) pocketedThisShot.Add(b);
        }

        // ============================================================================
        // [Bagian 7]  ATURAN 8 BALL POOL
        // ============================================================================
        // Menunggu semua bola berhenti, lalu menilai tembakan (EndShot).
        void CheckSettled()
        {
            shotTimer += Time.deltaTime;
            if (!anyMoving && dropping == 0)
            {
                stillTime += Time.deltaTime;
                if (stillTime > 0.45f) EndShot();      // sudah diam cukup lama
            }
            else stillTime = 0f;
            if (shotTimer > 60f)                       // pengaman: paksa berhenti setelah 60 detik
            {
                for (int i = 0; i < balls.Count; i++) { balls[i].vel = Vector2.zero; balls[i].sliding = false; }
                anyMoving = false;
            }
        }

        // PENILAIAN TEMBAKAN. Urutan pengecekan:
        //   1. Cek FOUL  : bola putih masuk / tidak kena bola / bola pertama salah / tidak ada bola menyentuh bantalan
        //   2. Cek BOLA 8: menang, kalah, atau susun ulang (jika masuk saat break)
        //   3. Tentukan grup (solid/stripe) pada bola pertama yang masuk saat meja terbuka
        //   4. Tentukan giliran: lanjut / pindah / lawan mendapat "bola di tangan"
        void EndShot()
        {
            int me = current, opp = 1 - me;
            string who = me == 0 ? "Kamu" : "Komputer";
            bool wasBreak = breakShot;
            bool scratch = cue.pocketed;                                   // bola putih masuk kantong
            Ball eight = pocketedThisShot.Find(b => b.IsEight);            // bola 8 masuk pada tembakan ini?

            // ---- 1. FOUL ----
            bool foul = false;
            string foulMsg = "";
            if (scratch) { foul = true; foulMsg = "Foul: bola putih masuk kantong"; }
            else if (firstHit == null) { foul = true; foulMsg = "Foul: bola putih tidak mengenai bola apa pun"; }
            else
            {
                bool legal;
                if (group[me] < 0) legal = !firstHit.IsEight;              // meja terbuka: tidak boleh bola 8 dulu
                else if (ownRemainingAtStart == 0) legal = firstHit.IsEight; // fase akhir: harus bola 8
                else legal = IsOwn(me, firstHit);                           // normal: harus bola grup sendiri
                if (!legal) { foul = true; foulMsg = "Foul: bola pertama yang dikenai salah"; }
            }
            if (!foul && pocketedThisShot.Count == 0 && !railAfterContact)
            {
                foul = true;
                foulMsg = "Foul: tidak ada bola menyentuh bantalan setelah tumbukan";
            }

            // ---- 2. BOLA 8 ----
            if (eight != null)
            {
                if (wasBreak)    // masuk saat break: susun ulang, yang break tetap sama
                {
                    Toast("Bola 8 masuk saat break - susun ulang!", 3f, false);
                    RackBalls();
                    ballInHand = true;
                    kitchenOnly = true;
                    BeginTurn();
                    return;
                }
                // menang hanya jika: tanpa foul + semua bola grup sudah habis + masuk ke kantong yang dipanggil
                bool legalEight = !foul && group[me] >= 0 && ownRemainingAtStart == 0 && eight.pocketIndex == calledPocket;
                if (legalEight) { EndGame(me, who + " memasukkan bola 8 dengan benar!"); return; }
                string why;
                if (scratch) why = "bola putih ikut masuk saat menembak bola 8";
                else if (group[me] < 0 || ownRemainingAtStart != 0) why = "bola 8 masuk sebelum semua bola grup habis";
                else if (foul) why = "foul saat menembak bola 8";
                else why = "bola 8 masuk ke kantong yang salah";
                EndGame(opp, who + " kalah: " + why);
                return;
            }

            // ---- 3 & 4. GRUP + GILIRAN ----
            bool keep = false;      // true = pemain jalan lagi
            if (!foul)
            {
                if (group[me] < 0)    // meja masih terbuka
                {
                    if (wasBreak) keep = pocketedThisShot.Count > 0;       // break: ada bola masuk -> jalan lagi, grup belum ditentukan
                    else
                    {
                        Ball first = pocketedThisShot.Find(b => !b.IsEight);
                        if (first != null)                                  // bola pertama yang masuk menentukan grup
                        {
                            group[me] = first.IsSolid ? 0 : 1;
                            group[opp] = 1 - group[me];
                            keep = true;
                            Toast(who + " mendapat bola " + (group[me] == 0 ? "SOLID (1-7)" : "STRIPE (9-15)"), 3f, false);
                        }
                    }
                }
                else keep = pocketedThisShot.Exists(b => IsOwn(me, b));    // jalan lagi jika memasukkan bola grup sendiri
            }
            breakShot = false;

            if (foul)
            {
                current = opp;                  // giliran pindah
                ballInHand = true;              // lawan mendapat bola di tangan
                kitchenOnly = wasBreak;
                Toast(foulMsg + " - " + (opp == 0 ? "kamu" : "komputer") + " mendapat bola di tangan", 3.5f, true);
            }
            else if (!keep) current = opp;      // tidak ada bola masuk -> giliran pindah
            BeginTurn();
        }

        // Menampilkan layar menang/kalah.
        void EndGame(int w, string reason)
        {
            winner = w;
            endReason = reason;
            state = GState.GameOver;
            HideAimVisuals();
            cueRoot.gameObject.SetActive(false);
            cueShadowRoot.gameObject.SetActive(false);
        }

        // Pesan singkat di tengah atas layar.
        void Toast(string msg, float dur, bool warn)
        {
            toast = msg;
            toastTime = dur;
            toastWarn = warn;
        }

        void TogglePause()
        {
            if (state == GState.Menu) return;
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        // Dipanggil tombol "Kembali ke Menu Game" (jika game ini digabung dengan game lain).
        public static void RequestExit()
        {
            if (ExitRequested != null) ExitRequested();
        }

        // ============================================================================
        // [Bagian 8]  UPDATE & INPUT PEMAIN
        // ============================================================================
        // Posisi mouse dalam koordinat dunia.
        Vector2 MouseWorld()
        {
            Vector3 m = Input.mousePosition;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(m.x, m.y, -cam.transform.position.z));
            return new Vector2(w.x, w.y);
        }

        // Menyesuaikan zoom kamera agar seluruh meja selalu terlihat di rasio layar apa pun.
        void FitCamera()
        {
            float needH = Cfg.W + 2f * (Cfg.Cush + Cfg.Rail) + 1.1f;
            float needW = Cfg.L + 2f * (Cfg.Cush + Cfg.Rail) + 0.6f;
            cam.orthographicSize = Mathf.Max(needH * 0.5f, needW * 0.5f / cam.aspect);
        }

        // Dipanggil tiap frame. Hanya memilih apa yang dikerjakan sesuai status game.
        void Update()
        {
            FitCamera();
            if (toastTime > 0f) toastTime -= Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();

            if (!paused)
            {
                switch (state)
                {
                    case GState.Menu: UpdateDemo(); break;                        // demo break di belakang menu
                    case GState.PlacingCue: HandlePlacing(); break;               // menaruh bola putih
                    case GState.Aiming: HandleAiming(); break;                    // membidik & menarik tongkat
                    case GState.BallsMoving: RunPhysics(); CheckSettled(); break; // fisika berjalan
                }
            }
            prevMouse = Input.mousePosition;
        }

        // Dipanggil setelah semua Update selesai: gambar diperbarui sesuai data terbaru.
        void LateUpdate()
        {
            SyncVisuals();
            UpdateCueVisual();
            UpdateAimVisuals();
        }

        // Menjalankan fisika dengan langkah tetap 1/600 detik, berapa pun frame rate-nya.
        void RunPhysics()
        {
            acc += Mathf.Min(Time.deltaTime, 0.05f);
            int guard = 0;
            while (acc >= Cfg.Step && guard < 60)
            {
                anyMoving = phys.Step(Cfg.Step);
                acc -= Cfg.Step;
                guard++;
            }
            if (guard >= 60) acc = 0f;
        }

        // Demo di menu: tiap beberapa detik bola putih memecah segitiga, lalu disusun ulang.
        void UpdateDemo()
        {
            demoT += Time.deltaTime;
            if (!demoRunning)
            {
                if (demoT > 2.2f)
                {
                    demoRunning = true;
                    demoT = 0f;
                    Vector2 dir = (new Vector2(Cfg.FootX, 0f) - cue.pos).normalized;
                    dir = Cfg.Dir(Cfg.AngleOf(dir) + Random.Range(-1.5f, 1.5f));
                    PoolPhysics.Strike(cue, dir, Random.Range(22f, 30f), 0f, 0.1f);
                    anyMoving = true;
                    acc = 0f;
                    PlayClip(clipCue, 0.8f);
                }
            }
            else
            {
                RunPhysics();
                if (!anyMoving && dropping == 0 && demoT > 2.5f) { RackBalls(); demoT = 0f; demoRunning = false; }
                if (demoT > 14f) { RackBalls(); demoT = 0f; demoRunning = false; }
            }
        }

        // Menaruh bola putih: bola mengikuti mouse, klik untuk menaruh (hanya jika tidak menimpa bola lain).
        void HandlePlacing()
        {
            Vector3 mp = Input.mousePosition;
            bool ui = OverUI(mp);
            Vector2 pos = cue.pos;
            if (!ui) pos = MouseWorld();
            float xMax = kitchenOnly ? Cfg.HeadX : Cfg.L * 0.5f - Cfg.R - 0.02f;     // area break: hanya di kiri head string
            pos.x = Mathf.Clamp(pos.x, -Cfg.L * 0.5f + Cfg.R + 0.02f, xMax);
            pos.y = Mathf.Clamp(pos.y, -Cfg.W * 0.5f + Cfg.R + 0.02f, Cfg.W * 0.5f - Cfg.R - 0.02f);
            cue.pos = pos;
            placeValid = true;
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b == cue || b.pocketed) continue;
                if ((b.pos - pos).sqrMagnitude < (2.05f * Cfg.R) * (2.05f * Cfg.R)) { placeValid = false; break; }
            }
            if (Input.GetMouseButtonDown(0) && !ui && placeValid)
            {
                ballInHand = false;
                state = GState.Aiming;
                OnAimStart();
            }
        }

        // MEMBIDIK: mouse menentukan arah; tahan klik kiri lalu tarik ke belakang untuk kekuatan; lepas untuk menembak.
        void HandleAiming()
        {
            Vector3 mp = Input.mousePosition;
            bool ui = OverUI(mp);
            Vector2 mw = MouseWorld();

            if (!pulling)
            {
                // arah bidik mengikuti kursor (hanya jika mouse bergerak)
                if (!ui && (mp - prevMouse).sqrMagnitude > 0.25f)
                {
                    Vector2 d = mw - cue.pos;
                    if (d.sqrMagnitude > 0.01f) aimAngle = Cfg.AngleOf(d);
                }
                // keyboard: A/D bidik halus, W/S kekuatan, Space tembak
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                float rs = shift ? 4f : 36f;
                if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) aimAngle += rs * Time.deltaTime;
                if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) aimAngle -= rs * Time.deltaTime;
                float ps = shift ? 0.2f : 0.5f;
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) power = Mathf.Clamp01(power + ps * Time.deltaTime);
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) power = Mathf.Clamp01(power - ps * Time.deltaTime);
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) TryShoot();
                // klik kiri: memilih kantong (fase bola 8) atau mulai menarik tongkat
                if (Input.GetMouseButtonDown(0) && !ui)
                {
                    if (EightPhase(0) && calledPocket < 0 && TryPickPocket(mw)) { }
                    else
                    {
                        pulling = true;
                        pullStart = mw;
                        pullDir = Cfg.Dir(aimAngle);     // arah dikunci selama menarik
                        power = 0f;
                    }
                }
            }
            else
            {
                // kekuatan = seberapa jauh mouse digeser menjauhi arah bidik
                float dist = Vector2.Dot(mw - pullStart, -pullDir);
                power = Mathf.Clamp01(dist / 1.6f);
                if (Input.GetMouseButtonDown(1)) { pulling = false; power = 0.3f; }   // klik kanan = batal
                else if (Input.GetMouseButtonUp(0))
                {
                    pulling = false;
                    if (power > 0.04f) TryShoot();
                    else power = 0.3f;
                }
            }
            // posisi tongkat menyusul kekuatan dengan halus
            float target = 0.08f + power * 1.0f;
            cuePull = Mathf.Lerp(cuePull, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

        // Memilih kantong (untuk bola 8) dengan mengklik dekat kantong.
        bool TryPickPocket(Vector2 mw)
        {
            float best = 0.9f;
            int bi = -1;
            for (int k = 0; k < 6; k++)
            {
                float d = (phys.pocketPos[k] - mw).magnitude;
                if (d < best) { best = d; bi = k; }
            }
            if (bi < 0) return false;
            calledPocket = bi;
            Toast("Kantong untuk bola 8 dipilih", 1.5f, false);
            return true;
        }

        // ============================================================================
        // [Bagian 9]  TAMPILAN (menyalin data ke objek di scene)
        // ============================================================================
        // Memindahkan objek bola ke posisi data, memutar angka (kirim sumbu ke shader), animasi jatuh ke kantong.
        void SyncVisuals()
        {
            bool running = (state == GState.BallsMoving) || (state == GState.Menu && demoRunning);
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b.pocketed)
                {
                    if (b.dropT >= 0f)      // animasi: bola mengecil & bergerak ke tengah kantong
                    {
                        b.dropT += Time.deltaTime;
                        float k = Mathf.Clamp01(b.dropT / 0.3f);
                        Vector2 pp = Vector2.Lerp(b.dropFrom, b.dropTo, k * k);
                        b.tr.position = new Vector3(pp.x, pp.y, 0f);
                        b.tr.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
                        b.shadowSr.color = new Color(0f, 0f, 0f, 0.42f * (1f - k));
                        b.shadowTr.position = new Vector3(pp.x + 0.045f, pp.y - 0.06f, 0f);
                        PushAxes(b);
                        if (k >= 1f)        // selesai: sembunyikan bola
                        {
                            b.root.SetActive(false);
                            b.shadowTr.gameObject.SetActive(false);
                            b.shadowSr.color = new Color(0f, 0f, 0f, 0.42f);
                            b.dropT = -1f;
                            dropping = Mathf.Max(0, dropping - 1);
                        }
                    }
                    continue;
                }
                // Posisi diperhalus: ditambah kecepatan x sisa waktu fisika (interpolasi) agar mulus di semua refresh rate
                Vector2 p = b.pos;
                if (running && b.Moving) p += b.vel * acc;
                b.tr.position = new Vector3(p.x, p.y, 0f);
                b.shadowTr.position = new Vector3(p.x + 0.045f, p.y - 0.06f, 0f);
                PushAxes(b);
            }
        }

        // Mengirim orientasi bola ke shader (angka & strip ikut berputar).
        static void PushAxes(Ball b)
        {
            if (b.mat == null) return;
            b.mat.SetVector("_AxX", new Vector4(b.ex.x, b.ex.y, b.ex.z, 0f));
            b.mat.SetVector("_AxY", new Vector4(b.ey.x, b.ey.y, b.ey.z, 0f));
            b.mat.SetVector("_AxZ", new Vector4(b.ez.x, b.ez.y, b.ez.z, 0f));
        }

        // Tongkat: muncul hanya saat membidik/menembak; ujungnya menempel di belakang bola putih.
        void UpdateCueVisual()
        {
            bool show = (state == GState.Aiming || state == GState.AIAiming || state == GState.Shooting) && !cue.pocketed;
            if (cueRoot.gameObject.activeSelf != show)
            {
                cueRoot.gameObject.SetActive(show);
                cueShadowRoot.gameObject.SetActive(show);
            }
            if (!show) return;
            Vector2 dir = Cfg.Dir(aimAngle);
            Vector2 tip = cue.pos - dir * (Cfg.R + 0.02f + Mathf.Max(cuePull, -0.02f));
            float ang = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg;     // tongkat memanjang ke belakang arah bidik
            Quaternion rot = Quaternion.Euler(0f, 0f, ang);
            cueRoot.SetPositionAndRotation(new Vector3(tip.x, tip.y, -1f), rot);
            cueShadowRoot.SetPositionAndRotation(new Vector3(tip.x + 0.07f, tip.y - 0.09f, -0.5f), rot);
        }

        static void SetLineColor(LineRenderer lr, Color c)
        {
            lr.startColor = c;
            lr.endColor = c;
        }

        // Menggambar lingkaran dengan LineRenderer.
        static void SetCircle(LineRenderer lr, Vector2 center, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, 0f));
            }
        }

        void HideAimVisuals()
        {
            aimLine.enabled = false;
            objLine.enabled = false;
            cueLine.enabled = false;
            ghostRing.enabled = false;
            calledRing.enabled = false;
            headLine.enabled = false;
            for (int i = 0; i < 6; i++) pocketRings[i].enabled = false;
        }

        // GARIS BIDIK: dari bola putih ke "ghost ball" (tempat bola putih menyentuh bola/dinding pertama),
        // lalu arah bola target (kuning) dan arah bola putih setelah tumbukan/pantulan (abu-abu).
        void UpdateAimVisuals()
        {
            // lingkaran pilihan kantong saat fase bola 8
            bool human8 = state == GState.Aiming && EightPhase(0);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int k = 0; k < 6; k++)
            {
                pocketRings[k].enabled = human8;
                if (!human8) continue;
                SetCircle(pocketRings[k], phys.pocketPos[k], k < 4 ? 0.5f : 0.42f);
                SetLineColor(pocketRings[k], k == calledPocket ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(0.4f, 0.95f, 1f, 0.35f + 0.3f * pulse));
            }
            // kantong yang dipanggil komputer
            bool showCalledAI = state == GState.AIAiming && calledPocket >= 0;
            calledRing.enabled = showCalledAI;
            if (showCalledAI)
            {
                SetCircle(calledRing, phys.pocketPos[calledPocket], 0.5f);
                SetLineColor(calledRing, new Color(1f, 0.85f, 0.1f, 1f));
            }

            headLine.enabled = state == GState.PlacingCue && kitchenOnly;

            // penanda saat menaruh bola putih (hijau = boleh, merah = menimpa bola)
            if (state == GState.PlacingCue)
            {
                ghostRing.enabled = true;
                SetCircle(ghostRing, cue.pos, Cfg.R * 1.35f);
                SetLineColor(ghostRing, placeValid ? new Color(0.35f, 1f, 0.45f, 0.95f) : new Color(1f, 0.3f, 0.3f, 0.95f));
                aimLine.enabled = false; objLine.enabled = false; cueLine.enabled = false;
                return;
            }
            if (state != GState.Aiming)
            {
                aimLine.enabled = false; objLine.enabled = false; cueLine.enabled = false; ghostRing.enabled = false;
                return;
            }

            // tembakkan "sinar" dari bola putih (PoolPhysics.Sweep)
            Vector2 c = cue.pos;
            Vector2 dir = Cfg.Dir(aimAngle);
            float t; Ball hb; Vector2 nrm;
            bool got = phys.Sweep(c, dir, cue, out t, out hb, out nrm);
            if (!got) t = 12f;
            Vector2 ghost = c + dir * t;

            aimLine.enabled = true;
            aimLine.SetPosition(0, new Vector3(c.x, c.y, -0.2f));
            aimLine.SetPosition(1, new Vector3(ghost.x, ghost.y, -0.2f));
            aimLine.startColor = new Color(1f, 1f, 1f, 0.95f);
            aimLine.endColor = new Color(1f, 1f, 1f, 0.55f);
            ghostRing.enabled = got;
            if (got)
            {
                SetCircle(ghostRing, ghost, Cfg.R);
                SetLineColor(ghostRing, new Color(1f, 1f, 1f, 0.9f));
            }
            objLine.enabled = false;
            cueLine.enabled = false;
            if (got && hb != null)      // mengenai bola: tampilkan arah bola target & arah bola putih
            {
                Vector2 n = (hb.pos - ghost).normalized;
                objLine.enabled = true;
                objLine.SetPosition(0, new Vector3(hb.pos.x, hb.pos.y, -0.2f));
                objLine.SetPosition(1, new Vector3(hb.pos.x + n.x * 1.1f, hb.pos.y + n.y * 1.1f, -0.2f));
                objLine.startColor = new Color(1f, 0.9f, 0.3f, 0.95f);
                objLine.endColor = new Color(1f, 0.9f, 0.3f, 0.05f);
                Vector2 tdir = dir - Vector2.Dot(dir, n) * n;
                if (tdir.magnitude > 0.08f)
                {
                    Vector2 e2 = ghost + tdir.normalized * Mathf.Min(0.9f, tdir.magnitude * 1.2f);
                    cueLine.enabled = true;
                    cueLine.SetPosition(0, new Vector3(ghost.x, ghost.y, -0.2f));
                    cueLine.SetPosition(1, new Vector3(e2.x, e2.y, -0.2f));
                    cueLine.startColor = new Color(0.9f, 0.9f, 0.9f, 0.8f);
                    cueLine.endColor = new Color(0.9f, 0.9f, 0.9f, 0.05f);
                }
            }
            else if (got)               // mengenai dinding: tampilkan arah pantulan
            {
                Vector2 rd = Vector2.Reflect(dir, nrm);
                cueLine.enabled = true;
                cueLine.SetPosition(0, new Vector3(ghost.x, ghost.y, -0.2f));
                cueLine.SetPosition(1, new Vector3(ghost.x + rd.x * 1.2f, ghost.y + rd.y * 1.2f, -0.2f));
                cueLine.startColor = new Color(0.9f, 0.9f, 0.9f, 0.7f);
                cueLine.endColor = new Color(0.9f, 0.9f, 0.9f, 0.05f);
            }
        }
    }
}
