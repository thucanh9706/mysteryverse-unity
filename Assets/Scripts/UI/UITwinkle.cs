using UnityEngine;
using UnityEngine.UI;

/// <summary>Nhấp nháy độ trong suốt + co giãn nhẹ cho ảnh UI (lấp lánh).</summary>
[RequireComponent(typeof(Graphic))]
public class UITwinkle : MonoBehaviour
{
    public float speed = 0.8f;
    [Range(0f, 1f)] public float minAlpha = 0.45f;
    public float scaleAmount = 0.06f;
    [Range(0f, 1f)] public float phase;

    Graphic _g;
    Vector3 _baseScale;

    void Awake()
    {
        _g = GetComponent<Graphic>();
        _baseScale = transform.localScale;
    }

    void Update()
    {
        float s = 0.5f + 0.5f * Mathf.Sin((Time.unscaledTime * speed + phase) * Mathf.PI * 2f);
        var c = _g.color;
        c.a = Mathf.Lerp(minAlpha, 1f, s);
        _g.color = c;
        transform.localScale = _baseScale * (1f + scaleAmount * (s - 0.5f));
    }
}
