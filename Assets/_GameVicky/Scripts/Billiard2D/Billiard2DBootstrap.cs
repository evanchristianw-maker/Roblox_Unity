using UnityEngine;
using UnityEngine.SceneManagement;

namespace Billiard2D
{
    /// <summary>
    /// Cadangan: menekan Play di scene kosong / SampleScene tetap memunculkan game.
    /// Di scene lain (mis. scene hub) game TIDAK otomatis aktif.
    /// </summary>
    public static class Billiard2DBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (Object.FindObjectOfType<PoolGame2D>() != null) return;
            string n = SceneManager.GetActiveScene().name;
            bool candidate = string.IsNullOrEmpty(n) || n == "SampleScene" || n == "Billiard2D";
            if (!candidate) return;
            foreach (Camera c in Object.FindObjectsOfType<Camera>()) c.gameObject.SetActive(false);
            foreach (Light l in Object.FindObjectsOfType<Light>()) l.gameObject.SetActive(false);
            new GameObject("Billiard2D_Game").AddComponent<PoolGame2D>();
        }
    }
}
