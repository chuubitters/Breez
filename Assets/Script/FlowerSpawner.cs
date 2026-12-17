using System;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

// =====================================================================
// Breathe & Focus (แบบเก็บดอกไม้): สร้างดอกไม้ลอยเข้ามาจากขวาไปซ้าย
//   • ดอกไม้ 3 แบบ คะแนนต่างกัน (ชมพู 10 / เหลือง 20 / โคลเวอร์ 50)
//   • ความสูงของดอกถัดไปเปลี่ยนทีละน้อย ผู้เล่นตามเก็บได้ด้วยการเป่า/หยุดเป่า
//   • ดอกส่วนใหญ่อยู่กลางจอ บน/ล่างมีน้อยกว่า (centerBias) โคลเวอร์มักอยู่ค่อนบน/ล่าง
// ตั้งค่า sprite / font ให้อัตโนมัติจากเมนู Breez > Breathe & Focus: ผึ้งเก็บดอกไม้
// =====================================================================
public class FlowerSpawner : MonoBehaviour
{
    [Serializable]
    public class FlowerType
    {
        public string id = "pink";
        public string label = "ดอกสีชมพู";
        [Tooltip("ภาพดอกไม้ (สีจริง) ถ้าไม่ใส่จะใช้ petalsSprite ย้อมด้วย color")]
        public Sprite sprite;
        [Tooltip("สีแสงฟุ้ง / กลีบที่กระจาย / ตัวเลขคะแนน")]
        public Color color = new Color32(0xF2, 0xBD, 0xC9, 255);
        public int points = 10;
        [Range(0f, 1f)] public float weight = 0.6f;
    }

    public static FlowerType[] DefaultTypes() => new[]
    {
        new FlowerType { id = "pink",   label = "ดอกสีชมพู",   color = new Color32(0xF2, 0xBD, 0xC9, 255), points = 10, weight = 0.6f },
        new FlowerType { id = "yellow", label = "ดอกสีเหลือง",  color = new Color32(0xE2, 0xE6, 0x9A, 255), points = 20, weight = 0.3f },
        new FlowerType { id = "clover", label = "ดอกโคลเวอร์", color = new Color32(0xC9, 0xDF, 0xA0, 255), points = 50, weight = 0.1f },
    };

    /// <summary>สีเกสรกลางดอก (โทนครีม/เหลืองอ่อน)</summary>
    public static Color CenterColor(string id) => id == "yellow" ? (Color)new Color32(0xF0, 0xBE, 0x6E, 255) : new Color32(0xFF, 0xF1, 0xB8, 255);

    public FlowerType[] types =
    {
        new FlowerType { id = "pink",   label = "ดอกสีชมพู",   color = new Color32(0xF2, 0xBD, 0xC9, 255), points = 10, weight = 0.6f },
        new FlowerType { id = "yellow", label = "ดอกสีเหลือง",  color = new Color32(0xE2, 0xE6, 0x9A, 255), points = 20, weight = 0.3f },
        new FlowerType { id = "clover", label = "ดอกโคลเวอร์", color = new Color32(0xC9, 0xDF, 0xA0, 255), points = 50, weight = 0.1f },
    };

    [Header("ภาพ (ตั้งจากเมนู)")]
    public Sprite petalsSprite;     // ดอกสีขาว ย้อมสีตามชนิด
    public Sprite centerSprite;     // เกสรกลางดอก
    public Sprite glowSprite;       // แสงฟุ้งด้านหลัง
    public Sprite petalBitSprite;   // กลีบเล็กที่กระจายตอนเก็บ
    public TMP_FontAsset font;      // ตัวเลข +คะแนน

    public enum Pattern { BreathWaves, Random }

    [Header("รูปแบบดอกไม้")]
    [Tooltip("BreathWaves = ดอกไม้มาเป็นรอบ เรียงเป็นเส้นโค้งขึ้น-ลงตามจังหวะหายใจ (ผ่อนคลาย)\nRandom = สุ่มทีละดอก (แบบเดิม)")]
    public Pattern pattern = Pattern.BreathWaves;

    [Header("คลื่นดอกไม้ตามลมหายใจ (BreathWaves)")]
    [Tooltip("ช่วงหายใจออก (เป่า) = เส้นโค้งไต่ขึ้น (วินาที)")]
    public float exhaleSeconds = 3f;
    [Tooltip("ช่วงหายใจเข้า (หยุดเป่า) = เส้นโค้งลง (วินาที) รวมกับหายใจออก = ความยาว 1 รอบ")]
    public float inhaleSeconds = 2f;
    [Tooltip("พักระหว่างรอบ (วินาที)")]
    public float restSeconds = 1.5f;
    [Tooltip("จำนวนดอกไม้ต่อรอบ")]
    public int flowersPerWave = 9;
    [Tooltip("ความเร็วที่ดอกไม้ลอยเข้าหาผึ้ง (ช้า = ผ่อนคลาย)")]
    public float waveSpeed = 2.4f;
    [Tooltip("ดอกแรกของรอบอยู่ข้างหน้าผึ้งกี่วินาที (เวลาเตรียมตัวก่อนเริ่มหายใจออก)")]
    public float leadSeconds = 1.2f;
    [Tooltip("ตั้งความเร็วผึ้งให้ช้าลง เหมาะกับการผ่อนคลาย")]
    public bool gentleBee = true;
    public float beeRiseSpeed = 3.2f;
    public float beeFallSpeed = 3.6f;
    [Tooltip("โอกาสที่ดอกบนยอดโค้งเป็นโคลเวอร์ (คะแนนสูงสุด)")]
    [Range(0f, 1f)] public float peakCloverChance = 0.35f;

