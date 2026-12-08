using UnityEngine;

/// <summary>Nhấp nháy độ trong suốt và co giãn nhẹ, dùng cho lấp lánh.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Twinkle : MonoBehaviour
{
    public float speed = 1.6f;
    [Range(0f, 1f)] public float minAlpha = 0.25f;
    public float scaleAmount = 0.08f;
    [Range(0f, 1f)] public float phase;

    SpriteRenderer _sr;
    Vector3 _baseScale;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _baseScale = transform.localScale;
    }

    void Update()
    {
        float s = 0.5f + 0.5f * Mathf.Sin((Time.time * speed + phase) * Mathf.PI * 2f);
        var c = _sr.color;
        c.a = Mathf.Lerp(minAlpha, 1f, s);
        _sr.color = c;
        transform.localScale = _baseScale * (1f + scaleAmount * (s - 0.5f));
    }
}
