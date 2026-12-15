using UnityEngine;

public class StarField : MonoBehaviour
{
    [SerializeField] private int starCount = 60;
    [SerializeField] private float minSpeed = 0.3f;
    [SerializeField] private float maxSpeed = 1.2f;
    [SerializeField] private float minSize = 0.03f;
    [SerializeField] private float maxSize = 0.12f;
    [SerializeField] private int sortingOrder = -5;

    private Transform[] stars;
    private float[] speeds;
    private float left, right, top, bottom;

    private void Start()
    {
        Camera cam = Camera.main;
        float h = cam.orthographicSize;
        float w = h * cam.aspect;
        Vector3 c = cam.transform.position;
        left = c.x - w;
        right = c.x + w;
        bottom = c.y - h - 0.5f;
        top = c.y + h + 0.5f;

        Sprite sprite = CreateCircleSprite(16);
        stars = new Transform[starCount];
        speeds = new float[starCount];

        for (int i = 0; i < starCount; i++)
        {
            GameObject s = new GameObject("Star");
            s.transform.SetParent(transform, false);

            SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = new Color(0.85f, 0.92f, 1f, Random.Range(0.3f, 1f));

            float size = Random.Range(minSize, maxSize);
            s.transform.localScale = new Vector3(size, size, 1f);
            s.transform.position = new Vector3(Random.Range(left, right), Random.Range(bottom, top), 0f);

            // Bintang besar lebih cepat (efek kedalaman)
            speeds[i] = Mathf.Lerp(minSpeed, maxSpeed, (size - minSize) / (maxSize - minSize));
            stars[i] = s.transform;
        }
    }

    private void Update()
    {
        // Di menu awal (timeScale 0) bintang tetap bergerak supaya terlihat hidup
        bool inMenu = GameManager.Instance != null && !GameManager.Instance.IsStarted;
        float dt = inMenu ? Time.unscaledDeltaTime : Time.deltaTime;

        for (int i = 0; i < stars.Length; i++)
        {
            Vector3 p = stars[i].position;
            p.y -= speeds[i] * dt;
            if (p.y < bottom)
            {
                p.y = top;
                p.x = Random.Range(left, right);
            }
            stars[i].position = p;
        }
    }

    private Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d)));
            }
        }
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}