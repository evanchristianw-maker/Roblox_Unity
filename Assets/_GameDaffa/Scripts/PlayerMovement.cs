using System.Collections;
using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;

    [Header("Speed Boost Settings")]
    public float speedBoostMultiplier = 1.8f;
    public float speedBoostDuration = 5f;

    [Header("Slow Effect Settings")]
    public float slowMultiplier = 0.5f;
    public float slowDuration = 5f;

    [Header("Poison Visual Settings")]
    public GameObject stinkEffectPrefab;
    public Vector3 stinkEffectOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Arena Boundaries")]
    public float minX = -8f;
    public float maxX = 8f;
    public float minY = -4f;
    public float maxY = 4f;

    private SpriteRenderer spriteRenderer;
    private float originalMoveSpeed;

    private bool isSpeedBoostActive;
    private bool isSlowed;

    private Coroutine speedBoostCoroutine;
    private Coroutine slowCoroutine;

    private GameObject activeStinkEffect;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        originalMoveSpeed = moveSpeed;

        UpdateMoveSpeed();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector2 movement = new Vector2(
            horizontal,
            vertical
        ).normalized;

        transform.position += new Vector3(
            movement.x,
            movement.y,
            0f
        ) * moveSpeed * Time.deltaTime;

        if (spriteRenderer != null)
        {
            if (horizontal < 0)
            {
                spriteRenderer.flipX = true;
                transform.rotation = Quaternion.identity;
            }
            else if (horizontal > 0)
            {
                spriteRenderer.flipX = false;
                transform.rotation = Quaternion.identity;
            }
            else if (vertical > 0)
            {
                spriteRenderer.flipX = false;
                transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }
            else if (vertical < 0)
            {
                spriteRenderer.flipX = false;
                transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            }
        }

        Vector3 position = transform.position;

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        transform.position = position;
    }

    // Mengaktifkan Speed Boost.
    public void ActivateSpeedBoost()
    {
        if (speedBoostCoroutine != null)
            StopCoroutine(speedBoostCoroutine);

        isSpeedBoostActive = true;

        UpdateMoveSpeed();

        Debug.Log("SPEED BOOST AKTIF!");

        speedBoostCoroutine = StartCoroutine(
            SpeedBoostTimer()
        );
    }

    // Mengatur durasi Speed Boost.
    private IEnumerator SpeedBoostTimer()
    {
        yield return new WaitForSeconds(speedBoostDuration);

        isSpeedBoostActive = false;
        speedBoostCoroutine = null;

        UpdateMoveSpeed();

        Debug.Log("SPEED BOOST BERAKHIR!");
    }

    // Mengaktifkan efek racun pada Player.
    public void ActivateSlowEffect()
    {
        if (slowCoroutine != null)
            StopCoroutine(slowCoroutine);

        isSlowed = true;

        UpdateMoveSpeed();

        ShowStinkEffect();

        Debug.Log("PLAYER TERKENA RACUN!");

        slowCoroutine = StartCoroutine(
            SlowEffectTimer()
        );
    }

    // Menampilkan efek racun sebagai child Player.
    private void ShowStinkEffect()
    {
        // Jika efek sebelumnya masih ada, hapus terlebih dahulu.
        if (activeStinkEffect != null)
        {
            Destroy(activeStinkEffect);
        }

        if (stinkEffectPrefab == null)
        {
            Debug.LogWarning("Prefab StinkEffect belum dihubungkan!");
            return;
        }

        // Membuat efek racun langsung di dalam objek Player.
        activeStinkEffect = Instantiate(
            stinkEffectPrefab,
            transform
        );

        // Mengatur posisi efek relatif terhadap Player.
        activeStinkEffect.transform.localPosition = stinkEffectOffset;

        // Mengatur rotasi efek.
        activeStinkEffect.transform.localRotation = Quaternion.identity;

        // Memastikan efek tampil di depan Player.
        SpriteRenderer[] effectRenderers =
            activeStinkEffect.GetComponentsInChildren<SpriteRenderer>();

        foreach (SpriteRenderer effectRenderer in effectRenderers)
        {
            effectRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            effectRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
        }
    }

    // Mengatur durasi efek racun.
    private IEnumerator SlowEffectTimer()
    {
        yield return new WaitForSeconds(slowDuration);

        isSlowed = false;
        slowCoroutine = null;

        UpdateMoveSpeed();

        // Menghilangkan efek visual setelah Slow berakhir.
        if (activeStinkEffect != null)
        {
            Destroy(activeStinkEffect);
            activeStinkEffect = null;
        }

        Debug.Log("EFEK RACUN BERAKHIR!");
    }

    // Menghitung kecepatan berdasarkan efek aktif.
    private void UpdateMoveSpeed()
    {
        float multiplier = 1f;

        if (isSpeedBoostActive)
            multiplier *= speedBoostMultiplier;

        if (isSlowed)
            multiplier *= slowMultiplier;

        moveSpeed = originalMoveSpeed * multiplier;
    }
}