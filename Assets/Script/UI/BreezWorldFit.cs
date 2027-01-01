using UnityEngine;

// พื้นหลัง/พื้นหญ้าที่เป็น SpriteRenderer (เช่น Windy Mountain): ขยายให้เต็มความกว้างจอ
// BreezScreenFit ใส่ให้อัตโนมัติ
[DisallowMultipleComponent]
public class BreezWorldFit : MonoBehaviour
{
    Vector3 baseScale;
    Vector2 spriteSize;
    float lastAspect;

    void Awake()
    {
        baseScale = transform.localScale;
        spriteSize = GetComponent<SpriteRenderer>().sprite.bounds.size;
        Apply();
    }

    void Update() => Apply();

    void Apply()
    {
        var cam = Camera.main;
        if (cam == null || !cam.orthographic || Mathf.Approximately(cam.aspect, lastAspect)) return;
        lastAspect = cam.aspect;
        float h = cam.orthographicSize * 2f;
        float k = Mathf.Max(1f, h * cam.aspect / (spriteSize.x * Mathf.Abs(baseScale.x)));
        bool full = spriteSize.y * Mathf.Abs(baseScale.y) >= h * 0.95f;      // ภาพเต็มจอ = ขยายเท่ากันทั้งสองแกน
        transform.localScale = new Vector3(baseScale.x * k, full ? baseScale.y * k : baseScale.y, baseScale.z);
    }
}
