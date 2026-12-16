using System.Collections;
using UnityEngine;

// Script untuk mengatur gerak Player, efek Speed Boost,
// efek perlambatan (racun), dan batas arena.
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]

    [Tooltip("Kecepatan dasar pergerakan Player.")]
    public float moveSpeed = 5f;


    [Header("Speed Boost Settings")]

    [Tooltip("Pengali kecepatan ketika Speed Boost aktif.")]
    public float speedBoostMultiplier = 1.8f;

    [Tooltip("Durasi Speed Boost dalam detik.")]
    public float speedBoostDuration = 5f;


    [Header("Slow Effect Settings")]

    [Tooltip("Pengali kecepatan ketika Player terkena racun.")]
    public float slowMultiplier = 0.5f;

    [Tooltip("Durasi perlambatan Player dalam detik.")]
    public float slowDuration = 5f;


    [Header("Poison Visual Settings")]

    [Tooltip("Prefab efek racun yang muncul pada Player.")]
    public GameObject stinkEffectPrefab;

    [Tooltip("Posisi efek racun relatif terhadap Player.")]
    public Vector3 stinkEffectOffset = new Vector3(0f, 0.5f, 0f);

    [Tooltip("Durasi tampilan efek racun dalam detik.")]
    public float stinkEffectDuration = 2f;


    [Header("Arena Boundaries")]

    [Tooltip("Batas pergerakan Player ke kiri.")]
    public float minX = -8f;

    [Tooltip("Batas pergerakan Player ke kanan.")]
    public float maxX = 8f;

    [Tooltip("Batas pergerakan Player ke bawah.")]
    public float minY = -4f;

    [Tooltip("Batas pergerakan Player ke atas.")]
    public float maxY = 4f;


    // Komponen untuk mengatur tampilan sprite Player.
    private SpriteRenderer spriteRenderer;

    // Menyimpan kecepatan dasar Player.
    private float originalMoveSpeed;

    // Status efek yang sedang aktif.
    private bool isSpeedBoostActive;
    private bool isSlowed;

    // Coroutine untuk mengatur durasi efek.
    private Coroutine speedBoostCoroutine;
    private Coroutine slowCoroutine;
    private Coroutine stinkEffectCoroutine;

    // Menyimpan objek visual efek racun.
    private GameObject activeStinkEffect;


    // Dipanggil sekali sebelum Update pertama.
    private void Start()
    {
        // Mengambil komponen SpriteRenderer.
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Menyimpan kecepatan awal Player.
        originalMoveSpeed = moveSpeed;

        // Mengatur kecepatan awal.
        UpdateMoveSpeed();
    }


    // Dipanggil setiap frame.
    private void Update()
    {
        // Menghentikan pergerakan jika gameplay belum dimulai.
        if (!GameplayManager.IsGameplayStarted ||
            Time.timeScale == 0f)
        {
            return;
        }

        // Mengambil input pergerakan keyboard.
        // Nilainya -1, 0, atau 1 (tombol panah atau WASD secara default).
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        // Menentukan arah pergerakan.
        // normalized agar gerak diagonal tidak lebih cepat.
        Vector2 movement = new Vector2(
            horizontal,
            vertical
        ).normalized;

        // Menggerakkan Player.
        transform.position += new Vector3(
            movement.x,
            movement.y,
            0f
        ) * moveSpeed * Time.deltaTime;


        // Mengatur arah sprite berdasarkan input.
        // Input horizontal diprioritaskan daripada vertikal.
        if (spriteRenderer != null)
        {
            if (horizontal < 0)
            {
                // Menghadap kiri.
                spriteRenderer.flipX = true;
                transform.rotation = Quaternion.identity;
            }
            else if (horizontal > 0)
            {
                // Menghadap kanan.
                spriteRenderer.flipX = false;
                transform.rotation = Quaternion.identity;
            }
            else if (vertical > 0)
            {
                // Menghadap atas.
                spriteRenderer.flipX = false;
                transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }
            else if (vertical < 0)
            {
                // Menghadap bawah.
                spriteRenderer.flipX = false;
                transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            }
        }


        // Membatasi pergerakan Player di dalam arena.
        Vector3 position = transform.position;

        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);

        transform.position = position;
    }


    // ==================================================
    // SPEED BOOST
    // ==================================================

    // Mengaktifkan peningkatan kecepatan Player.
    public void ActivateSpeedBoost()
    {
        // Menghentikan timer sebelumnya jika masih berjalan.
        if (speedBoostCoroutine != null)
        {
            StopCoroutine(speedBoostCoroutine);
        }

        isSpeedBoostActive = true;

        // Memperbarui kecepatan Player.
        UpdateMoveSpeed();

        Debug.Log("SPEED BOOST AKTIF!");

        // Memulai timer Speed Boost.
        speedBoostCoroutine = StartCoroutine(
            SpeedBoostTimer()
        );
    }


    // Mengatur durasi Speed Boost.
    private IEnumerator SpeedBoostTimer()
    {
        // Menunggu selama durasi Speed Boost.
        yield return new WaitForSeconds(speedBoostDuration);

        // Menonaktifkan Speed Boost setelah durasi selesai.
        isSpeedBoostActive = false;
        speedBoostCoroutine = null;

        // Memperbarui kecepatan Player.
        UpdateMoveSpeed();

        Debug.Log("SPEED BOOST BERAKHIR!");
    }


    // ==================================================
    // SLOW / POISON EFFECT
    // ==================================================

    // Mengaktifkan perlambatan ketika terkena RottenFish.
    public void ActivateSlowEffect()
    {
        // Mengatur ulang timer Slow sebelumnya.
        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
            slowCoroutine = null;
        }

        isSlowed = true;

        // Memperbarui kecepatan Player.
        UpdateMoveSpeed();

        // Menampilkan efek visual racun.
        ShowStinkEffect();

        Debug.Log("PLAYER TERKENA RACUN!");

        // Memulai timer perlambatan.
        slowCoroutine = StartCoroutine(
            SlowEffectTimer()
        );
    }


    // Menampilkan efek racun sebagai child Player.
    private void ShowStinkEffect()
    {
        // Menghentikan timer visual sebelumnya.
        if (stinkEffectCoroutine != null)
        {
            StopCoroutine(stinkEffectCoroutine);
            stinkEffectCoroutine = null;
        }

        // Menghapus efek visual sebelumnya.
        RemoveStinkEffect();

        // Memeriksa apakah prefab sudah dihubungkan.
        if (stinkEffectPrefab == null)
        {
            Debug.LogWarning(
                "Prefab StinkEffect belum dihubungkan pada PlayerMovement!"
            );

            return;
        }

        // Membuat efek racun sebagai child Player.
        activeStinkEffect = Instantiate(
            stinkEffectPrefab,
            transform
        );

        // Mengatur posisi relatif terhadap Player.
        activeStinkEffect.transform.localPosition =
            stinkEffectOffset;

        // Mengatur rotasi efek.
        activeStinkEffect.transform.localRotation =
            Quaternion.identity;


        // Mengatur efek agar tampil di depan Player.
        SpriteRenderer[] effectRenderers =
            activeStinkEffect.GetComponentsInChildren<SpriteRenderer>();

        foreach (SpriteRenderer effectRenderer in effectRenderers)
        {
            if (spriteRenderer != null)
            {
                // Samakan Sorting Layer dengan Player.
                effectRenderer.sortingLayerID =
                    spriteRenderer.sortingLayerID;

                // Urutan lebih tinggi berarti digambar di depan.
                effectRenderer.sortingOrder =
                    spriteRenderer.sortingOrder + 1;
            }
        }


        // Memulai timer tampilan efek visual.
        stinkEffectCoroutine = StartCoroutine(
            RemoveStinkEffectAfterDuration()
        );
    }


    // Menghilangkan efek visual setelah durasi selesai.
    private IEnumerator RemoveStinkEffectAfterDuration()
    {
        yield return new WaitForSeconds(stinkEffectDuration);

        RemoveStinkEffect();

        stinkEffectCoroutine = null;
    }


    // Menghapus objek visual efek racun.
    private void RemoveStinkEffect()
    {
        if (activeStinkEffect != null)
        {
            Destroy(activeStinkEffect);
            activeStinkEffect = null;
        }
    }


    // Mengatur durasi perlambatan Player.
    private IEnumerator SlowEffectTimer()
    {
        // Menunggu selama durasi perlambatan.
        yield return new WaitForSeconds(slowDuration);

        // Menonaktifkan status Slow.
        isSlowed = false;
        slowCoroutine = null;

        // Memperbarui kecepatan Player.
        UpdateMoveSpeed();

        Debug.Log("EFEK RACUN BERAKHIR!");
    }


    // ==================================================
    // CLEAR SLOW EFFECT
    // ==================================================

    // Membersihkan efek racun ketika Player tertangkap Predator.
    public void ClearSlowEffect()
    {
        // Menghentikan timer perlambatan.
        if (slowCoroutine != null)
        {
            StopCoroutine(slowCoroutine);
            slowCoroutine = null;
        }

        // Menghentikan timer efek visual.
        if (stinkEffectCoroutine != null)
        {
            StopCoroutine(stinkEffectCoroutine);
            stinkEffectCoroutine = null;
        }

        // Menonaktifkan status Slow.
        isSlowed = false;

        // Menghapus efek visual racun.
        RemoveStinkEffect();

        // Menghitung ulang kecepatan Player.
        // Speed Boost tetap dipertahankan jika masih aktif.
        UpdateMoveSpeed();

        Debug.Log("EFEK RACUN PLAYER BERHASIL DIBERSIHKAN!");
    }


    // ==================================================
    // MOVEMENT SPEED CALCULATION
    // ==================================================

    // Menghitung kecepatan berdasarkan efek yang aktif.
    private void UpdateMoveSpeed()
    {
        // Pengali awal 1 berarti kecepatan normal.
        float multiplier = 1f;

        // Menerapkan Speed Boost jika aktif.
        if (isSpeedBoostActive)
        {
            multiplier *= speedBoostMultiplier;
        }

        // Menerapkan Slow jika aktif.
        if (isSlowed)
        {
            multiplier *= slowMultiplier;
        }

        // Menghitung kecepatan akhir Player.
        moveSpeed = originalMoveSpeed * multiplier;
    }
}