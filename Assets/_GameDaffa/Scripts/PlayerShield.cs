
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

    // Aktivasi Magic Shield menggunakan durasi dari Inspector.
    public void ActivateShield()
    {
        ActivateProtection(shieldDuration, true);
    }

    // Aktivasi perlindungan dengan durasi tertentu.
    // Parameter playSound menentukan apakah suara Magic Shield diputar.
    public void ActivateProtection(float duration, bool playSound = false)
    {
        if (shieldCoroutine != null)
        {
            StopCoroutine(shieldCoroutine);
            shieldCoroutine = null;
        }

        shieldCoroutine = StartCoroutine(ShieldRoutine(duration, playSound));
    }

    private IEnumerator ShieldRoutine(float duration, bool playSound)
    {
        IsProtected = true;

        Debug.Log("MAGIC SHIELD AKTIF! PLAYER TERLINDUNGI.");

        if (playSound && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMagicShieldSound();
        }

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

        yield return new WaitForSeconds(duration);

        IsProtected = false;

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
