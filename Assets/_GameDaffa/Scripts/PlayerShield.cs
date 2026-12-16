using System.Collections;
using UnityEngine;

// Script untuk mengatur perlindungan (Magic Shield) pada Player
// beserta efek visualnya.
public class PlayerShield : MonoBehaviour
{
    [Header("Shield Settings")]
    public float shieldDuration = 5f; // Durasi Magic Shield (detik).

    [Header("Visual Effect")]
    public GameObject shieldEffectPrefab;             // Prefab efek visual perisai.
    public Vector3 shieldEffectOffset = Vector3.zero; // Posisi efek relatif terhadap Player.
    public float shieldEffectScale = 1.5f;            // Ukuran efek perisai.

    // Status perlindungan Player.
    // Bisa dibaca script lain, tetapi hanya bisa diubah dari script ini.
    public bool IsProtected { get; private set; }

    private Coroutine shieldCoroutine;     // Menyimpan timer perisai yang berjalan.
    private GameObject activeShieldEffect; // Menyimpan objek efek yang sedang aktif.

    // Aktivasi Magic Shield menggunakan durasi dari Inspector.
    public void ActivateShield()
    {
        ActivateProtection(shieldDuration, true);
    }

    // Aktivasi perlindungan dengan durasi tertentu.
    // Parameter playSound menentukan apakah suara Magic Shield diputar.
    public void ActivateProtection(float duration, bool playSound = false)
    {
        // Hentikan timer lama agar durasi dihitung ulang dari awal.
        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
            shieldCoroutine = null;
        }

        shieldCoroutine = StartCoroutine(ShieldRoutine(duration, playSound));
    }

    // Coroutine: mengaktifkan perisai, menunggu, lalu mematikannya.
    private IEnumerator ShieldRoutine(float duration, bool playSound)
    {
        IsProtected = true;

        Debug.Log("MAGIC SHIELD AKTIF! PLAYER TERLINDUNGI.");

        // Putar suara Magic Shield jika diminta.
        if (playSound && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMagicShieldSound();
        }

        // Tampilkan efek visual perisai.
        if (shieldEffectPrefab != null)
        {
            // Hapus efek lama agar tidak bertumpuk.
            if (activeShieldEffect != null)
            {
                Destroy(activeShieldEffect);
            }

            // Buat efek sebagai child Player agar ikut bergerak.
            activeShieldEffect = Instantiate(
                shieldEffectPrefab,
                transform.position + shieldEffectOffset,
                Quaternion.identity,
                transform
            );

            // Atur posisi dan ukuran efek relatif terhadap Player.
            activeShieldEffect.transform.localPosition = shieldEffectOffset;
            activeShieldEffect.transform.localScale =
                Vector3.one * shieldEffectScale;
        }

        // Tunggu selama durasi perlindungan.
        yield return new WaitForSeconds(duration);

        // Akhiri perlindungan.
        IsProtected = false;

        if (activeShieldEffect != null)
        {
            Destroy(activeShieldEffect);
            activeShieldEffect = null;
        }

        shieldCoroutine = null;

        Debug.Log("MAGIC SHIELD BERAKHIR! PLAYER TIDAK TERLINDUNGI.");
    }

    // Dipanggil saat script atau objek dinonaktifkan.
    // Membersihkan status, timer, dan efek perisai.
    private void OnDisable()
    {
        IsProtected = false;

        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
            shieldCoroutine = null;
        }

        if (activeShieldEffect != null)
        {
            Destroy(activeShieldEffect);
            activeShieldEffect = null;
        }
    }
}