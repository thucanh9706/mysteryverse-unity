using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Một ô túi đồ. Kéo icon ra thả lên vật trong cảnh để dùng đồ.</summary>
public class LevelInventorySlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public UnityEngine.UI.Image icon;

    LevelInventory _inv;
    int _index;
    RectTransform _ghost;
    string _dragId;

    public RectTransform IconRect => (RectTransform)icon.transform;
    public int Index => _index;

    public void Init(LevelInventory inv, int index) { _inv = inv; _index = index; }

    public void SetIcon(Sprite s)
    {
        icon.sprite = s;
        icon.enabled = s != null;
        icon.color = Color.white;
    }

    public void Pop() => StartCoroutine(PopRoutine());

    IEnumerator PopRoutine()
    {
        var t = IconRect;
        for (float k = 0; k < 1; k += Time.deltaTime / 0.25f)
        {
            t.localScale = Vector3.one * (1 + Mathf.Sin(k * Mathf.PI) * 0.25f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    LevelInventorySlot SlotUnder(PointerEventData e)
    {
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(e, hits);
        foreach (var h in hits)
        {
            var s = h.gameObject.GetComponentInParent<LevelInventorySlot>();
            if (s != null && s != this) return s;
            if (s == this) return this;
        }
        return null;
    }

    public void OnPointerClick(PointerEventData e)
    {
        var id = _inv.ItemInSlot(_index);
        if (id != null && !e.dragging) LevelController.Instance?.OnSlotTapped(id);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        _dragId = _inv.ItemInSlot(_index);
        if (_dragId == null) return;
        var go = new GameObject("Drag_" + _dragId, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        _ghost = (RectTransform)go.transform;
        _ghost.SetParent(_inv.flyLayer, false);
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = icon.sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        _ghost.sizeDelta = IconRect.rect.size * 1.3f;
        _ghost.position = e.position;
        icon.color = new Color(1, 1, 1, 0.35f);
        LevelController.Instance?.OnDragStarted(_dragId);
    }

    public void OnDrag(PointerEventData e)
    {
        if (_ghost != null) _ghost.position = e.position;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (_ghost != null) Destroy(_ghost.gameObject);
        _ghost = null;
        icon.color = Color.white;
        if (_dragId != null)
        {
            // Thả lên một ô khác trong túi -> thử ghép/trộn 2 món
            var target = SlotUnder(e);
            string other = target != null && target != this ? _inv.ItemInSlot(target.Index) : null;
            if (other != null) LevelController.Instance?.OnItemCombined(_dragId, other);
            else if (target == null) LevelController.Instance?.OnItemDropped(_dragId, e.position);
        }
        _dragId = null;
    }
}
