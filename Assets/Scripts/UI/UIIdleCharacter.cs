using UnityEngine;

/// <summary>
/// Nhân vật UI: đứng thở nhẹ, thỉnh thoảng ngẫu nhiên làm 1 động tác (nhảy, nghiêng lắc lư, nhún liên tiếp).
/// Gọi Celebrate() để nhảy mừng (vd khi nhận thưởng). Đặt pivot ở chân để co giãn trông tự nhiên.
/// </summary>
[DisallowMultipleComponent]
public class UIIdleCharacter : MonoBehaviour
{
    [Header("Thở")]
    public float breathSpeed = 0.55f;
    public Vector2 breathScale = new Vector2(-0.008f, 0.018f);

    [Header("Động tác ngẫu nhiên")]
    [Tooltip("Tắt: chỉ đứng thở, chỉ nhảy khi gọi Celebrate()")]
    public bool randomActions = false;
    [Tooltip("Khoảng nghỉ giữa 2 động tác (giây, min-max)")]
    public Vector2 actionInterval = new Vector2(2.5f, 5f);
    public float hopHeight = 28f;
    public float leanAngle = 6f;

    Vector3 _basePos, _baseScale;
    Quaternion _baseRot;
    bool _cached;
    float _wait, _t = -1f, _dur;
    int _action;

    void Cache()
    {
        if (_cached) return;
        _basePos = transform.localPosition;
        _baseScale = transform.localScale;
        _baseRot = transform.localRotation;
        _cached = true;
    }

    void Awake() => Cache();

    void OnEnable()
    {
        Cache();
        _t = -1f;
        _wait = Random.Range(1f, actionInterval.y);
    }

    void OnDisable()
    {
        if (!_cached) return;
        transform.localPosition = _basePos;
        transform.localScale = _baseScale;
        transform.localRotation = _baseRot;
    }

    /// <summary>Nhảy mừng (ngắt động tác đang làm).</summary>
    public void Celebrate() => Play(3);

    void Play(int a)
    {
        _action = a;
        _t = 0f;
        _dur = a == 0 ? 0.65f : a == 1 ? 1.2f : a == 2 ? 0.9f : 1.0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float s = Mathf.Sin(Time.unscaledTime * breathSpeed * Mathf.PI * 2f);
        Vector3 pos = _basePos;
        Vector3 scl = new Vector3(1f + breathScale.x * s, 1f + breathScale.y * s, 1f);
        float rot = 0f;

        if (_t < 0f)
        {
            _wait -= dt;
            if (randomActions && _wait <= 0f) Play(Random.Range(0, 3));
        }
        else
        {
            _t += dt;
            float u = _t / _dur;
            if (u >= 1f)
            {
                _t = -1f;
                _wait = Random.Range(actionInterval.x, actionInterval.y);
            }
            else Apply(u, ref pos, ref scl, ref rot);
        }

        transform.localPosition = pos;
        transform.localRotation = _baseRot * Quaternion.Euler(0f, 0f, rot);
        transform.localScale = Vector3.Scale(_baseScale, scl);
    }

    void Apply(float u, ref Vector3 pos, ref Vector3 scl, ref float rot)
    {
        switch (_action)
        {
            case 0: // nhảy: lấy đà (bóp dẹt) -> bật lên -> tiếp đất (bóp dẹt)
            {
                float squash = 0f;
                if (u < 0.18f) squash = Mathf.Sin(u / 0.18f * Mathf.PI) * 0.08f;
                else if (u > 0.82f) squash = Mathf.Sin((u - 0.82f) / 0.18f * Mathf.PI) * 0.07f;
                else
                {
                    float k = (u - 0.18f) / 0.64f;
                    pos.y += hopHeight * Mathf.Sin(k * Mathf.PI);
                    squash = -0.05f * Mathf.Sin(k * Mathf.PI); // kéo dài khi bay
                }
                scl.x *= 1f + squash; scl.y *= 1f - squash;
                break;
            }
            case 1: // nghiêng lắc lư qua lại
                rot = leanAngle * Mathf.Sin(u * Mathf.PI * 2f) * Mathf.Sin(u * Mathf.PI);
                break;
            case 2: // nhún liên tiếp 3 cái
            {
                float b = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));
                pos.y += hopHeight * 0.4f * b * (1f - 0.3f * u);
                float sq = (1f - b) * 0.05f * (1f - u);
                scl.x *= 1f + sq; scl.y *= 1f - sq;
                break;
            }
            default: // nhảy mừng: nhảy cao, lắc vui, phồng to nhẹ
            {
                pos.y += hopHeight * 1.6f * Mathf.Sin(u * Mathf.PI);
                rot = 8f * Mathf.Sin(u * Mathf.PI * 4f) * (1f - u);
                float pop = 0.08f * Mathf.Sin(u * Mathf.PI);
                scl.x *= 1f + pop; scl.y *= 1f + pop;
                break;
            }
        }
    }
}
