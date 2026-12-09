using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class BallSlingshot : MonoBehaviour
{
    [Header("Pengaturan Lemparan")]
    public float launchPower = 14f;
    public float maxDragDistance = 3.5f;
    public float minDragDistance = 0.4f;
    public float resetDelay = 5f;        // Pengaman jika meleset dan tersangkut di atas
    public float goalResetDelay = 1.8f;  // Hitungan mundur dimulai setelah bola masuk ring
    public float outOfBoundsY = -5.5f;   // Batas bawah layar agar langsung reset jika meleset jatuh

    [Header("Garis Prediksi (Dots)")]
    public int dotCount = 22;
    public float dotSpacingTime = 0.06f;
    public float dotSize = 0.8f;
    public Color dotColor = new Color(1f, 0.88f, 0.1f, 1f); // Kuning cerah solid 100%

    private Rigidbody2D rb;
    private Camera mainCam;
    private Vector3 startLocalPos;
    private Vector3 dragStartWorld;
    private bool isDragging = false;
    private bool isLaunched = false;
    private bool isResetScheduled = false;
    private Transform[] dots;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        mainCam = Camera.main;
        startLocalPos = transform.localPosition;
        CreateTrajectoryDots();
    }

    private void Start()
    {
        ResetBall();
    }

    private void Update()
    {
        // Tekan R untuk mengulang posisi bola secara manual kapan saja
        if (Input.GetKeyDown(KeyCode.R))
        {
            CancelInvoke(nameof(ResetBall));
            ResetBall();
        }

        // Pengaman: jika bola dilempar lalu meleset jatuh melewati batas bawah layar
        if (isLaunched && !isResetScheduled && transform.localPosition.y < outOfBoundsY)
        {
            isResetScheduled = true;
            CancelInvoke(nameof(ResetBall));
            Invoke(nameof(ResetBall), 0.6f);
        }

        if (isLaunched) return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector3 mouseWorld = GetMouseWorldPos();
            if (Vector2.Distance(mouseWorld, transform.position) <= 1.2f)
            {
                isDragging = true;
                dragStartWorld = transform.position;
                SetDotsActive(true);
            }
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            Vector3 mouseWorld = GetMouseWorldPos();
            Vector2 pullVector = (Vector2)(dragStartWorld - mouseWorld);

            if (pullVector.magnitude > maxDragDistance)
                pullVector = pullVector.normalized * maxDragDistance;

            // Geser visual bola sedikit mengikuti tarikan
            transform.position = dragStartWorld - (Vector3)(pullVector * 0.25f);

            Vector2 launchVelocity = pullVector * launchPower;
            UpdateTrajectoryDots(transform.position, launchVelocity);
        }

        if (isDragging && Input.GetMouseButtonUp(0))
        {
            isDragging = false;
            SetDotsActive(false);

            Vector3 mouseWorld = GetMouseWorldPos();
            Vector2 pullVector = (Vector2)(dragStartWorld - mouseWorld);

            if (pullVector.magnitude < minDragDistance)
            {
                transform.localPosition = startLocalPos;
                return;
            }

            if (pullVector.magnitude > maxDragDistance)
                pullVector = pullVector.normalized * maxDragDistance;

            Launch(pullVector * launchPower);
        }
    }

    private void Launch(Vector2 velocity)
    {
        isLaunched = true;
        isResetScheduled = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.velocity = velocity;
        rb.angularVelocity = -velocity.x * 35f; // efek backspin alami

        // Timer cadangan jika bola meleset dan tersangkut
        Invoke(nameof(ResetBall), resetDelay);
    }

    // Dipanggil oleh Basket_GoalTrigger tepat saat bola masuk ke dalam ring
    public void StartGoalReset()
    {
        if (isResetScheduled) return;
        isResetScheduled = true;

        CancelInvoke(nameof(ResetBall));
        Invoke(nameof(ResetBall), goalResetDelay);
    }

    public void ResetBall()
    {
        isLaunched = false;
        isDragging = false;
        isResetScheduled = false;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
        transform.localPosition = startLocalPos;
        transform.localRotation = Quaternion.identity;
        SetDotsActive(false);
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

        // Buat sprite lingkaran dengan pinggiran gelap tipis agar tetap kontras di segala latar
        Texture2D tex = new Texture2D(32, 32);
        Color[] pixels = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                if (d <= 12.5f)
                    pixels[y * 32 + x] = Color.white;
                else if (d <= 15f)
                    pixels[y * 32 + x] = new Color(0.1f, 0.1f, 0.1f, 1f); // Outline gelap solid
                else
                    pixels[y * 32 + x] = Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        Sprite circleSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);

        // Gunakan shader Sprites/Default agar terang menyala tanpa teredup URP 2D Light
        Shader unlitShader = Shader.Find("Sprites/Default");
        Material dotMat = unlitShader != null ? new Material(unlitShader) : null;

        for (int i = 0; i < dotCount; i++)
        {
            GameObject d = new GameObject("Dot_" + i);
            d.transform.SetParent(dotParent.transform);
            SpriteRenderer sr = d.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            if (dotMat != null) sr.material = dotMat;
            sr.color = new Color(dotColor.r, dotColor.g, dotColor.b, 1f); // Solid 100%
            sr.sortingOrder = 50;

            float scale = Mathf.Lerp(dotSize, dotSize * 0.65f, (float)i / dotCount);
            d.transform.localScale = new Vector3(scale, scale, 1f);
            dots[i] = d.transform;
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