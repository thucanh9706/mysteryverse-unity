using UnityEngine;

/// <summary>
/// Dây đèn nháy theo thứ tự màu (event Giáng sinh): bật lần lượt từng nhóm màu rồi tắt hết một nhịp, lặp lại.
/// Chạy theo Time.time nên nhiều dây đèn (mái chuồng + trong khung cửa sổ) nháy cùng nhịp.
/// </summary>
public class BlinkLights : MonoBehaviour
{
    public SpriteRenderer[] lights;
    [Tooltip("Màu của từng bóng: chỉ số trong palette")]
    public int[] colorIndex;
    public Color[] palette =
    {
        new Color(1f, 0.85f, 0.2f),   // vàng
        new Color(1f, 1f, 1f),        // trắng
        new Color(1f, 0.25f, 0.2f),   // đỏ
        new Color(0.3f, 0.6f, 1f),    // xanh
    };
    public float stepTime = 0.6f;
    public float pauseTime = 1.1f;
    [Range(0, 1)] public float offAlpha = 0.18f;

    Vector3[] _scale;

    void Awake()
    {
        _scale = new Vector3[lights.Length];
        for (int i = 0; i < lights.Length; i++) _scale[i] = lights[i] ? lights[i].transform.localScale : Vector3.one;
    }

    void Update()
    {
        int n = palette.Length;
        float cycle = n * stepTime + pauseTime;
        float t = Time.time % cycle;
        int on = t < n * stepTime ? (int)(t / stepTime) : -1;
        float k = on >= 0 ? (t - on * stepTime) / stepTime : 0;
        float pulse = 1f + 0.25f * Mathf.Sin(k * Mathf.PI);
        for (int i = 0; i < lights.Length; i++)
        {
            var sr = lights[i];
            if (!sr) continue;
            int ci = colorIndex != null && i < colorIndex.Length ? colorIndex[i] : 0;
            var c = palette[Mathf.Clamp(ci, 0, n - 1)];
            bool lit = ci == on;
            c.a = lit ? 1f : offAlpha;
            sr.color = c;
            sr.transform.localScale = lit ? _scale[i] * pulse : _scale[i];
        }
    }
}
