using UnityEngine;

/// <summary>
/// Phập phồng nhẹ (vd hộp quà ở màn Event): to ra rồi về đúng kích thước gốc, lặp lại.
/// Không bao giờ nhỏ hơn kích thước gốc. Chạy theo thời gian thật (không bị pause).
/// </summary>
public class UIPulse : MonoBehaviour
{
    [Tooltip("To thêm tối đa (0.06 = 6%)")]
    public float amount = 0.06f;
    [Tooltip("Số nhịp mỗi giây")]
    public float speed = 1.2f;
    [Tooltip("Lệch nhịp (giây) để nhiều vật không phồng cùng lúc")]
    public float phase;
    [Tooltip("Lắc nhẹ theo nhịp (độ). 0 = không lắc")]
    public float wobble = 0f;

    Vector3 _base;
    bool _cached;

    void OnEnable()
    {
        if (!_cached) { _base = transform.localScale; _cached = true; }
    }

    void OnDisable()
    {
        if (!_cached) return;
        transform.localScale = _base;
        transform.localRotation = Quaternion.identity;
    }

    void Update()
    {
        float t = (Time.unscaledTime + phase) * speed * Mathf.PI * 2f;
        float k = 0.5f - 0.5f * Mathf.Cos(t);              // 0..1..0, mượt ở hai đầu
        transform.localScale = _base * (1f + amount * k);
        if (wobble != 0f) transform.localRotation = Quaternion.Euler(0, 0, wobble * Mathf.Sin(t * 0.5f));
    }
}