    [Header("การเกิด (Random)")]
    public float spawnInterval = 1.15f;
    public float moveSpeed = 3.6f;
    public float flowerSize = 1.3f;          // ขนาด (world unit)
    [Tooltip("ปรับขนาดดอกไม้ให้เท่ากับตัวผึ้งอัตโนมัติตอนเริ่มเกม")]
    public bool matchBeeSize = true;
    [Tooltip("ขนาดดอกไม้เทียบกับความกว้างตัวผึ้ง (1 = เท่าตัวผึ้ง)")]
    public float sizeVsBee = 1f;
    [Tooltip("ระยะห่างจากขอบบน/ล่างของจอ")]
    public float edgeMargin = 0.9f;
    [Tooltip("ดอกไม้กระจุกกลางจอแค่ไหน (0 = กระจายเท่ากันทั้งจอ, 1 = กลางจอมาก)")]
    [Range(0f, 1f)] public float centerBias = 0.6f;
    [Tooltip("โอกาสที่ดอกคะแนนสูงสุดจะอยู่ค่อนบน/ล่าง")]
    [Range(0f, 1f)] public float edgeChanceRare = 0.6f;
    [Tooltip("ความสูงเปลี่ยนได้มากสุดต่อดอก")]
    public float maxStep = 1.7f;
    public int sortingOrder = 5;

    float timer, lastY, top, bottom, spawnX, killX;
    bool running;
    Transform bee;
    float beeRestY, waveHeight;

    public bool IsWaves => pattern == Pattern.BreathWaves;
    /// <summary>ดอกไม้ที่เลยผึ้งไปแล้ว (x น้อยกว่านี้) จะค่อยๆ หายไป = รอบนี้ไม่ทัน รอรอบถัดไป</summary>
    public float MissX => bee != null ? bee.position.x - flowerSize * 0.9f : float.MinValue;
    public float CurrentSpeed => IsWaves ? waveSpeed : moveSpeed;

    public void Begin() { running = true; timer = IsWaves ? 0.4f : 0.3f; }
    public void Stop() { running = false; }

