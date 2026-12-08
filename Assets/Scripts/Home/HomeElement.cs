using UnityEngine;

/// <summary>
/// Hiệu ứng idle lặp (lắc / nhún / thở / trôi), pop-in khi vào màn và nảy khi chạm.
/// Các giá trị được cộng lên trạng thái gốc của transform, nên đặt object ở đúng vị trí trước.
/// </summary>
[DisallowMultipleComponent]
public class HomeElement : MonoBehaviour
{
    [Header("Idle loop")]
    [Tooltip("Số chu kỳ mỗi giây")]
    public float speed = 0.5f;
    [Tooltip("Lệch pha (0-1) để các object không chuyển động giống hệt nhau")]
    [Range(0f, 1f)] public float phase;
    [Tooltip("Biên độ dịch chuyển (đơn vị world)")]
    public Vector2 moveAmplitude;
    [Tooltip("Dùng |sin| cho trục Y: kiểu nhún bước đi thay vì trôi lên xuống")]
    public bool hop;
    [Tooltip("Biên độ xoay (độ)")]
    public float rotateAmplitude;
    [Tooltip("Biên độ co giãn (tỉ lệ), ví dụ (−0.01, 0.02) = thở")]
    public Vector2 scaleAmplitude;

    [Header("Intro")]
    public bool popIn;
    public float popDelay;
    public float popDuration = 0.5f;

    [Header("Tap")]
    public bool tappable;
    public float tapJump = 0.25f;

    Vector3 _basePos, _baseScale;
    Quaternion _baseRot;
    float _startTime, _tapTime = -100f;
    const float TapDuration = 0.55f;

    void Awake()
    {
        _basePos = transform.localPosition;
        _baseScale = transform.localScale;
        _baseRot = transform.localRotation;
    }

    void OnEnable() => _startTime = Time.time;

    public void Tap()
    {
        if (Time.time - _tapTime > TapDuration * 0.6f) _tapTime = Time.time;
    }

    void Update()
    {
        float a = (Time.time * speed + phase) * Mathf.PI * 2f;
        float s = Mathf.Sin(a);

        Vector3 pos = _basePos;
        pos.x += moveAmplitude.x * Mathf.Sin(a * 0.5f);
        pos.y += moveAmplitude.y * (hop ? Mathf.Abs(s) : s);

        float rot = rotateAmplitude * Mathf.Sin(a + 0.6f);
        Vector3 scl = new Vector3(1f + scaleAmplitude.x * s, 1f + scaleAmplitude.y * s, 1f);

        // Nảy khi chạm: bật lên + bóp dẹt khi chạm đất
        float tt = Time.time - _tapTime;
        if (tt < TapDuration)
        {
            float u = tt / TapDuration;
            pos.y += tapJump * Mathf.Sin(u * Mathf.PI);
            float squash = Mathf.Sin(u * Mathf.PI * 2f) * (1f - u) * 0.12f;
            scl.x *= 1f - squash;
            scl.y *= 1f + squash;
            rot += Mathf.Sin(u * Mathf.PI * 2f) * (1f - u) * 6f;
        }

        float k = 1f;
        if (popIn)
        {
            float u = Mathf.Clamp01((Time.time - _startTime - popDelay) / popDuration);
            k = EaseOutBack(u);
        }

        transform.localPosition = pos;
        transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, rot);
        transform.localScale = Vector3.Scale(_baseScale, scl) * k;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
