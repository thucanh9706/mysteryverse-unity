using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Vuốt ngang theo trang: thả tay là tự trượt khớp vào trang gần nhất
/// (vuốt nhanh thì sang trang kế tiếp). Gắn cùng object có ScrollRect.
/// </summary>
[RequireComponent(typeof(ScrollRect))]
public class UIPageSnap : MonoBehaviour, IBeginDragHandler, IEndDragHandler
{
    [Tooltip("Độ rộng 1 trang (đơn vị UI)")]
    public float pageWidth = 963f;
    public int pageCount = 2;
    public float snapSpeed = 12f;
    [Tooltip("Vuốt nhanh hơn mức này thì sang trang kế")]
    public float flickVelocity = 600f;

    ScrollRect _scroll;
    int _page;
    bool _dragging;

    public int Page => _page;

    void Awake()
    {
        _scroll = GetComponent<ScrollRect>();
        _scroll.horizontal = true;
        _scroll.vertical = false;
    }

    void OnEnable()
    {
        _page = 0;
        if (_scroll == null) _scroll = GetComponent<ScrollRect>();
        if (_scroll.content != null) _scroll.content.anchoredPosition = new Vector2(0f, _scroll.content.anchoredPosition.y);
    }

    public void OnBeginDrag(PointerEventData e) => _dragging = true;

    public void OnEndDrag(PointerEventData e)
    {
        _dragging = false;
        float x = -_scroll.content.anchoredPosition.x;
        float v = _scroll.velocity.x;
        int target = Mathf.RoundToInt(x / pageWidth);
        if (v < -flickVelocity) target = Mathf.FloorToInt(x / pageWidth) + 1;
        else if (v > flickVelocity) target = Mathf.CeilToInt(x / pageWidth) - 1;
        GoTo(target);
    }

    public void GoTo(int page)
    {
        _page = Mathf.Clamp(page, 0, pageCount - 1);
        _scroll.StopMovement();
    }

    public void Next() => GoTo(_page + 1);
    public void Prev() => GoTo(_page - 1);

    void LateUpdate()
    {
        if (_dragging || _scroll.content == null) return;
        var p = _scroll.content.anchoredPosition;
        float target = -_page * pageWidth;
        p.x = Mathf.Lerp(p.x, target, 1f - Mathf.Exp(-snapSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(p.x - target) < 0.5f) p.x = target;
        _scroll.content.anchoredPosition = p;
        _scroll.velocity = Vector2.zero;
    }
}
