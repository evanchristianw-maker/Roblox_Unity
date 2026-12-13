using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Billiard2D
{
    /// <summary>
    /// 8 Ball Pool 2D. Taruh komponen ini pada 1 GameObject kosong (scene Billiard2D.unity sudah berisi ini).
    /// Semua objek dibuat lewat kode. Untuk digabung ke game hub: berlangganan PoolGame2D.ExitRequested.
    /// </summary>
    [ExecuteAlways]
    public partial class PoolGame2D : MonoBehaviour
    {
        public static PoolGame2D Instance;
        public static event System.Action ExitRequested;
        public static bool HasExitListeners { get { return ExitRequested != null; } }

        public Difficulty difficulty = Difficulty.Normal;

        PoolPhysics phys;
        readonly List<Ball> balls = new List<Ball>();
        Ball cue;
        Camera cam;
        AudioSource sfx;
        AudioClip clipBall, clipCushion, clipPocket, clipCue;
        Transform ballRoot;
        Shader ballShader;
        bool useShader;
        Sprite shadowSprite;
        readonly Dictionary<int, Texture2D> ballTex = new Dictionary<int, Texture2D>();
        readonly Dictionary<int, Sprite> bakedSprites = new Dictionary<int, Sprite>();
        SpriteRenderer cueSr, cueShadowSr;
        LineRenderer aimLine, objLine, cueLine, ghostRing, headLine, calledRing;
        readonly LineRenderer[] pocketRings = new LineRenderer[6];
        Material lineMat;
        Vector2 tableSize;

        float acc;
        bool anyMoving;

        GState state = GState.Menu;
        bool paused;
        int current;
        readonly int[] group = { -1, -1 };
        bool breakShot = true;
        bool ballInHand, kitchenOnly, placeValid = true;
        int winner = -1;
        string endReason = "";
        int dropping;

        float aimAngle;
        float power = 0.5f;
        Vector2 spin, spinUsed;
        bool pulling;
        Vector2 pullStart, pullDir;
        int calledPocket = -1;
        float cuePull = 0.1f;

        readonly List<Ball> pocketedThisShot = new List<Ball>();
        Ball firstHit;
        bool railAfterContact;
        int ownRemainingAtStart;
        float shotTimer, stillTime;

        Vector3 prevMouse;
        string toast = "";
        float toastTime;
        bool toastWarn;

        float demoT;
        bool demoRunning;

        // ------------------------------------------------------------ setup
        bool built;

        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        void OnEnable()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                return;
            }
            Instance = this;
            Setup();
        }

        void OnDisable()
        {
            if (!Application.isPlaying)
            {
                Teardown();
                if (Instance == this) Instance = null;
            }
        }

        void OnDestroy()
        {
            if (Application.isPlaying) Time.timeScale = 1f;
            if (Instance == this) Instance = null;
        }

        void Teardown()
        {
            StopAllCoroutines();
            for (int i = transform.childCount - 1; i >= 0; i--) Kill(transform.GetChild(i).gameObject);
            balls.Clear();
            foreach (KeyValuePair<int, Texture2D> kv in ballTex) Kill(kv.Value);
            foreach (KeyValuePair<int, Sprite> kv in bakedSprites) { if (kv.Value != null) { Kill(kv.Value.texture); Kill(kv.Value); } }
            ballTex.Clear();
            bakedSprites.Clear();
            built = false;
        }

        // Dipakai di Play maupun di mode edit (preview di Scene/Game view, tidak ikut tersimpan di scene).
        void Setup()
        {
            Teardown();
            if (Application.isPlaying)
            {
                Application.runInBackground = true;
                QualitySettings.vSyncCount = 1;
                QualitySettings.antiAliasing = 4;
            }
            BuildWorld();
            GoToMenu();
            FitCamera();
            built = true;
            if (!Application.isPlaying)
            {
                SyncVisuals();
                MarkDontSave();
            }
        }

        void MarkDontSave()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (t != transform) t.gameObject.hideFlags = HideFlags.DontSave;
        }

        void BuildWorld()
        {
            GameObject camGO = new GameObject("Billiard2D_Camera");
            camGO.transform.SetParent(transform, false);
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            camGO.tag = "MainCamera";
            cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.045f, 0.05f, 0.07f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            if (FindObjectOfType<AudioListener>() == null) camGO.AddComponent<AudioListener>();

            Sprite tableSprite = Art.TableSprite(out tableSize);
            GameObject tgo = new GameObject("Table");
            tgo.transform.SetParent(transform, false);
            tgo.transform.position = new Vector3(0f, 0f, 5f);
            SpriteRenderer tsr = tgo.AddComponent<SpriteRenderer>();
            tsr.sprite = tableSprite;
            tsr.sortingOrder = 0;

            shadowSprite = Art.ShadowSprite(2f * Cfg.R * 2.1f);
            ballShader = Resources.Load<Shader>("Billiard2D/BallSphere");
            useShader = ballShader != null && ballShader.isSupported;

            if (Application.isPlaying)
            {
                GameObject ag = new GameObject("Audio");
                ag.transform.SetParent(transform, false);
                sfx = ag.AddComponent<AudioSource>();
                sfx.playOnAwake = false;
                sfx.spatialBlend = 0f;
                clipBall = SoundFactory.BallHit();
                clipCushion = SoundFactory.Cushion();
                clipPocket = SoundFactory.Pocket();
                clipCue = SoundFactory.CueHit();
            }
            else sfx = null;

            lineMat = new Material(Shader.Find("Sprites/Default"));
            aimLine = MakeLine("AimLine", 0.014f, 2, false, 30);
            objLine = MakeLine("ObjLine", 0.012f, 2, false, 30);
            cueLine = MakeLine("CueLine", 0.010f, 2, false, 30);
            ghostRing = MakeLine("GhostRing", 0.012f, 48, true, 31);
            headLine = MakeLine("HeadLine", 0.02f, 2, false, 5);
            calledRing = MakeLine("CalledRing", 0.03f, 48, true, 32);
            for (int i = 0; i < 6; i++) pocketRings[i] = MakeLine("PocketRing" + i, 0.02f, 48, true, 32);
            headLine.SetPosition(0, new Vector3(Cfg.HeadX, -Cfg.W * 0.5f, 0f));
            headLine.SetPosition(1, new Vector3(Cfg.HeadX, Cfg.W * 0.5f, 0f));
            SetLineColor(headLine, new Color(1f, 1f, 1f, 0.35f));

            Sprite cueSprite = Art.CueSprite(4.6f);
            GameObject cg = new GameObject("Cue");
            cg.transform.SetParent(transform, false);
            cueSr = cg.AddComponent<SpriteRenderer>();
            cueSr.sprite = cueSprite;
            cueSr.sortingOrder = 40;
            GameObject cs = new GameObject("CueShadow");
            cs.transform.SetParent(transform, false);
            cueShadowSr = cs.AddComponent<SpriteRenderer>();
            cueShadowSr.sprite = cueSprite;
            cueShadowSr.color = new Color(0f, 0f, 0f, 0.28f);
            cueShadowSr.sortingOrder = 38;
            cueSr.enabled = false;
            cueShadowSr.enabled = false;

            GameObject br = new GameObject("Balls");
            br.transform.SetParent(transform, false);
            ballRoot = br.transform;

            phys = new PoolPhysics(balls);
            phys.BallHit = OnBallBall;
            phys.CushionHit = OnCushion;
            phys.Pocketed = OnPocket;
        }

        LineRenderer MakeLine(string name, float width, int pts, bool loop, int order)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(transform, false);
            LineRenderer lr = g.AddComponent<LineRenderer>();
            lr.sharedMaterial = lineMat;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.positionCount = pts;
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.numCapVertices = 6;
            lr.numCornerVertices = 4;
            lr.sortingOrder = order;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;
            SetLineColor(lr, Color.white);
            return lr;
        }

        static void SetLineColor(LineRenderer lr, Color c)
        {
            lr.startColor = c;
            lr.endColor = c;
        }

        static void SetCircle(LineRenderer lr, Vector2 center, float radius)
        {
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = (i / (float)n) * Mathf.PI * 2f;
                lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, 0f));
            }
        }

        // ------------------------------------------------------------ bola
        Texture2D GetBallTex(int n)
        {
            Texture2D t;
            if (!ballTex.TryGetValue(n, out t)) { t = Art.BallTexture(n, 768); ballTex[n] = t; }
            return t;
        }

        Sprite GetBaked(int n)
        {
            Sprite s;
            if (!bakedSprites.TryGetValue(n, out s)) { s = Art.BallBaked(n, 128); bakedSprites[n] = s; }
            return s;
        }

        Ball MakeBall(int n, Vector2 pos)
        {
            Ball b = new Ball();
            b.number = n;
            b.pos = pos;
            b.InitOrientation();

            GameObject root = new GameObject(n == 0 ? "CueBall" : "Ball_" + n);
            root.transform.SetParent(ballRoot, false);
            b.root = root;
            b.tr = root.transform;

            if (useShader)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Sphere";
                q.transform.SetParent(root.transform, false);
                q.transform.localScale = Vector3.one * (2f * Cfg.R * 1.06f);
                MeshRenderer mr = q.GetComponent<MeshRenderer>();
                Material m = new Material(ballShader);
                m.mainTexture = GetBallTex(n);
                m.SetFloat("_TexSize", 768f);
                mr.sharedMaterial = m;
                mr.sortingOrder = 20;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                b.rend = mr;
                b.mat = m;
            }
            else
            {
                GameObject sg = new GameObject("Sprite");
                sg.transform.SetParent(root.transform, false);
                SpriteRenderer sr = sg.AddComponent<SpriteRenderer>();
                sr.sprite = GetBaked(n);
                sr.sortingOrder = 20;
                b.spriteRend = sr;
            }

            GameObject sh = new GameObject("Shadow_" + n);
            sh.transform.SetParent(ballRoot, false);
            SpriteRenderer ssr = sh.AddComponent<SpriteRenderer>();
            ssr.sprite = shadowSprite;
            ssr.color = new Color(0f, 0f, 0f, 0.42f);
            ssr.sortingOrder = 10;
            b.shadowSr = ssr;
            b.shadowTr = sh.transform;

            balls.Add(b);
            return b;
        }

        void ClearBalls()
        {
            StopAllCoroutines();
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b.mat != null) Kill(b.mat);
                if (b.root != null) Kill(b.root);
                if (b.shadowTr != null) Kill(b.shadowTr.gameObject);
            }
            balls.Clear();
            dropping = 0;
            pocketedThisShot.Clear();
            firstHit = null;
            anyMoving = false;
            acc = 0f;
        }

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
            layout[4] = 8;
            if (Random.value < 0.5f) { layout[10] = cornerA; layout[14] = cornerB; }
            else { layout[10] = cornerB; layout[14] = cornerA; }
            int ri = 0;
            for (int i = 0; i < 15; i++) if (layout[i] == 0) layout[i] = rest[ri++];

            float dx = 2f * Cfg.R * 0.8660254f * 1.002f;
            float dy = 2f * Cfg.R * 1.002f;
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

        List<Ball> ObjectBalls()
        {
            List<Ball> l = new List<Ball>();
            for (int i = 0; i < balls.Count; i++) if (!balls[i].pocketed && !balls[i].IsCue) l.Add(balls[i]);
            return l;
        }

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

        bool IsOwn(int who, Ball b)
        {
            if (group[who] == 0) return b.IsSolid;
            if (group[who] == 1) return b.IsStripe;
            return false;
        }

        bool EightPhase(int who)
        {
            if (group[who] < 0) return false;
            if (RemainingOf(group[who]) != 0) return false;
            Ball e = FindBall(8);
            return e != null && !e.pocketed;
        }

        List<Ball> TargetsFor(int who)
        {
            List<Ball> l = new List<Ball>();
            bool eight = EightPhase(who);
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b.pocketed || b.IsCue) continue;
                if (group[who] < 0) { if (!b.IsEight) l.Add(b); }
                else if (eight) { if (b.IsEight) l.Add(b); }
                else if (IsOwn(who, b)) l.Add(b);
            }
            return l;
        }

        // ------------------------------------------------------------ alur permainan
        public void GoToMenu()
        {
            StopAllCoroutines();
            paused = false;
            if (Application.isPlaying) Time.timeScale = 1f;
            RackBalls();
            state = GState.Menu;
            group[0] = group[1] = -1;
            breakShot = true;
            demoT = 0f;
            demoRunning = false;
            HideAimVisuals();
            cueSr.enabled = false;
            cueShadowSr.enabled = false;
        }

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
            current = 0;
            RackBalls();
            ballInHand = true;
            kitchenOnly = true;
            aimAngle = 0f;
            BeginTurn();
        }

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
            else StartCoroutine(AITurn());
        }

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

        IEnumerator AITurn()
        {
            state = GState.AIThinking;
            yield return new WaitForSeconds(0.9f);
            List<Ball> targets = TargetsFor(1);
            List<Ball> objs = ObjectBalls();
            if (ballInHand)
            {
                ReviveCue();
                cue.pos = PoolAI2D.ChoosePlacement(objs, targets, phys, difficulty, kitchenOnly, breakShot);
                ballInHand = false;
                yield return new WaitForSeconds(0.5f);
            }
            AIShot plan = PoolAI2D.Plan(cue.pos, objs, targets, phys, difficulty, breakShot);
            state = GState.AIAiming;
            calledPocket = plan.calledPocket;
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
            yield return StartCoroutine(DoShot(aimAngle, plan.power, plan.spin));
        }

        public void TryShoot()
        {
            if (state != GState.Aiming || paused) return;
            if (EightPhase(0) && calledPocket < 0)
            {
                Toast("Pilih kantong untuk bola 8 dulu (klik kantong)", 2.5f, true);
                return;
            }
            StartCoroutine(DoShot(aimAngle, power, spin));
        }

        IEnumerator DoShot(float angle, float p, Vector2 sp)
        {
            state = GState.Shooting;
            aimAngle = angle;
            pulling = false;
            float startPull = cuePull;
            float t = 0f;
            const float dur = 0.09f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dur);
                cuePull = Mathf.Lerp(startPull, -0.02f, k * k);
                yield return null;
            }
            pocketedThisShot.Clear();
            firstHit = null;
            railAfterContact = false;
            spinUsed = sp;
            ownRemainingAtStart = group[current] >= 0 ? RemainingOf(group[current]) : -1;
            shotTimer = 0f;
            stillTime = 0f;
            PoolPhysics.Strike(cue, Cfg.Dir(angle), Cfg.PowerToSpeed(p), sp.x, sp.y);
            anyMoving = true;
            acc = 0f;
            PlayClip(clipCue, 0.35f + 0.65f * p);
            state = GState.BallsMoving;
        }

        // ------------------------------------------------------------ event fisika
        void PlayClip(AudioClip c, float vol)
        {
            if (sfx != null && c != null) sfx.PlayOneShot(c, Mathf.Clamp01(vol));
        }

        void OnBallBall(Ball a, Ball b, float rel)
        {
            PlayClip(clipBall, Mathf.Clamp01(rel / 12f) * 0.9f + 0.05f);
            if (state != GState.BallsMoving) return;
            if (firstHit != null) return;
            if (a.IsCue) firstHit = b;
            else if (b.IsCue) firstHit = a;
        }

        void OnCushion(Ball b, float speed)
        {
            PlayClip(clipCushion, Mathf.Clamp01(speed / 9f) * 0.8f + 0.05f);
            if (state == GState.BallsMoving && firstHit != null) railAfterContact = true;
        }

        void OnPocket(Ball b, int pi)
        {
            b.dropT = 0f;
            b.dropFrom = b.pos;
            b.dropTo = phys.pocketPos[pi];
            dropping++;
            PlayClip(clipPocket, 0.9f);
            if (state == GState.BallsMoving && !b.IsCue) pocketedThisShot.Add(b);
        }

        // ------------------------------------------------------------ aturan
        void CheckSettled()
        {
            shotTimer += Time.deltaTime;
            if (!anyMoving && dropping == 0)
            {
                stillTime += Time.deltaTime;
                if (stillTime > 0.45f) EndShot();
            }
            else stillTime = 0f;
            if (shotTimer > 60f)
            {
                for (int i = 0; i < balls.Count; i++) { balls[i].vel = Vector2.zero; balls[i].sliding = false; }
                anyMoving = false;
            }
        }

        void EndShot()
        {
            int me = current, opp = 1 - me;
            string who = me == 0 ? "Kamu" : "Komputer";
            bool wasBreak = breakShot;
            bool scratch = cue.pocketed;
            Ball eight = pocketedThisShot.Find(b => b.IsEight);

            bool foul = false;
            string foulMsg = "";
            if (scratch) { foul = true; foulMsg = "Foul: bola putih masuk kantong"; }
            else if (firstHit == null) { foul = true; foulMsg = "Foul: bola putih tidak mengenai bola apa pun"; }
            else
            {
                bool legal;
                if (group[me] < 0) legal = !firstHit.IsEight;
                else if (ownRemainingAtStart == 0) legal = firstHit.IsEight;
                else legal = IsOwn(me, firstHit);
                if (!legal) { foul = true; foulMsg = "Foul: bola pertama yang dikenai salah"; }
            }
            if (!foul && pocketedThisShot.Count == 0 && !railAfterContact)
            {
                foul = true;
                foulMsg = "Foul: tidak ada bola menyentuh bantalan setelah tumbukan";
            }

            if (eight != null)
            {
                if (wasBreak)
                {
                    Toast("Bola 8 masuk saat break - susun ulang!", 3f, false);
                    RackBalls();
                    ballInHand = true;
                    kitchenOnly = true;
                    BeginTurn();
                    return;
                }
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

            bool keep = false;
            if (!foul)
            {
                if (group[me] < 0)
                {
                    if (wasBreak) keep = pocketedThisShot.Count > 0;
                    else
                    {
                        Ball first = pocketedThisShot.Find(b => !b.IsEight);
                        if (first != null)
                        {
                            group[me] = first.IsSolid ? 0 : 1;
                            group[opp] = 1 - group[me];
                            keep = true;
                            Toast(who + " mendapat bola " + (group[me] == 0 ? "SOLID (1-7)" : "STRIPE (9-15)"), 3f, false);
                        }
                    }
                }
                else keep = pocketedThisShot.Exists(b => IsOwn(me, b));
            }
            breakShot = false;

            if (foul)
            {
                current = opp;
                ballInHand = true;
                kitchenOnly = wasBreak;
                Toast(foulMsg + " - " + (opp == 0 ? "kamu" : "komputer") + " mendapat bola di tangan", 3.5f, true);
            }
            else if (!keep) current = opp;
            BeginTurn();
        }

        void EndGame(int w, string reason)
        {
            winner = w;
            endReason = reason;
            state = GState.GameOver;
            HideAimVisuals();
            cueSr.enabled = false;
            cueShadowSr.enabled = false;
        }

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

        public static void RequestExit()
        {
            if (ExitRequested != null) ExitRequested();
        }

        // ------------------------------------------------------------ update & input
        Vector2 MouseWorld()
        {
            Vector3 m = Input.mousePosition;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(m.x, m.y, -cam.transform.position.z));
            return new Vector2(w.x, w.y);
        }

        void FitCamera()
        {
            float needH = Cfg.W + 2f * (Cfg.Cush + Cfg.Rail) + 1.1f;
            float needW = Cfg.L + 2f * (Cfg.Cush + Cfg.Rail) + 0.6f;
            cam.orthographicSize = Mathf.Max(needH * 0.5f, needW * 0.5f / cam.aspect);
        }

        void Update()
        {
            if (!built || cam == null) return;
            FitCamera();
            if (!Application.isPlaying) return;
            if (toastTime > 0f) toastTime -= Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();

            if (!paused)
            {
                switch (state)
                {
                    case GState.Menu: UpdateDemo(); break;
                    case GState.PlacingCue: HandlePlacing(); break;
                    case GState.Aiming: HandleAiming(); break;
                    case GState.BallsMoving: RunPhysics(); CheckSettled(); break;
                }
            }
            prevMouse = Input.mousePosition;
        }

        void LateUpdate()
        {
            if (!built || !Application.isPlaying) return;
            SyncVisuals();
            UpdateCueVisual();
            UpdateAimVisuals();
        }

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

        void HandlePlacing()
        {
            Vector3 mp = Input.mousePosition;
            bool ui = OverUI(mp);
            Vector2 pos = cue.pos;
            if (!ui) pos = MouseWorld();
            float xMax = kitchenOnly ? Cfg.HeadX : Cfg.L * 0.5f - Cfg.R - 0.02f;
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

        void HandleAiming()
        {
            Vector3 mp = Input.mousePosition;
            bool ui = OverUI(mp);
            Vector2 mw = MouseWorld();

            if (!pulling)
            {
                if (!ui && (mp - prevMouse).sqrMagnitude > 0.25f)
                {
                    Vector2 d = mw - cue.pos;
                    if (d.sqrMagnitude > 0.01f) aimAngle = Cfg.AngleOf(d);
                }
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                float rs = shift ? 4f : 36f;
                if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) aimAngle += rs * Time.deltaTime;
                if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) aimAngle -= rs * Time.deltaTime;
                float ps = shift ? 0.2f : 0.5f;
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) power = Mathf.Clamp01(power + ps * Time.deltaTime);
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) power = Mathf.Clamp01(power - ps * Time.deltaTime);
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) TryShoot();
                if (Input.GetMouseButtonDown(0) && !ui)
                {
                    if (EightPhase(0) && calledPocket < 0 && TryPickPocket(mw)) { }
                    else
                    {
                        pulling = true;
                        pullStart = mw;
                        pullDir = Cfg.Dir(aimAngle);
                        power = 0f;
                    }
                }
            }
            else
            {
                float dist = Vector2.Dot(mw - pullStart, -pullDir);
                power = Mathf.Clamp01(dist / 1.6f);
                if (Input.GetMouseButtonDown(1)) { pulling = false; power = 0.3f; }
                else if (Input.GetMouseButtonUp(0))
                {
                    pulling = false;
                    if (power > 0.04f) TryShoot();
                    else power = 0.3f;
                }
            }
            float target = 0.08f + power * 1.0f;
            cuePull = Mathf.Lerp(cuePull, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
        }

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

        // ------------------------------------------------------------ visual
        void SyncVisuals()
        {
            bool running = (state == GState.BallsMoving) || (state == GState.Menu && demoRunning);
            for (int i = 0; i < balls.Count; i++)
            {
                Ball b = balls[i];
                if (b.pocketed)
                {
                    if (b.dropT >= 0f)
                    {
                        b.dropT += Time.deltaTime;
                        float k = Mathf.Clamp01(b.dropT / 0.3f);
                        Vector2 pp = Vector2.Lerp(b.dropFrom, b.dropTo, k * k);
                        b.tr.position = new Vector3(pp.x, pp.y, 0f);
                        b.tr.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, k);
                        b.shadowSr.color = new Color(0f, 0f, 0f, 0.42f * (1f - k));
                        b.shadowTr.position = new Vector3(pp.x + 0.045f, pp.y - 0.06f, 0f);
                        PushAxes(b);
                        if (k >= 1f)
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
                Vector2 p = b.pos;
                if (running && b.Moving) p += b.vel * acc;
                b.tr.position = new Vector3(p.x, p.y, 0f);
                b.shadowTr.position = new Vector3(p.x + 0.045f, p.y - 0.06f, 0f);
                PushAxes(b);
            }
        }

        static void PushAxes(Ball b)
        {
            if (b.mat == null) return;
            b.mat.SetVector("_AxX", new Vector4(b.ex.x, b.ex.y, b.ex.z, 0f));
            b.mat.SetVector("_AxY", new Vector4(b.ey.x, b.ey.y, b.ey.z, 0f));
            b.mat.SetVector("_AxZ", new Vector4(b.ez.x, b.ez.y, b.ez.z, 0f));
        }

        void UpdateCueVisual()
        {
            bool show = (state == GState.Aiming || state == GState.AIAiming || state == GState.Shooting) && !cue.pocketed;
            cueSr.enabled = show;
            cueShadowSr.enabled = show;
            if (!show) return;
            Vector2 dir = Cfg.Dir(aimAngle);
            Vector2 tip = cue.pos - dir * (Cfg.R + 0.02f + Mathf.Max(cuePull, -0.02f));
            float ang = Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, 0f, ang);
            cueSr.transform.SetPositionAndRotation(new Vector3(tip.x, tip.y, -1f), rot);
            cueShadowSr.transform.SetPositionAndRotation(new Vector3(tip.x + 0.07f, tip.y - 0.09f, -0.5f), rot);
        }

        void HideAimVisuals()
        {
            if (aimLine == null) return;
            aimLine.enabled = false;
            objLine.enabled = false;
            cueLine.enabled = false;
            ghostRing.enabled = false;
            calledRing.enabled = false;
            headLine.enabled = false;
            for (int i = 0; i < 6; i++) pocketRings[i].enabled = false;
        }

        void UpdateAimVisuals()
        {
            bool human8 = state == GState.Aiming && EightPhase(0);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int k = 0; k < 6; k++)
            {
                pocketRings[k].enabled = human8;
                if (!human8) continue;
                SetCircle(pocketRings[k], phys.pocketPos[k], k < 4 ? 0.5f : 0.42f);
                SetLineColor(pocketRings[k], k == calledPocket ? new Color(1f, 0.85f, 0.1f, 1f) : new Color(0.4f, 0.95f, 1f, 0.35f + 0.3f * pulse));
            }
            bool showCalledAI = state == GState.AIAiming && calledPocket >= 0;
            calledRing.enabled = showCalledAI;
            if (showCalledAI)
            {
                SetCircle(calledRing, phys.pocketPos[calledPocket], 0.5f);
                SetLineColor(calledRing, new Color(1f, 0.85f, 0.1f, 1f));
            }

            headLine.enabled = state == GState.PlacingCue && kitchenOnly;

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
            if (got && hb != null)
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
            else if (got)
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
