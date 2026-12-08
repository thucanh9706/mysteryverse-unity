using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Túi đồ trong màn chơi (thanh 6 ô dưới đáy). Nhặt đồ thì icon bay từ vật vào ô trống.
/// Kéo icon từ ô thả lên vật trong cảnh để dùng (xem <see cref="LevelInventorySlot"/>).
/// </summary>
public class LevelInventory : MonoBehaviour
{
    [Serializable]
    public class ItemDef
    {
        public string id;
        public Sprite icon;
    }

    public ItemDef[] items;
    public LevelInventorySlot[] slots;
    [Tooltip("Lớp UI để vẽ icon đang bay / đang kéo")]
    public RectTransform flyLayer;
    public float flyTime = 0.45f;

    readonly List<string> _held = new List<string>();

    public event Action Changed;

    public IReadOnlyList<string> Held => _held;
    public bool Has(string id) => _held.Contains(id);

    public Sprite IconOf(string id)
    {
        foreach (var it in items) if (it.id == id) return it.icon;
        return null;
    }

    void Awake()
    {
        for (int i = 0; i < slots.Length; i++) slots[i].Init(this, i);
        Refresh();
    }

    /// <summary>Thêm đồ. fromScreen: vị trí màn hình bắt đầu bay (null = hiện ngay).</summary>
    public void Add(string id, Vector2? fromScreen = null)
    {
        if (string.IsNullOrEmpty(id) || _held.Contains(id) || _held.Count >= slots.Length) return;
        _held.Add(id);
        int slot = _held.Count - 1;
        if (fromScreen.HasValue && flyLayer != null)
        {
            slots[slot].SetIcon(null);
            StartCoroutine(Fly(id, fromScreen.Value, slot));
        }
        else Refresh();
        Changed?.Invoke();
    }

    /// <summary>Bỏ các món cũ, thêm món mới (không bay), ô mới nảy lên.</summary>
    public void Replace(string[] remove, string add)
    {
        foreach (var r in remove) _held.Remove(r);
        if (!_held.Contains(add)) _held.Add(add);
        Refresh();
        var s = SlotOf(add);
        if (s != null) s.Pop();
        Changed?.Invoke();
    }

    public void Remove(string id)
    {
        if (!_held.Remove(id)) return;
        Refresh();
        Changed?.Invoke();
    }

    public string ItemInSlot(int index) => index >= 0 && index < _held.Count ? _held[index] : null;

    public LevelInventorySlot SlotOf(string id)
    {
        int i = _held.IndexOf(id);
        return i >= 0 ? slots[i] : null;
    }

    public void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
            slots[i].SetIcon(i < _held.Count ? IconOf(_held[i]) : null);
    }

    IEnumerator Fly(string id, Vector2 fromScreen, int slot)
    {
        var go = new GameObject("Fly_" + id, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(flyLayer, false);
        var img = go.GetComponent<Image>();
        img.sprite = IconOf(id);
        img.preserveAspect = true;
        img.raycastTarget = false;
        rt.sizeDelta = new Vector2(120, 120);
        rt.position = fromScreen;
        Vector3 start = rt.position;
        var target = slots[slot].IconRect;
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / flyTime;
            float e = 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
            Vector3 end = target.position;
            Vector3 p = Vector3.Lerp(start, end, e);
            p.y += Mathf.Sin(e * Mathf.PI) * 120f * flyLayer.lossyScale.y;   // bay vòng cung
            rt.position = p;
            rt.sizeDelta = Vector2.Lerp(new Vector2(150, 150), target.rect.size, e);
            yield return null;
        }
        Destroy(go);
        Refresh();
        slots[slot].Pop();
    }
}
