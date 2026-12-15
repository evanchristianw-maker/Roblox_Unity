using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BallSlingshot : MonoBehaviour
{
    private enum ShotState
    {
        Ready,
        InAir,
        Scored,
        MissedFloor
    }

    [Header("Pengaturan Lemparan")]
    public float launchPower = 14f;
    public float maxDragDistance = 3.5f;
    public float minDragDistance = 0.4f;
    public float aimSmoothSpeed = 32f;     // Menghilangkan getaran mouse tanpa terasa delay

    [Header("Aturan Reset State Machine")]
    public float goalResetDelay = 0.4f;    // Jeda 0,4 detik setelah masuk ring
    public float floorResetDelay = 0.7f;   // Jeda 0,7 detik setelah menyentuh lantai
    public float maxAirDuration = 7.0f;    // Pengaman maksimal 7 detik di udara
    public float idleThresholdTime = 1.0f; // Langsung reset jika hampir diam selama 1 detik
    public float idleSpeedLimit = 0.25f;

    [Header("Batas Layar (Local Position)")]
    public float outOfBoundsLeftX = -17.5f;
    public float outOfBoundsRightX = 17.5f;
    public float outOfBoundsBottomY = -5.5f;
    public float floorMaxY = -2.2f;        // Batas ketinggian area lantai agar benturan ring tidak dianggap lantai

    [Header("Garis Prediksi (Dots)")]
    public int dotCount = 32;              // Lebih rapat agar lengkungan terlihat menyambung halus
    public float dotSpacingTime = 0.038f;
    public float dotSize = 0.65f;
    public Color dotColor = new Color(1f, 0.88f, 0.1f, 1f);

    public Action onBallMissed;
    [HideInInspector] public bool canShoot = true;

    private Rigidbody2D rb;
    private Camera mainCam;
    private Vector3 startLocalPos;
    private Vector3 dragStartWorld;
    private Vector2 currentPullVector;
    private Vector2 smoothPullVector;
    private bool isDragging = false;
    private ShotState currentState = ShotState.Ready;
    private float airElapsedTime = 0f;
    private float idleTimer = 0f;
    private float lastBallScoreTime = -2f;
    private Transform[] dots;
    private SpriteRenderer[] dotRenderers;

    public bool IsBallInAir => currentState != ShotState.Ready;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCam = Camera.main;

        // Wajib Interpolate agar gerak bola saat melayang mulus di layar 144Hz
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        startLocalPos = transform.localPosition;
        CreateTrajectoryDots();
    }

    private void Start()
    {
        ResetBall(false);
    }

    private void Update()
    {
        // Tekan R saat bola di udara dianggap meleset agar tidak curang menjaga streak
        if (Input.GetKeyDown(KeyCode.R) && canShoot)
        {
            bool countedMiss = (currentState == ShotState.InAir || currentState == ShotState.MissedFloor);
            ResetBall(countedMiss);
            return;
        }

        // Hanya pantau kondisi keluar layar, diam, atau timeout 4 detik saat masih InAir
        if (currentState == ShotState.InAir)
        {
            airElapsedTime += Time.deltaTime;

            // 1. Keluar batas kiri, kanan, atau bawah layar -> langsung reset (batas atas bebas)
            Vector3 lp = transform.localPosition;
            if (lp.x < outOfBoundsLeftX || lp.x > outOfBoundsRightX || lp.y < outOfBoundsBottomY)
            {
                ResetBall(true);
                return;
            }

            // 2. Bola hampir diam selama 1 detik (setelah jeda awal 0.4 detik dari pelepasan) -> langsung reset
            if (airElapsedTime > 0.4f && rb.velocity.magnitude <= idleSpeedLimit)
            {
                idleTimer += Time.deltaTime;
                if (idleTimer >= idleThresholdTime)
                {
                    ResetBall(true);
                    return;
                }
            }
            else
            {
                idleTimer = 0f;
            }

            // 3. Terlalu lama di udara / nyangkut (4 detik) -> langsung reset
            if (airElapsedTime >= maxAirDuration)
            {
                ResetBall(true);
                return;
            }
        }

        if (currentState != ShotState.Ready || !canShoot) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorld = GetMouseWorldPos();
            if (Vector2.Distance(mouseWorld, transform.position) <= 1.4f)
            {
                isDragging = true;
                dragStartWorld = transform.position;
                currentPullVector = Vector2.zero;
                smoothPullVector = Vector2.zero;
                SetDotsActive(true);
            }
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 mouseWorld = GetMouseWorldPos();
            Vector2 rawPull = (Vector2)(dragStartWorld - mouseWorld);

            if (rawPull.magnitude > maxDragDistance)
                rawPull = rawPull.normalized * maxDragDistance;

            currentPullVector = rawPull;
            smoothPullVector = Vector2.Lerp(smoothPullVector, currentPullVector, 1f - Mathf.Exp(-aimSmoothSpeed * Time.deltaTime));

            transform.position = dragStartWorld - (Vector3)(smoothPullVector * 0.25f);

            // Prediksi dihitung dari titik rilis aktual agar 100% akurat dengan lintasan bola
            Vector2 releaseOrigin = (Vector2)dragStartWorld - (smoothPullVector * 0.25f);
            Vector2 launchVelocity = smoothPullVector * launchPower;
            UpdateTrajectoryDots(releaseOrigin, launchVelocity);
        }

        if (isDragging && Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            SetDotsActive(false);

            if (smoothPullVector.magnitude < minDragDistance)
            {
                transform.localPosition = startLocalPos;
                return;
            }

            Launch(smoothPullVector * launchPower);
        }
    }

    // Deteksi menyentuh lantai (hanya aktif jika masih InAir; diabaikan jika sudah Scored)
    // Deteksi menyentuh lantai (hanya aktif jika masih InAir; diabaikan jika sudah Scored)
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (currentState != ShotState.InAir) return;

        string colName = collision.collider.name.ToLower();
        bool isFloorName = colName.Contains("floor") || colName.Contains("ground");
        bool isBottomSurface = transform.localPosition.y <= floorMaxY && collision.contacts.Length > 0 && collision.contacts[0].normal.y > 0.65f;

        if (isFloorName || isBottomSurface)
        {
            currentState = ShotState.MissedFloor;
            CancelInvoke(nameof(HandleGoalResetComplete));
            CancelInvoke(nameof(HandleFloorResetComplete));
            Invoke(nameof(HandleFloorResetComplete), floorResetDelay);
        }
    }

    // Cadangan deteksi masuk ring langsung dari bola jika trigger ring terlewat 1 frame
    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckRingEntry(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        CheckRingEntry(other);
    }

    private void CheckRingEntry(Collider2D other)
    {
        // Jika sudah Scored atau sudah terlanjur kena lantai (MissedFloor), abaikan
        if (currentState != ShotState.InAir) return;
        if (Time.time - lastBallScoreTime < 1f) return;

        Basket_GoalTrigger trigger = other.GetComponent<Basket_GoalTrigger>();
        if (trigger == null) return;

        // Pastikan bola bergerak turun dan masuk melalui area dalam ring
        if (rb.velocity.y > -0.25f) return;

        float dx = Mathf.Abs(transform.position.x - other.transform.position.x);
        if (dx > 0.72f) return;

        if (transform.position.y < other.transform.position.y - 0.35f) return;

        lastBallScoreTime = Time.time;
        StartGoalReset();
        trigger.onScore?.Invoke();
    }

    private void Launch(Vector2 velocity)
    {
        currentState = ShotState.InAir;
        airElapsedTime = 0f;
        idleTimer = 0f;

        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.velocity = velocity;
        rb.angularVelocity = -velocity.x * 35f;
    }

    // Dipanggil oleh Basket_GoalTrigger atau CheckRingEntry tepat saat bola masuk ke dalam ring
    public void StartGoalReset()
    {
        // Kunci state hanya jika masih InAir; jika sudah kena lantai duluan, abaikan
        if (currentState != ShotState.InAir) return;

        currentState = ShotState.Scored;
        lastBallScoreTime = Time.time;

        CancelInvoke(nameof(HandleFloorResetComplete));
        CancelInvoke(nameof(HandleGoalResetComplete));
        Invoke(nameof(HandleGoalResetComplete), goalResetDelay);
    }

    private void HandleGoalResetComplete()
    {
        ResetBall(false);
    }

    private void HandleFloorResetComplete()
    {
        ResetBall(true);
    }

    public void ResetBall(bool countAsMiss = false)
    {
        CancelInvoke(nameof(HandleFloorResetComplete));
        CancelInvoke(nameof(HandleGoalResetComplete));

        if (countAsMiss)
        {
            onBallMissed?.Invoke();
        }

        currentState = ShotState.Ready;
        isDragging = false;
        airElapsedTime = 0f;
        idleTimer = 0f;
        currentPullVector = Vector2.zero;
        smoothPullVector = Vector2.zero;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;

        transform.localPosition = startLocalPos;
        transform.localRotation = Quaternion.identity;
        rb.position = transform.position;
        Physics2D.SyncTransforms();

        SetDotsActive(false);
    }

    public void SetSpawnPosition(Vector3 newLocalPos)
    {
        startLocalPos = newLocalPos;
    }

    private Vector3 GetMouseWorldPos()
    {
        if (mainCam == null) mainCam = Camera.main;
        Vector3 sp = Input.mousePosition;
        sp.z = Mathf.Abs(mainCam.transform.position.z - transform.position.z);
        Vector3 wp = mainCam.ScreenToWorldPoint(sp);
        wp.z = transform.position.z;
        return wp;
    }

    private void CreateTrajectoryDots()
    {
        GameObject dotParent = new GameObject("TrajectoryDots");
        dotParent.transform.SetParent(transform.parent);
        dots = new Transform[dotCount];
        dotRenderers = new SpriteRenderer[dotCount];

        // Tekstur 64x64 dengan tepi anti-aliased halus agar lingkaran tidak bergerigi
        int size = 64;
        float center = (size - 1) * 0.5f;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (d <= 24f)
                {
                    pixels[y * size + x] = Color.white;
                }
                else if (d <= 29f)
                {
                    float blend = Mathf.InverseLerp(24f, 26f, d);
                    float edgeAlpha = 1f - Mathf.InverseLerp(27.5f, 29f, d);
                    Color c = Color.Lerp(Color.white, new Color(0.08f, 0.08f, 0.08f, 1f), blend);
                    c.a = edgeAlpha;
                    pixels[y * size + x] = c;
                }
                else
                {
                    pixels[y * size + x] = Color.clear;
                }
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        Sprite circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

        Shader unlitShader = Shader.Find("Sprites/Default");
        Material dotMat = unlitShader != null ? new Material(unlitShader) : null;

        for (int i = 0; i < dotCount; i++)
        {
            GameObject d = new GameObject("Dot_" + i);
            d.transform.SetParent(dotParent.transform);
            SpriteRenderer sr = d.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            if (dotMat != null) sr.material = dotMat;
            sr.sortingOrder = 50;

            float tNorm = (float)i / Mathf.Max(1, dotCount - 1);
            float scale = Mathf.Lerp(dotSize, dotSize * 0.45f, tNorm);
            d.transform.localScale = new Vector3(scale, scale, 1f);

            Color c = dotColor;
            c.a = Mathf.Lerp(1f, 0.18f, tNorm);
            sr.color = c;

            dots[i] = d.transform;
            dotRenderers[i] = sr;
        }
        SetDotsActive(false);
    }

    private void UpdateTrajectoryDots(Vector2 origin, Vector2 velocity)
    {
        Vector2 gravity = Physics2D.gravity * rb.gravityScale;
        for (int i = 0; i < dotCount; i++)
        {
            float t = (i + 1) * dotSpacingTime;
            Vector2 pos = origin + velocity * t + 0.5f * gravity * (t * t);
            dots[i].position = new Vector3(pos.x, pos.y, transform.position.z);
        }
    }

    private void SetDotsActive(bool active)
    {
        if (dots == null) return;
        foreach (var d in dots)
        {
            if (d != null) d.gameObject.SetActive(active);
        }
    }
}