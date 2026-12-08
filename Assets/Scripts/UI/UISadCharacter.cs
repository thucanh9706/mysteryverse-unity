using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nhân vật buồn trên màn Thua. Gọi PlaySad() khi màn hiện:
/// giật mình → lắc đầu tiếc nuối → xụ người xuống, sau đó thở dài theo nhịp và rơi nước mắt.
/// Đặt pivot ở chân (0.5, 0) để co giãn trông tự nhiên. Chạy theo thời gian thực (không bị Time.timeScale ảnh hưởng).
/// </summary>
[DisallowMultipleComponent]
public class UISadCharacter : MonoBehaviour
{
    [Header("Vào màn")]
    [Tooltip("Thời gian chờ trước khi bắt đầu (để popup nảy xong)")]
    public float startDelay = 0.25f;
    public float shakeAngle = 7f;

    [Header("Đứng buồn")]
    [Tooltip("Mức xụ người: (giãn ngang, co dọc)")]
    public Vector2 slump = new Vector2(0.035f, 0.06f);
    public float leanAngle = -3.5f;
    public float breathSpeed = 0.4f;
    [Tooltip("Khoảng nghỉ giữa 2 lần thở dài (giây, min-max)")]
    public Vector2 sighInterval = new Vector2(2.8f, 4.5f);

    [Header("Nước mắt")]
    public Sprite tearSprite;
    [Tooltip("Vị trí 2 mắt, tính từ pivot (chân) của nhân vật")]
    public Vector2[] eyes = { new Vector2(-37, 138), new Vector2(10, 138) };
    public Vector2 tearSize = new Vector2(20, 28);
    public Vector2 tearInterval = new Vector2(0.9f, 1.6f);

    enum Phase { Idle, Gasp, Shake, Slump, Sad }

    RectTransform _rt;
    Vector2 _basePos;
    Vector3 _baseScale;
    bool _cached;
    Phase _phase = Phase.Idle;
    float _t, _sighT = -1f, _sighWait, _tearWait;
    int _nextEye;

    class Tear { public RectTransform rt; public Image img; public Vector2 v; public float life; }
    readonly List<Tear> _tears = new List<Tear>();
    readonly Stack<Tear> _pool = new Stack<Tear>();

    void Cache()
    {
        if (_cached) return;
        _rt = (RectTransform)transform;
        _basePos = _rt.anchoredPosition;
        _baseScale = _rt.localScale;
        _cached = true;
    }

    void Awake() => Cache();

    void OnDisable()
    {
        if (!_cached) return;
        _rt.anchoredPosition = _basePos;
        _rt.localScale = _baseScale;
        _rt.localRotation = Quaternion.identity;
        foreach (var t in _tears) { t.rt.gameObject.SetActive(false); _pool.Push(t); }
        _tears.Clear();
        _phase = Phase.Idle;
    }

    /// <summary>Bắt đầu chuỗi động tác buồn từ đầu.</summary>
    public void PlaySad()
    {
        Cache();
        _phase = Phase.Gasp;
        _t = -startDelay;
        _sighT = -1f;
        _sighWait = Random.Range(sighInterval.x, sighInterval.y);
        _tearWait = 0.2f;
    }

    void Update()
    {
        if (_phase == Phase.Idle) return;
        float dt = Time.unscaledDeltaTime;
        _t += dt;

        Vector2 pos = _basePos;
        Vector2 scl = Vector2.one;
        float rot = 0f;
        float k;

        switch (_phase)
        {
            case Phase.Gasp: // giật mình: vươn cao lên nhanh rồi hạ xuống
                if (_t < 0f) break;
                k = _t / 0.32f;
                {
                    float up = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);
                    scl = new Vector2(1f - 0.04f * up, 1f + 0.07f * up);
                    pos.y += 10f * up;
                }
                if (k >= 1f) Next(Phase.Shake);
                break;

            case Phase.Shake: // lắc đầu tiếc nuối 3 lần, chậm dần
                k = _t / 0.9f;
                rot = shakeAngle * Mathf.Sin(k * Mathf.PI * 6f) * (1f - k);
                if (k >= 1f) Next(Phase.Slump);
                break;

            case Phase.Slump: // xụ người, nghiêng đầu cúi xuống
                k = Mathf.Clamp01(_t / 0.55f);
                float e = EaseOutBack(k);
                scl = new Vector2(1f + slump.x * e, 1f - slump.y * e);
                rot = leanAngle * e;
                if (k >= 1f) Next(Phase.Sad);
                break;

            case Phase.Sad:
                SadPose(dt, ref pos, ref scl, ref rot);
                break;
        }

