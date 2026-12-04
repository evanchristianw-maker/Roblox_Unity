using System.Collections.Generic;
using UnityEngine;

public class Basket_NetSwish : MonoBehaviour
{
    public float maxAngle = 80f;     // sudut ayun total baris paling bawah (derajat)
    public float frequency = 2.4f;   // ayunan per detik
    public float rowDelay = 0.07f;   // jeda antar baris (efek rantai)
    public float damping = 3.2f;     // makin besar, makin cepat tenang

    [Header("Gerakan Baris Pertama")]
    [Range(0f, 1f)]
    public float topRowMultiplier = 0.45f; // porsi ayunan baris 1 agar tetap menempel di ring

    [Header("Gerakan per kolom")]
    public float spreadDelay = 0.12f;   // jeda kolom terjauh dari titik sentuh (detik)
    public float edgeStrength = 0.45f;  // kekuatan kolom terjauh (1 = sama kuat)
    public float randomness = 0.25f;    // variasi acak antar kolom (0 = seragam)

    class Column
    {
        public Transform[] links;
        public Vector3[] startPos;
        public Quaternion[] startRot;
        public float worldX;
        public float delay, amp, freq, dirMul = 1f;
    }

    readonly List<Column> columns = new List<Column>();
    float t = -1f;
    float dir = -1f;                 // -1 = ayun ke kiri (menjauhi papan)
    float strength = 1f;
    float maxDelay;
    int rows;

    void Awake()
    {
        var all = new List<Transform>();
        foreach (Transform c in transform) all.Add(c);
        all.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));

        float maxGap = 0f;
        for (int i = 1; i < all.Count; i++)
            maxGap = Mathf.Max(maxGap, all[i].localPosition.x - all[i - 1].localPosition.x);

        var group = new List<Transform> { all[0] };
        for (int i = 1; i < all.Count; i++)
        {
            float gap = all[i].localPosition.x - all[i - 1].localPosition.x;
            if (gap > maxGap * 0.5f) { AddColumn(group); group = new List<Transform>(); }
            group.Add(all[i]);
        }
        AddColumn(group);
        rows = columns[0].links.Length;
    }

    void AddColumn(List<Transform> g)
    {
        g.Sort((a, b) => b.localPosition.y.CompareTo(a.localPosition.y)); // atas ke bawah
        var col = new Column
        {
            links = g.ToArray(),
            startPos = new Vector3[g.Count],
            startRot = new Quaternion[g.Count]
        };
        for (int i = 0; i < g.Count; i++)
        {
            col.startPos[i] = g[i].localPosition;
            col.startRot[i] = g[i].localRotation;
        }
        columns.Add(col);
    }

    // Dipanggil dari sentuhan bola: kolom dekat titik sentuh bergerak lebih dulu dan lebih kuat
    public void Swish(Vector3 hitWorldPos, float power = 1f)
    {
        StartSwish(hitWorldPos.x, -1f, power);
    }

    // Untuk uji manual (tombol Space): titik sentuh di tengah jaring
    public void Swish(float direction = -1f, float power = 1f)
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        foreach (var col in columns)
        {
            float x = transform.TransformPoint(col.startPos[0]).x;
            minX = Mathf.Min(minX, x);
            maxX = Mathf.Max(maxX, x);
        }
        StartSwish((minX + maxX) * 0.5f, direction, power);
    }

    void StartSwish(float hitX, float direction, float power)
    {
        dir = direction;
        strength = Mathf.Clamp(power, 0.3f, 1.5f);

        float minX = float.MaxValue, maxX = float.MinValue;
        foreach (var col in columns)
        {
            col.worldX = transform.TransformPoint(col.startPos[0]).x;
            minX = Mathf.Min(minX, col.worldX);
            maxX = Mathf.Max(maxX, col.worldX);
        }
        float netWidth = Mathf.Max(0.01f, maxX - minX);

        maxDelay = 0f;
        foreach (var col in columns)
        {
            float n = Mathf.Clamp01(Mathf.Abs(col.worldX - hitX) / netWidth); // 0 dekat, 1 jauh
            col.delay = n * spreadDelay + Random.Range(0f, randomness * 0.1f);
            col.amp = Mathf.Lerp(1f, edgeStrength, n) *
                      Random.Range(1f - randomness, 1f + randomness * 0.5f);
            col.freq = frequency * Random.Range(1f - randomness * 0.5f, 1f + randomness * 0.5f);
            col.dirMul = 1f + Random.Range(-randomness, randomness);
            maxDelay = Mathf.Max(maxDelay, col.delay);
        }
        t = 0f;
    }

    void Update()
    {
        if (t < 0f) return;
        t += Time.deltaTime;

        float total = 1.4f + rows * rowDelay + maxDelay;
        bool finished = t > total;
        float perRow = maxAngle * strength / Mathf.Max(1f, (rows - 1) + topRowMultiplier);

        foreach (var col in columns)
        {
            float tc = t - col.delay;

            // Poros virtual di bibir ring (setengah jarak segmen di atas baris pertama)
            Vector3 seg0 = (col.links.Length > 1)
                ? (col.startPos[1] - col.startPos[0]) * 0.5f
                : new Vector3(0f, -0.35f, 0f);
            Vector3 ringPivot = col.startPos[0] - seg0;

            Vector3 pos = ringPivot;
            float angle = 0f;

            for (int k = 0; k < col.links.Length; k++)
            {
                float tk = tc - k * rowDelay;
                float rowFactor = (k == 0) ? topRowMultiplier : 1f;

                if (tk > 0f && !finished)
                {
                    angle += dir * col.dirMul * perRow * rowFactor * col.amp
                             * Mathf.Exp(-damping * tk)
                             * Mathf.Sin(2f * Mathf.PI * col.freq * tk);
                }

                Vector3 seg = (k == 0) ? seg0 : (col.startPos[k] - col.startPos[k - 1]);
                pos += Quaternion.Euler(0f, 0f, angle) * seg;

                col.links[k].localPosition = finished ? col.startPos[k] : pos;
                col.links[k].localRotation = finished
                    ? col.startRot[k]
                    : col.startRot[k] * Quaternion.Euler(0f, 0f, angle);
            }
        }

        if (finished) t = -1f;
    }
}