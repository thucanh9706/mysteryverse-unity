using UnityEngine;

/// <summary>
/// Phóng to giữ tỉ lệ cho khung thiết kế (vd 1825x838) phủ kín vùng tham chiếu (thường là cả màn hình),
/// như "cover": không méo, phần dư bị cắt ở hai mép. Đặt trên một khung con riêng để không đụng hiệu ứng
/// phóng to / thu nhỏ của popup cha.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class UIFitCover : MonoBehaviour
{
    [Tooltip("Kích thước thiết kế gốc (Figma)")]
    public Vector2 designSize = new Vector2(1825f, 838f);
    [Tooltip("Vùng cần phủ kín (để trống = khung cha)")]
    public RectTransform reference;

    RectTransform _rt;

    void OnEnable() { _rt = (RectTransform)transform; Apply(); }

    void LateUpdate() => Apply();

    void Apply()
    {
        if (_rt == null) _rt = (RectTransform)transform;
        var r = reference != null ? reference : _rt.parent as RectTransform;
        if (r == null || designSize.x <= 0 || designSize.y <= 0) return;
        Vector2 size = r.rect.size;
        // không bù scale của khung cha: khi popup chạy hiệu ứng phóng to, nội dung vẫn phóng to theo
        float s = Mathf.Max(size.x / designSize.x, size.y / designSize.y);
        _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0.5f);
        _rt.pivot = new Vector2(0.5f, 0.5f);
        _rt.anchoredPosition = Vector2.zero;
        _rt.sizeDelta = designSize;
        _rt.localScale = new Vector3(s, s, 1f);
    }
}
