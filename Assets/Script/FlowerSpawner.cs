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

    public enum Pattern { BoxBreathing, Random, BreathWaves }

    [Header("รูปแบบดอกไม้")]
    [Tooltip("BoxBreathing = หายใจแบบกล่อง 4-4-4-4 (เข้า-กลั้น-ออก-กลั้น) มีข้อความบอกจังหวะ\nBreathWaves = ดอกไม้มาเป็นรอบ โค้งขึ้น-ลง\nRandom = สุ่มทีละดอก (แบบเดิม)")]
    public Pattern pattern = Pattern.BoxBreathing;

    [Header("หายใจแบบกล่อง 4-4-4-4 (BoxBreathing)")]
    [Tooltip("วินาทีต่อ 1 ช่วง (หายใจเข้า / กลั้น / หายใจออก / กลั้น)")]
    public float boxSeconds = 4f;
    [Tooltip("จำนวนรอบ (1 รอบ = 4 ช่วง) — เวลาเล่นจะตั้งให้พอดีจำนวนรอบ")]
    public int boxCycles = 4;
    [Tooltip("เวลาเตรียมตัวก่อนเริ่มหายใจเข้า (วินาที)")]
    public float boxLeadIn = 2f;
    [Tooltip("ความเร็วที่ดอกไม้ลอยเข้าหาผึ้ง")]
    public float boxSpeed = 2.2f;
    [Tooltip("ความสูงของกล่อง เทียบกับความสูงจอ")]
    [Range(0.2f, 0.8f)] public float boxHeight = 0.5f;
    [Tooltip("ตำแหน่งผึ้งแนวนอน (0 = กลางจอ, -1 = ขอบซ้าย)")]
    [Range(-0.9f, 0f)] public float beeScreenX = -0.32f;
    [Tooltip("เลื่อนกล่องลงจากกลางจอเล็กน้อย เว้นที่ให้ข้อความด้านบน")]
    public float boxCenterOffset = -0.5f;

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

    /// <summary>ดอกไม้เรียงตามจังหวะหายใจ (ดอกที่เลยผึ้งจะจางหาย)</summary>
    public bool IsWaves => pattern != Pattern.Random;
    public bool IsBox => pattern == Pattern.BoxBreathing;
    /// <summary>ดอกไม้ที่เลยผึ้งไปแล้ว (x น้อยกว่านี้) จะค่อยๆ หายไป = รอบนี้ไม่ทัน รอรอบถัดไป</summary>
    public float MissX => bee != null ? bee.position.x - flowerSize * 0.9f : float.MinValue;
    public float CurrentSpeed => IsBox ? boxSpeed : IsWaves ? waveSpeed : moveSpeed;

    public void Begin()
    {
        running = true;
        timer = IsWaves ? 0.4f : 0.3f;
        if (IsBox) BoxBegin();
    }
    public void Stop() { running = false; if (prompt != null) prompt.Hide(); }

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

        if (IsBox) { BoxSetup(); bee = player != null ? player.transform : null; return; }

        // ---------- คลื่นตามลมหายใจ ----------
        player = FindObjectOfType<PlayerController>();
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
        if (IsBox) { BoxUpdate(); return; }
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

    // =================================================================
    // หายใจแบบกล่อง 4-4-4-4
    //   หายใจเข้า 4 วิ  : ผึ้งค่อยๆ ลง (ระบบพาลงเอง ห้ามเป่า)
    //   กลั้น 4 วิ      : ผึ้งบินตรงด้านล่าง
    //   หายใจออก 4 วิ  : เป่าลมยาวๆ ผึ้งลอยขึ้น (หยุดเป่า = ผึ้งค้างอยู่ ไม่ตก)
    //   กลั้น 4 วิ      : ผึ้งบินตรงด้านบน
    // ดอกไม้มีเฉพาะช่วงหายใจออก (4 ดอกไล่ขึ้น + โคลเวอร์บนยอด) ข้อความด้านบนบอกว่าต้องทำอะไร + นับ 4-3-2-1
    // =================================================================
    public enum BoxPhase { Ready, Inhale, HoldLow, Exhale, HoldHigh, Done }

    PlayerController player;
    Rigidbody2D beeRb;
    BoxBreathPrompt prompt;
    float boxStart, boxEnd, boxTop, boxBottom, boxBeeX;
    BoxPhase lastPhase = BoxPhase.Done;
    int lastCount = -1;
    int flowerIndex;
    const int PerExhale = 5;   // 4 ดอกเหลืองระหว่างหายใจออก + โคลเวอร์ 1 ดอกบนยอด

    float BoxExhaleStart(int cycle) => cycle * boxSeconds * 4f + boxSeconds * 2f;
    float BoxExhaleEnd(int cycle) => BoxExhaleStart(cycle) + boxSeconds;
    /// <summary>เวลา (ในจังหวะหายใจ) ที่ดอกที่ k ของรอบนั้นมาถึงผึ้ง</summary>
    float BoxArrival(int cycle, int k) =>
        k < PerExhale - 1 ? BoxExhaleStart(cycle) + (k + 0.5f) * boxSeconds / (PerExhale - 1) : BoxExhaleEnd(cycle);

    float BoxClock => Time.time - boxStart - boxLeadIn;          // เวลาในจังหวะหายใจ (ติดลบ = ช่วงเตรียมตัว)
    float BoxTotal => boxSeconds * 4f * Mathf.Max(1, boxCycles);

    public BoxPhase PhaseAt(float tc, out float left)
    {
        if (tc < 0f) { left = -tc; return BoxPhase.Ready; }
        if (tc >= BoxTotal) { left = 0f; return BoxPhase.Done; }
        float inCycle = tc % (boxSeconds * 4f);
        int i = Mathf.FloorToInt(inCycle / boxSeconds);
        left = boxSeconds - (inCycle - i * boxSeconds);
        return (BoxPhase)(i + 1);
    }

    /// <summary>ความสูงของเส้นทางดอกไม้ที่เวลา tc</summary>
    float BoxPathY(float tc)
    {
        var ph = PhaseAt(tc, out float left);
        float u = 1f - left / boxSeconds;   // 0..1 ภายในช่วง
        switch (ph)
        {
            case BoxPhase.Inhale: return Mathf.Lerp(boxTop, boxBottom, Smooth(u));
            case BoxPhase.HoldLow: return boxBottom;
            case BoxPhase.Exhale: return Mathf.Lerp(boxBottom, boxTop, Smooth(u));
            default: return boxTop;   // Ready / HoldHigh / Done
        }
    }

    void BoxSetup()
    {
        var cam = Camera.main;
        float half = cam != null && cam.orthographic ? cam.orthographicSize : 5f;
        float cy = cam != null ? cam.transform.position.y : 0f;
        float cx = cam != null ? cam.transform.position.x : 0f;
        float aspect = cam != null ? cam.aspect : 16f / 9f;
        float h = half * 2f * boxHeight;
        float mid = cy + boxCenterOffset;
        boxTop = mid + h * 0.5f;
        boxBottom = mid - h * 0.5f;
        boxBeeX = cx + half * aspect * beeScreenX;

        if (player == null) player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            player.externalControl = true;   // ผึ้งขยับตามจังหวะหายใจ (สคริปต์นี้ควบคุม)
            beeRb = player.GetComponent<Rigidbody2D>();
            var p = player.transform.position;
            player.transform.position = new Vector3(boxBeeX, boxTop, p.z);   // เริ่มด้านบนของกล่อง (ก่อนหายใจเข้า)
            if (beeRb != null) { beeRb.position = new Vector2(boxBeeX, boxTop); beeRb.velocity = Vector2.zero; beeRb.gravityScale = 0f; }
        }
        if (BFGameManager.instance != null)
            BFGameManager.instance.gameDuration = boxLeadIn + BoxTotal + 0.8f;   // จบเมื่อครบจำนวนรอบ
        if (prompt == null) prompt = BoxBreathPrompt.Create(font);
    }

    void BoxBegin()
    {
        if (player == null || prompt == null) BoxSetup();
        boxStart = Time.time;
        boxEnd = boxStart + boxLeadIn + BoxTotal;
        flowerIndex = 0;
        lastPhase = BoxPhase.Done; lastCount = -1;
        prompt.Show();
    }

    void BoxUpdate()
    {
        // ---- ดอกไม้เฉพาะช่วงหายใจออก: 4 ดอกไล่ขึ้นตามแนวที่ผึ้งลอย + โคลเวอร์บนยอดตอนหายใจออกสุด ----
        //      ช่วงหายใจเข้าและกลั้นไม่มีดอกไม้ (ผู้เล่นโฟกัสที่การหายใจอย่างเดียว)
        float travel = Mathf.Max(0.1f, (spawnX - boxBeeX) / boxSpeed);
        while (true)
        {
            int cycle = flowerIndex / PerExhale, k = flowerIndex % PerExhale;
            if (cycle >= Mathf.Max(1, boxCycles)) break;
            float tc = BoxArrival(cycle, k);
            float arrive = boxStart + boxLeadIn + tc;
            if (arrive - Time.time > travel) break;

            float x = boxBeeX + (arrive - Time.time) * boxSpeed;
            var type = k == PerExhale - 1 && types.Length >= 3 ? types[2] : types.Length >= 2 ? types[1] : types[0];
            var go = new GameObject("Flower_" + type.id);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(x, BoxPathY(Mathf.Min(tc, BoxExhaleEnd(cycle) - 0.001f)), 0f);
            go.AddComponent<FlowerPickup>().Init(this, type, 0f);

            // จุดเล็กๆ ระหว่างดอกในช่วงหายใจออกเดียวกัน ให้เห็นแนวลอยขึ้น
            if (k > 0)
            {
                float prev = BoxArrival(cycle, k - 1);
                for (int d = 1; d <= 2; d++)
                {
                    float tb = Mathf.Lerp(prev, tc, d / 3f);
                    WaveDot.Create(this, new Vector2(x - (tc - tb) * boxSpeed, BoxPathY(Mathf.Min(tb, BoxExhaleEnd(cycle) - 0.001f))), 0f);
                }
            }
            flowerIndex++;
        }

        // ---- ข้อความบอกจังหวะ ----
        var phase = PhaseAt(BoxClock, out float remain);
        int count = Mathf.Clamp(Mathf.CeilToInt(remain - 0.001f), 1, Mathf.CeilToInt(Mathf.Max(boxSeconds, boxLeadIn)));
        bool blowing = player != null && player.IsBlowing;
        if (phase != lastPhase)
        {
            lastPhase = phase;
            prompt.SetPhase(phase);
            if (phase == BoxPhase.Inhale) BreezAudio.Play("breath_in", 0.7f);
            else if (phase == BoxPhase.Exhale) BreezAudio.Play("breath_out", 0.7f);
            else if (phase == BoxPhase.HoldLow || phase == BoxPhase.HoldHigh) BreezAudio.Play("count_tick", 0.4f);
        }
        if (count != lastCount) { lastCount = count; prompt.SetCount(phase == BoxPhase.Done ? 0 : count); }
        prompt.SetNudge(phase, blowing, boxSeconds - remain);
    }

    // ผึ้งขยับตามจังหวะ: ลง (หายใจเข้า) อัตโนมัติ, ขึ้น (หายใจออก) เมื่อเป่า, กลั้น = บินตรง
    void FixedUpdate()
    {
        if (!running || !IsBox || beeRb == null) return;
        float dt = Time.fixedDeltaTime;
        if (dt <= 0f) return;
        float rate = (boxTop - boxBottom) / boxSeconds;
        var phase = PhaseAt(BoxClock, out _);
        bool blowing = player != null && player.IsBlowing;
        float y = beeRb.position.y, target = y;
        switch (phase)
        {
            case BoxPhase.Ready: target = Mathf.MoveTowards(y, boxTop, rate * 1.5f * dt); break;
            case BoxPhase.Inhale: if (!blowing) target = Mathf.MoveTowards(y, boxBottom, rate * 1.1f * dt); break;
            case BoxPhase.Exhale: if (blowing) target = Mathf.MoveTowards(y, boxTop, rate * 1.15f * dt); break;
            default: break;   // กลั้น / จบ: บินตรง
        }
        beeRb.velocity = new Vector2(0f, (target - y) / dt);
        var p = beeRb.position;
        if (Mathf.Abs(p.x - boxBeeX) > 0.01f) beeRb.position = new Vector2(boxBeeX, p.y);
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