        _rt.anchoredPosition = pos;
        _rt.localRotation = Quaternion.Euler(0f, 0f, rot);
        _rt.localScale = new Vector3(_baseScale.x * scl.x, _baseScale.y * scl.y, _baseScale.z);

        if (_phase == Phase.Slump || _phase == Phase.Sad) UpdateTears(dt);
    }

    void Next(Phase p) { _phase = p; _t = 0f; }

    void SadPose(float dt, ref Vector2 pos, ref Vector2 scl, ref float rot)
    {
        // thở nặng nề
        float b = Mathf.Sin(_t * breathSpeed * Mathf.PI * 2f);
        float sx = slump.x + 0.006f * b, sy = slump.y - 0.012f * b;
        float r = leanAngle + 0.8f * b;

        // thở dài: hít vào (ưỡn lên) rồi thở ra (xụ sâu hơn, lắc nhẹ)
        if (_sighT < 0f)
        {
            _sighWait -= dt;
            if (_sighWait <= 0f) _sighT = 0f;
        }
        else
        {
            _sighT += dt / 1.4f;
            float u = _sighT;
            if (u >= 1f) { _sighT = -1f; _sighWait = Random.Range(sighInterval.x, sighInterval.y); }
            else if (u < 0.35f)
            {
                float a = Mathf.Sin(u / 0.35f * Mathf.PI * 0.5f);
                sy -= 0.05f * a; sx -= 0.015f * a; pos.y += 6f * a;
            }
            else
            {
                float a = Mathf.Cos((u - 0.35f) / 0.65f * Mathf.PI * 0.5f);   // 1 → 0
                float drop = Mathf.Sin((u - 0.35f) / 0.65f * Mathf.PI);       // xụ sâu ở giữa
                sy += -0.05f * a + 0.03f * drop; sx += -0.015f * a + 0.012f * drop;
                pos.y += 6f * a;
                r += -2.5f * drop + 1.5f * Mathf.Sin(u * Mathf.PI * 4f) * drop;
            }
        }

        scl = new Vector2(1f + sx, 1f - sy);
        rot = r;
    }

    // ---------- Nước mắt ----------
    void UpdateTears(float dt)
    {
        if (tearSprite != null && eyes != null && eyes.Length > 0)
        {
            _tearWait -= dt;
            if (_tearWait <= 0f)
            {
                _tearWait = Random.Range(tearInterval.x, tearInterval.y);
                SpawnTear(eyes[_nextEye++ % eyes.Length]);
            }
        }

        for (int i = _tears.Count - 1; i >= 0; i--)
        {
            var t = _tears[i];
            t.life += dt;
            // lớn dần ở khóe mắt rồi rơi xuống
            if (t.life < 0.35f)
            {
                float g = t.life / 0.35f;
                t.rt.localScale = Vector3.one * Mathf.Lerp(0.2f, 1f, g);
            }
            else
            {
                t.v.y -= 900f * dt;
                t.rt.anchoredPosition += t.v * dt;
                t.rt.localScale = new Vector3(0.9f, 1.15f, 1f);
            }
            float a = t.life > 0.9f ? Mathf.Clamp01(1f - (t.life - 0.9f) / 0.3f) : 1f;
            t.img.color = new Color(1f, 1f, 1f, a * 0.95f);
            if (t.life > 1.2f)
            {
                t.rt.gameObject.SetActive(false);
                _tears.RemoveAt(i);
                _pool.Push(t);
            }
        }
    }

    void SpawnTear(Vector2 eye)
    {
        var parent = _rt.parent as RectTransform;
        if (parent == null) return;
        Tear t = _pool.Count > 0 ? _pool.Pop() : null;
        if (t == null)
        {
            var go = new GameObject("Tear", typeof(RectTransform), typeof(Image));
            t = new Tear { rt = (RectTransform)go.transform, img = go.GetComponent<Image>() };
            t.rt.SetParent(parent, false);
            t.img.sprite = tearSprite;
            t.img.raycastTarget = false;
            t.rt.sizeDelta = tearSize;
            t.rt.pivot = new Vector2(0.5f, 0.75f);
        }
        t.rt.gameObject.SetActive(true);
        t.rt.SetSiblingIndex(_rt.GetSiblingIndex() + 1);
        t.rt.anchorMin = t.rt.anchorMax = _rt.anchorMin;
        // vị trí mắt theo dáng hiện tại của nhân vật (có xụ, nghiêng)
        Vector3 world = _rt.TransformPoint(new Vector3(eye.x, eye.y, 0f));   // toạ độ local tính từ pivot (chân)
        t.rt.position = world;
        t.v = new Vector2(Random.Range(-25f, 25f), 40f);
        t.life = 0f;
        t.rt.localScale = Vector3.one * 0.2f;
        _tears.Add(t);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}
