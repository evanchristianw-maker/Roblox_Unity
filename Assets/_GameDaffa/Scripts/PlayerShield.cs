using System.Collections;
using UnityEngine;

public class PlayerShield : MonoBehaviour
{
    [Header("Shield Settings")]
    public float shieldDuration = 5f;

    [Header("Visual Effect")]
    public GameObject shieldEffectPrefab;
    public Vector3 shieldEffectOffset = Vector3.zero;
    public float shieldEffectScale = 1.5f;

    public bool IsProtected { get; private set; }

    private Coroutine shieldCoroutine;
    private GameObject activeShieldEffect;

    public void ActivateShield()
    {
        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
        }

        shieldCoroutine = StartCoroutine(ShieldRoutine());
    }

    private IEnumerator ShieldRoutine()
    {
        IsProtected = true;

        Debug.Log("MAGIC SHIELD AKTIF! PLAYER TERLINDUNGI.");

        // Putar suara ketika Magic Shield diaktifkan.
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMagicShieldSound();
        }

        // Tampilkan efek visual perlindungan.
        if (shieldEffectPrefab != null)
        {
            if (activeShieldEffect != null)
            {
                Destroy(activeShieldEffect);
            }

            activeShieldEffect = Instantiate(
                shieldEffectPrefab,
                transform.position + shieldEffectOffset,
                Quaternion.identity,
                transform
            );

            activeShieldEffect.transform.localPosition = shieldEffectOffset;
            activeShieldEffect.transform.localScale =
                Vector3.one * shieldEffectScale;
        }

        yield return new WaitForSeconds(shieldDuration);

        IsProtected = false;

        // Hilangkan efek visual setelah perlindungan berakhir.
        if (activeShieldEffect != null)
        {
            Destroy(activeShieldEffect);
            activeShieldEffect = null;
        }

        shieldCoroutine = null;

        Debug.Log("MAGIC SHIELD BERAKHIR! PLAYER TIDAK TERLINDUNGI.");
    }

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