// =====================================================================================
//  Billiard2DBuilder.cs  -  PEMBUAT SCENE OTOMATIS (hanya berjalan di Unity Editor)
// -------------------------------------------------------------------------------------
//  Script ini TIDAK ikut ke game. Tugasnya merakit scene dari aset sekali saja:
//    1. Mengatur pengaturan impor semua gambar (Sprite / Texture) di Assets/Art
//    2. Membuat material (Assets/Materials): 16 material bola + material garis
//    3. Membuat scene Assets/Scenes/Billiard2D.unity berisi objek-objek di Hierarchy:
//         Main Camera
//         Billiard2D_Game (script PoolGame2D)
//           ├─ Table            (gambar meja)
//           ├─ Balls            (Ball_0_Cue, Ball_1 ... Ball_15 + Shadows)
//           ├─ Cue              (tongkat) dan CueShadow
//           ├─ AimLines         (garis bidik)
//           └─ Audio            (AudioSource)
//    4. Mengisi semua kolom Inspector PoolGame2D (kamera, bola, suara, ikon, dst.)
//  Jalan otomatis saat project pertama dibuka, atau manual lewat menu "Billiard 2D".
//  Kalau scene rusak: menu Billiard 2D > Bangun Ulang Scene dari Aset.
// =====================================================================================
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Billiard2D.EditorTools
{
    [InitializeOnLoad]
    public static class Billiard2DBuilder
    {
        const string ScenePath = "Assets/_GameVicky/Scenes/Billiard2D.unity";
        const string ArtDir = "Assets/_GameVicky/Art";
        const string AudioDir = "Assets/_GameVicky/Audio";
        const string MatDir = "Assets/_GameVicky/Materials";

        // ---- jalan otomatis saat Unity selesai memuat script ----
        static Billiard2DBuilder()
        {
            EditorApplication.delayCall += AutoSetup;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == ScenePath) EditorApplication.delayCall += FocusSceneView;
        }

        // Hanya sekali per sesi Unity: bangun scene jika belum ada.
        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("Billiard2D_Setup_Done", false)) return;
            SessionState.SetBool("Billiard2D_Setup_Done", true);

            Scene active = SceneManager.GetActiveScene();
            if (!File.Exists(ScenePath))
            {
                if (active.isDirty && !string.IsNullOrEmpty(active.path)) return;   // jangan menimpa kerja yang belum disimpan
                Build();
            }
            else
            {
                EnsureBuildSettings();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty) EditorSceneManager.OpenScene(ScenePath);
                if (SceneManager.GetActiveScene().path == ScenePath) EditorApplication.delayCall += FocusSceneView;
            }
        }

        // ---- MENU ----
        [MenuItem("Billiard 2D/Bangun Ulang Scene dari Aset")]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        [MenuItem("Billiard 2D/Buka Scene Game")]
        public static void OpenSceneMenu()
        {
            if (!File.Exists(ScenePath)) { BuildMenu(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.delayCall += FocusSceneView;
        }

        // Mengarahkan Scene view ke meja dalam mode 2D.
        [MenuItem("Billiard 2D/Fokus Scene View ke Meja")]
        public static void FocusSceneView()
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            sv.in2DMode = true;
            sv.LookAt(Vector3.zero, Quaternion.identity, 4.6f, true);
            sv.Repaint();
        }

        // ============================================================================
        //  LANGKAH UTAMA
        // ============================================================================
        static void Build()
        {
            AssetDatabase.Refresh();                 // pastikan semua aset sudah terimpor
            ConfigureImports();                      // 1. pengaturan impor gambar
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory("Assets/_GameVicky/Scenes");

            // 2. material
            Material[] ballMats = new Material[16];
            Shader ballShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_GameVicky/Shaders/BallSphere.shader");
            if (ballShader == null) ballShader = Shader.Find("Billiard2D/BallSphere");
            for (int i = 0; i < 16; i++) ballMats[i] = MakeBallMaterial(i, ballShader);
            Material lineMat = MakeMaterial(MatDir + "/Line.mat", Shader.Find("Sprites/Default"));

            // 3. scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildScene(ballMats, lineMat);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorApplication.delayCall += FocusSceneView;
            Debug.Log("[Billiard2D] Scene dibangun dari aset: " + ScenePath + " - tekan Play untuk bermain.");
        }

        // ---- 1. PENGATURAN IMPOR GAMBAR ----
        static void ConfigureImports()
        {
            SetSprite(ArtDir + "/Table/table.png", 150f);
            SetSprite(ArtDir + "/Cue/cue.png", 1024f / 4.6f);                        // tongkat sepanjang 4.6 unit
            SetSprite(ArtDir + "/Balls/shadow.png", 128f / (2f * Cfg.R * 2.1f));     // bayangan = 2.1x diameter bola
            for (int i = 0; i < 16; i++)
            {
                SetTexture(string.Format("{0}/Balls/ball_{1:00}.png", ArtDir, i), true, true);   // tekstur bola: mipmap + ulang horizontal
                SetTexture(string.Format("{0}/Icons/icon_{1:00}.png", ArtDir, i), false, false); // ikon HUD
            }
            SetTexture(ArtDir + "/UI/circle.png", false, false);
        }

        // Gambar sebagai Sprite (meja, tongkat, bayangan).
        static void SetSprite(string path, float ppu)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[Billiard2D] Aset tidak ditemukan: " + path); return; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 4096;
            ti.SaveAndReimport();
        }

        // Gambar sebagai Texture biasa (tekstur bola, ikon, lingkaran).
        static void SetTexture(string path, bool mips, bool repeatU)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogWarning("[Billiard2D] Aset tidak ditemukan: " + path); return; }
            ti.textureType = TextureImporterType.Default;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = mips;
            ti.filterMode = mips ? FilterMode.Trilinear : FilterMode.Bilinear;
            ti.wrapModeU = repeatU ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.wrapModeV = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        // ---- 2. MATERIAL ----
        static Material MakeMaterial(string path, Shader shader)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = shader;
            return m;
        }

        // Material bola: shader BallSphere + tekstur ball_XX.png.
        static Material MakeBallMaterial(int n, Shader shader)
        {
            Material m = MakeMaterial(string.Format("{0}/Ball_{1:00}.mat", MatDir, n), shader);
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(string.Format("{0}/Balls/ball_{1:00}.png", ArtDir, n));
            m.SetFloat("_TexSize", 1024f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---- 3. MERAKIT OBJEK SCENE ----
        static GameObject NewGO(string name, Transform parent)
        {
            GameObject g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent, false);
            return g;
        }

        static SpriteRenderer NewSprite(string name, Transform parent, Sprite sp, int order, Vector3 pos)
        {
            GameObject g = NewGO(name, parent);
            g.transform.localPosition = pos;
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            return sr;
        }

        static LineRenderer NewLine(string name, Transform parent, Material mat, float width, int pts, bool loop, int order)
        {
            GameObject g = NewGO(name, parent);
            LineRenderer lr = g.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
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
            lr.startColor = Color.white;
            lr.endColor = Color.white;
            lr.enabled = false;
            return lr;
        }

        static void BuildScene(Material[] ballMats, Material lineMat)
        {
            // ---- kamera ----
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.045f, 0.05f, 0.07f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camGO.AddComponent<AudioListener>();

            // ---- objek game ----
            GameObject root = new GameObject("Billiard2D_Game");
            PoolGame2D game = root.AddComponent<PoolGame2D>();
            game.cam = cam;

            // ---- meja ----
            Sprite tableSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/Table/table.png");
            NewSprite("Table", root.transform, tableSprite, 0, new Vector3(0f, 0f, 5f));

            // ---- bola + bayangan ----
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/Balls/shadow.png");
            GameObject ballsRoot = NewGO("Balls", root.transform);
            GameObject shadowsRoot = NewGO("Shadows", ballsRoot.transform);
            // Susunan awal (hanya untuk tampilan di Scene view; saat Play disusun ulang secara acak).
            int[] layout = { 1, 10, 2, 3, 8, 11, 12, 4, 13, 5, 6, 14, 7, 15, 9 };
            Vector2[] startPos = new Vector2[16];
            float dx = 2f * Cfg.R * 0.8660254f * 1.002f, dy = 2f * Cfg.R * 1.002f;
            int idx = 0;
            for (int row = 0; row < 5; row++)
                for (int j = 0; j <= row; j++)
                    startPos[layout[idx++]] = new Vector2(Cfg.FootX + row * dx, (j - row * 0.5f) * dy);
            startPos[0] = new Vector2(Cfg.HeadX, 0f);

            game.ballViews = new BallView[16];
            game.ballIcons = new Texture2D[16];
            for (int i = 0; i < 16; i++)
            {
                GameObject b = NewGO(i == 0 ? "Ball_0_Cue" : "Ball_" + i, ballsRoot.transform);
                b.transform.position = new Vector3(startPos[i].x, startPos[i].y, 0f);

                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);   // bidang persegi tempat shader menggambar bola
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Sphere";
                q.transform.SetParent(b.transform, false);
                q.transform.localScale = Vector3.one * (2f * Cfg.R * 1.06f);
                MeshRenderer mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = ballMats[i];
                mr.sortingOrder = 20;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;

                SpriteRenderer ssr = NewSprite("Shadow_" + i, shadowsRoot.transform, shadowSprite, 10,
                    new Vector3(startPos[i].x + 0.045f, startPos[i].y - 0.06f, 0f));
                ssr.color = new Color(0f, 0f, 0f, 0.42f);

                BallView bv = b.AddComponent<BallView>();
                bv.number = i;
                bv.rend = mr;
                bv.shadow = ssr.transform;
                bv.shadowSr = ssr;
                game.ballViews[i] = bv;
                game.ballIcons[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(string.Format("{0}/Icons/icon_{1:00}.png", ArtDir, i));
            }
            game.circleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "/UI/circle.png");

            // ---- tongkat (ujung = titik putar, gambar memanjang ke +X lokal) ----
            Sprite cueSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/Cue/cue.png");
            Vector3 tip = new Vector3(Cfg.HeadX - Cfg.R - 0.12f, 0f, -1f);
            GameObject cueRoot = NewGO("Cue", root.transform);
            cueRoot.transform.SetPositionAndRotation(tip, Quaternion.Euler(0f, 0f, 180f));
            NewSprite("CueSprite", cueRoot.transform, cueSprite, 40, new Vector3(2.3f, 0f, 0f));
            GameObject cueShadow = NewGO("CueShadow", root.transform);
            cueShadow.transform.SetPositionAndRotation(tip + new Vector3(0.07f, -0.09f, 0.5f), Quaternion.Euler(0f, 0f, 180f));
            SpriteRenderer css = NewSprite("CueShadowSprite", cueShadow.transform, cueSprite, 38, new Vector3(2.3f, 0f, 0f));
            css.color = new Color(0f, 0f, 0f, 0.28f);
            game.cueRoot = cueRoot.transform;
            game.cueShadowRoot = cueShadow.transform;

            // ---- garis bidik & penanda ----
            GameObject lines = NewGO("AimLines", root.transform);
            game.aimLine = NewLine("AimLine", lines.transform, lineMat, 0.014f, 2, false, 30);
            game.objLine = NewLine("ObjLine", lines.transform, lineMat, 0.012f, 2, false, 30);
            game.cueLine = NewLine("CueLine", lines.transform, lineMat, 0.010f, 2, false, 30);
            game.ghostRing = NewLine("GhostRing", lines.transform, lineMat, 0.012f, 48, true, 31);
            game.headLine = NewLine("HeadLine", lines.transform, lineMat, 0.02f, 2, false, 5);
            game.headLine.SetPosition(0, new Vector3(Cfg.HeadX, -Cfg.W * 0.5f, 0f));
            game.headLine.SetPosition(1, new Vector3(Cfg.HeadX, Cfg.W * 0.5f, 0f));
            game.headLine.startColor = new Color(1f, 1f, 1f, 0.35f);
            game.headLine.endColor = new Color(1f, 1f, 1f, 0.35f);
            game.calledRing = NewLine("CalledRing", lines.transform, lineMat, 0.03f, 48, true, 32);
            game.pocketRings = new LineRenderer[6];
            for (int i = 0; i < 6; i++) game.pocketRings[i] = NewLine("PocketRing_" + i, lines.transform, lineMat, 0.02f, 48, true, 32);

            // ---- suara ----
            GameObject audio = NewGO("Audio", root.transform);
            AudioSource src = audio.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            game.sfx = src;
            game.clipBall = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/ball_hit.wav");
            game.clipCushion = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/cushion_hit.wav");
            game.clipPocket = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/pocket.wav");
            game.clipCue = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + "/cue_hit.wav");

            EditorUtility.SetDirty(game);
        }

        // Memasukkan scene ke Build Settings agar ikut saat Build.
        static void EnsureBuildSettings()
        {
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.path == ScenePath) return;
            EditorBuildSettingsScene[] old = EditorBuildSettings.scenes;
            EditorBuildSettingsScene[] now = new EditorBuildSettingsScene[old.Length + 1];
            for (int i = 0; i < old.Length; i++) now[i] = old[i];
            now[old.Length] = new EditorBuildSettingsScene(ScenePath, true);
            EditorBuildSettings.scenes = now;
        }
    }
}
#endif
