#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Billiard2D.EditorTools
{
    /// <summary>Membuat scene Assets/Scenes/Billiard2D.unity otomatis saat project pertama kali dibuka.</summary>
    [InitializeOnLoad]
    public static class Billiard2DEditorSetup
    {
        const string ScenePath = "Assets/Scenes/Billiard2D.unity";

        static Billiard2DEditorSetup()
        {
            EditorApplication.delayCall += AutoSetup;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (scene.path == ScenePath) EditorApplication.delayCall += FocusSceneView;
        }

        /// <summary>Mengarahkan Scene view ke meja (mode 2D) supaya preview langsung terlihat.</summary>
        [MenuItem("Billiard 2D/Fokus Scene View ke Meja")]
        public static void FocusSceneView()
        {
            SceneView sv = SceneView.lastActiveSceneView;
            if (sv == null) return;
            sv.in2DMode = true;
            sv.LookAt(Vector3.zero, Quaternion.identity, 4.6f, true);
            sv.Repaint();
        }

        static void AutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("Billiard2D_Setup_Done", false)) return;
            SessionState.SetBool("Billiard2D_Setup_Done", true);
            try { EnsureShadersIncluded(); } catch (System.Exception) { }

            Scene active = SceneManager.GetActiveScene();
            if (!File.Exists(ScenePath))
            {
                if (active.isDirty && !string.IsNullOrEmpty(active.path)) return;
                CreateScene();
            }
            else
            {
                EnsureBuildSettings();
                if (string.IsNullOrEmpty(active.path) && !active.isDirty) EditorSceneManager.OpenScene(ScenePath);
                if (SceneManager.GetActiveScene().path == ScenePath) EditorApplication.delayCall += FocusSceneView;
            }
        }

        [MenuItem("Billiard 2D/Buat Ulang Scene Game")]
        public static void CreateSceneMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateScene();
        }

        [MenuItem("Billiard 2D/Buka Scene Game")]
        public static void OpenSceneMenu()
        {
            if (!File.Exists(ScenePath)) { CreateSceneMenu(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.delayCall += FocusSceneView;
        }

        static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject go = new GameObject("Billiard2D_Game");
            go.AddComponent<PoolGame2D>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureBuildSettings();
            AssetDatabase.Refresh();
            EditorApplication.delayCall += FocusSceneView;
            Debug.Log("[Billiard2D] Scene dibuat: " + ScenePath + " - tekan Play untuk bermain.");
        }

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

        // Pastikan "Sprites/Default" ikut ter-build (garis bidik dibuat lewat kode).
        static void EnsureShadersIncluded()
        {
            GraphicsSettings gs = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            if (gs == null) return;
            SerializedObject so = new SerializedObject(gs);
            SerializedProperty arr = so.FindProperty("m_AlwaysIncludedShaders");
            string[] names = { "Sprites/Default" };
            foreach (string nm in names)
            {
                Shader sh = Shader.Find(nm);
                if (sh == null) continue;
                bool has = false;
                for (int i = 0; i < arr.arraySize; i++)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { has = true; break; }
                if (!has)
                {
                    arr.arraySize++;
                    arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                }
            }
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