    void Start()
    {
        if (matchBeeSize)
        {
            var bee = FindObjectOfType<BeeVisual>();
            var body = bee != null && bee.body != null ? bee.body.GetComponent<SpriteRenderer>() : null;
            if (body != null && body.sprite != null)
            {
                float beeW = body.bounds.size.x * 0.8f;          // ตัวผึ้งกินพื้นที่ ~80% ของภาพ
                if (beeW > 0.1f)
                {
                    flowerSize = beeW * sizeVsBee;
                    edgeMargin = Mathf.Max(edgeMargin, flowerSize * 0.6f);
                    maxStep = Mathf.Max(maxStep, flowerSize * 1.3f);
                }
            }
        }

        var cam = Camera.main;
        float half = cam != null && cam.orthographic ? cam.orthographicSize : 5f;
        float cy = cam != null ? cam.transform.position.y : 0f;
        float cx = cam != null ? cam.transform.position.x : 0f;
        float aspect = cam != null ? cam.aspect : 16f / 9f;
        top = cy + half - edgeMargin;
        bottom = cy - half + edgeMargin;
        spawnX = cx + half * aspect + flowerSize;
        killX = cx - half * aspect - flowerSize * 2f;
        lastY = cy;
        // ดอกไม้ต้องอยู่หน้าพื้นหลัง (Canvas พื้นหลัง sortingOrder 0)
        if (sortingOrder < 1) sortingOrder = 1;

        // ---------- คลื่นตามลมหายใจ ----------
        var player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            bee = player.transform;
            if (IsWaves && gentleBee) { player.riseSpeed = beeRiseSpeed; player.fallSpeed = beeFallSpeed; }
            // ตำแหน่งที่ผึ้งพักอยู่ตอนไม่เป่า (ขอบล่างของจอ)
            var col = player.GetComponent<Collider2D>();
            float halfH = col != null ? col.bounds.extents.y : flowerSize * 0.5f;
            beeRestY = cy - half + halfH + player.bottomMargin;
            // ความสูงของโค้ง: ไม่เกินจอ และไม่ชันเกินกว่าที่ผึ้งขึ้น/ลงทัน (smoothstep ชันสุด 1.5 เท่าของค่าเฉลี่ย)
            float room = (cy + half - edgeMargin) - beeRestY;
            float byRise = 0.8f * player.riseSpeed * exhaleSeconds / 1.5f;
            float byFall = 0.8f * player.fallSpeed * inhaleSeconds / 1.5f;
            waveHeight = Mathf.Max(1f, Mathf.Min(room, byRise, byFall));
        }
        else
        {
            beeRestY = bottom;
            waveHeight = (top - bottom) * 0.6f;
        }
    }

    void Update()
    {
        if (!running) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        if (IsWaves)
        {
            timer = exhaleSeconds + inhaleSeconds + restSeconds;
            SpawnWave();
        }
        else
        {
            timer = spawnInterval * Random.Range(0.85f, 1.15f);
            Spawn();
        }
    }

    // ---------------------------------------------------------------
    // 1 รอบ = เส้นโค้งดอกไม้: ไต่ขึ้นนุ่มๆ ตลอดช่วงหายใจออก แล้วค่อยๆ ลงตลอดช่วงหายใจเข้า
    // ดอกไม้ลอยเข้าหาผึ้งด้วยความเร็วคงที่ => ผึ้งที่เป่า/หยุดตามจังหวะจะเก็บได้ครบทั้งเส้น
    // ดอกที่เลยผึ้งไปแล้วจะค่อยๆ จางหาย (รอบนี้ไม่ทันก็รอรอบถัดไป)
    // ---------------------------------------------------------------
    void SpawnWave()
    {
        float beeX = bee != null ? bee.position.x : spawnX - 12f;
        float total = exhaleSeconds + inhaleSeconds;
        float length = waveSpeed * total;
        float x0 = beeX + waveSpeed * leadSeconds;
        int n = Mathf.Max(3, flowersPerWave);
        float peakU = exhaleSeconds / total;
        int peakIndex = Mathf.RoundToInt(peakU * (n - 1));
        bool cloverOnPeak = types.Length >= 3 && Random.value < peakCloverChance;

        for (int i = 0; i < n; i++)
        {
            float u = i / (float)(n - 1);
            var pos = new Vector2(x0 + u * length, beeRestY + waveHeight * Profile(u, peakU));
            float h01 = (pos.y - beeRestY) / waveHeight;

            // ชนิดดอก: ยอดโค้ง = โคลเวอร์ (บางรอบ), ช่วงสูง = เหลือง, ที่เหลือ = ชมพู
            var type = types[0];
            if (i == peakIndex && cloverOnPeak) type = types[2];
            else if (types.Length >= 2 && h01 > 0.6f) type = types[1];

            var go = new GameObject("Flower_" + type.id);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.AddComponent<FlowerPickup>().Init(this, type, i * 0.06f);

            // จุดเล็กๆ ระหว่างดอก ให้เห็นเส้นทางการหายใจ
            if (i > 0)
                for (int k = 1; k <= 2; k++)
                {
                    float uu = (i - 1 + k / 3f) / (n - 1);
                    var p = new Vector2(x0 + uu * length, beeRestY + waveHeight * Profile(uu, peakU));
                    WaveDot.Create(this, p, i * 0.06f);
                }
        }
    }

    /// <summary>รูปโค้ง 0..1: ขึ้นแบบ smoothstep ช่วงหายใจออก แล้วลงแบบ smoothstep ช่วงหายใจเข้า</summary>
    static float Profile(float u, float peakU)
    {
        if (u <= peakU) return Smooth(u / Mathf.Max(0.01f, peakU));
        return 1f - Smooth((u - peakU) / Mathf.Max(0.01f, 1f - peakU));
    }

    static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    void Spawn()
    {
        var type = PickType();
        float mid = (top + bottom) * 0.5f, half = (top - bottom) * 0.5f;
        float y;
        if (type == types[types.Length - 1] && Random.value < edgeChanceRare)
        {
            // ดอกคะแนนสูงสุด: บางครั้งอยู่ค่อนไปทางบน/ล่าง (ท้าทาย) แต่ไม่ชิดขอบสุด
            y = mid + (Random.value < 0.5f ? 1f : -1f) * half * Random.Range(0.55f, 0.85f);
        }
        else
        {
            // ส่วนใหญ่อยู่กลางจอ: สุ่มแบบกระจุกตรงกลาง (ยิ่ง centerBias สูง ยิ่งกลาง)
            float r = Random.Range(-1f, 1f);
            float u = Mathf.Sign(r) * Mathf.Pow(Mathf.Abs(r), 1f + 2.5f * centerBias);
            y = mid + u * half;
        }
        // ไม่กระโดดไกลจากดอกก่อนหน้า เพื่อให้ตามเก็บได้
        y = Mathf.Clamp(y, lastY - maxStep, lastY + maxStep);
        lastY = Mathf.Clamp(y, bottom, top);

        var go = new GameObject("Flower_" + type.id);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(spawnX, lastY, 0f);
        var f = go.AddComponent<FlowerPickup>();
        f.Init(this, type);
    }

    FlowerType PickType()
    {
        float sum = 0f;
        foreach (var t in types) sum += t.weight;
        float r = Random.value * sum;
        foreach (var t in types) { if (r < t.weight) return t; r -= t.weight; }
        return types[0];
    }

    public float KillX => killX;
}
