using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Chạm/click vào nhân vật có Collider2D để kích hoạt HomeElement.Tap().</summary>
public class HomeTapInput : MonoBehaviour
{
    Camera _cam;

    void Awake() => _cam = Camera.main;

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame || _cam == null) return;
        // Bỏ qua khi đang bấm vào nút UI (HUD)
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && es.IsPointerOverGameObject()) return;

        Vector2 world = _cam.ScreenToWorldPoint(pointer.position.ReadValue());
        var hits = Physics2D.OverlapPointAll(world);
        HomeElement best = null;
        int bestOrder = int.MinValue;
        foreach (var h in hits)
        {
            var el = h.GetComponentInParent<HomeElement>();
            var sr = h.GetComponent<SpriteRenderer>();
            int order = sr ? sr.sortingOrder : 0;
            if (el != null && el.tappable && order > bestOrder) { best = el; bestOrder = order; }
        }
        if (best != null) best.Tap();
    }
}
