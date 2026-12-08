using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Collection: 2 mục lớn (Characters & Pets / Stamps). Trong Characters & Pets có 2 bookmark bên mép sách
/// (Char / Pet) để đổi trang. Lưới 15 ô / trang, phân trang, chọn ô để xem chi tiết.
/// </summary>
public class CollectionScreen : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public string id;
        [Tooltip("Tên hiện trên bảng tên (vd Peter, Miu, Level 1)")]
        public string displayName;
        public Sprite icon;          // ảnh trong ô
        public Sprite detail;        // ảnh lớn bên trái (để trống = dùng icon)
        [TextArea] public string description;
        public bool locked;
        public Sprite lockedArt;     // ô khoá (nền + bóng + ổ khoá)
        public bool empty;           // ô trống (chưa có hình)
        [Tooltip("Vị trí ảnh trong ô (x, y từ góc trên-trái ô 118x118), theo Figma")]
        public Rect iconRect = new Rect(0, 0, 118, 118);
        [Tooltip("Vị trí ảnh lớn (toạ độ Figma của khung 1825x838)")]
        public Rect detailRect;
    }

    [Serializable]
    public class Category
    {
        public string name = "Characters";
        [Tooltip("Kiểu tem: ô không có nền, chỉ hiện nền vàng khi được chọn; ẩn đế đứng")]
        public bool stampStyle;
        public Entry[] entries;
    }

    [Serializable]
    public class Slot
    {
        public Button button;
        public Image background;
        public Image icon;
        public Image border;
    }

    public Category[] categories;
    public Slot[] slots;
    public Sprite slotNormal;
    public Sprite slotSelected;
    public Sprite borderNormal;
    public Sprite borderSelected;
    public Image detailImage;
    public Text description;
    [Tooltip("Chữ tên trên bảng tên (dưới ảnh lớn)")]
    public Text nameLabel;
    public Text pageLabel;
    public Button prevButton;
    public Button nextButton;
    [Tooltip("Tab lớn: 0 = Characters & Pets, 1 = Stamps")]
    public UITabGroup tabs;
    [Tooltip("Bookmark bên mép sách: 0 = Characters, 1 = Pets")]
    public UITabGroup subTabs;
    [Tooltip("Index category của mục Stamps")]
    public int stampsCategory = 2;
    public Image bookImage;
    public Sprite bookDefault;
    [Tooltip("Ảnh sách không có bookmark (dùng cho mục Stamps)")]
    public Sprite bookNoTabs;
    public GameObject standingMat;

    int _cat, _page, _selected;

    int PageCount => Mathf.Max(1, Mathf.CeilToInt(Cur.entries.Length / (float)slots.Length));
    Category Cur => categories[Mathf.Clamp(_cat, 0, categories.Length - 1)];

    UnityEngine.Events.UnityAction<int> _onTab;
    UnityEngine.Events.UnityAction[] _slotActions;
    UnityEngine.Events.UnityAction _prev, _next;

    // Gắn listener trong OnEnable / gỡ trong OnDisable để luôn đúng kể cả khi tắt reload domain/scene.
    void OnEnable()
    {
        if (_onTab == null) _onTab = _ => SetCategory(ResolveCategory());
        if (_prev == null) _prev = () => SetPage(_page - 1);
        if (_next == null) _next = () => SetPage(_page + 1);
        if (_slotActions == null || _slotActions.Length != slots.Length)
        {
            _slotActions = new UnityEngine.Events.UnityAction[slots.Length];
            for (int i = 0; i < slots.Length; i++) { int idx = i; _slotActions[i] = () => OnSlot(idx); }
        }
        for (int i = 0; i < slots.Length; i++) if (slots[i].button != null) { slots[i].button.onClick.RemoveListener(_slotActions[i]); slots[i].button.onClick.AddListener(_slotActions[i]); }
        if (prevButton != null) { prevButton.onClick.RemoveListener(_prev); prevButton.onClick.AddListener(_prev); }
        if (nextButton != null) { nextButton.onClick.RemoveListener(_next); nextButton.onClick.AddListener(_next); }
        if (tabs != null) { tabs.onTabChanged.RemoveListener(_onTab); tabs.onTabChanged.AddListener(_onTab); }
        if (subTabs != null) { subTabs.onTabChanged.RemoveListener(_onTab); subTabs.onTabChanged.AddListener(_onTab); }
        _cat = ResolveCategory();
        Refresh();
    }

    void OnDisable()
    {
        if (_slotActions != null) for (int i = 0; i < slots.Length && i < _slotActions.Length; i++) if (slots[i].button != null) slots[i].button.onClick.RemoveListener(_slotActions[i]);
        if (prevButton != null && _prev != null) prevButton.onClick.RemoveListener(_prev);
        if (nextButton != null && _next != null) nextButton.onClick.RemoveListener(_next);
        if (_onTab != null)
        {
            if (tabs != null) tabs.onTabChanged.RemoveListener(_onTab);
            // subTabs không gỡ ở đây: nó bị ẩn khi ở mục Stamps nhưng màn vẫn mở
        }
    }

    /// <summary>Tab lớn Stamps -> category tem; Characters & Pets -> theo bookmark đang chọn.</summary>
    int ResolveCategory()
    {
        bool stamps = tabs != null && tabs.selected == 1;
        if (subTabs != null) subTabs.gameObject.SetActive(!stamps);
        if (stamps) return stampsCategory;
        return subTabs != null ? subTabs.selected : (tabs != null ? tabs.selected : 0);
    }

    public void SetCategory(int c)
    {
        _cat = c; _page = 0; _selected = 0;
        Refresh();
    }

    public void SetPage(int p)
    {
        int clamped = Mathf.Clamp(p, 0, PageCount - 1);
        if (clamped == _page) return; // đang ở trang đầu/cuối thì không làm gì
        _page = clamped;
        Refresh();
    }

    void OnSlot(int slotIndex)
    {
        int i = _page * slots.Length + slotIndex;
        if (i >= Cur.entries.Length) return;
        var e = Cur.entries[i];
        if (e.locked || e.empty) return;
        _selected = i;
        Refresh();
    }

    void Refresh()
    {
        if (categories == null || categories.Length == 0) return;
        var list = Cur.entries;
        for (int s = 0; s < slots.Length; s++)
        {
            int i = _page * slots.Length + s;
            var slot = slots[s];
            Entry e = i < list.Length ? list[i] : null;
            bool locked = e == null || e.locked;
            var mask = slot.icon != null && slot.icon.transform.parent != null ? slot.icon.transform.parent.GetComponent<Mask>() : null;
            if (mask != null)
            {
                mask.enabled = !Cur.stampStyle;
                var maskGraphic = mask.GetComponent<Graphic>();
                if (maskGraphic != null) maskGraphic.enabled = !Cur.stampStyle; // không để lộ hình mask trắng
            }
            if (locked)
            {
                slot.background.enabled = true;
                slot.background.color = Color.white;
                slot.background.sprite = e != null && e.lockedArt != null ? e.lockedArt : LockedFallback(s);
                slot.icon.enabled = false;
            }
            else
            {
                slot.background.sprite = i == _selected ? slotSelected : slotNormal;
                // Kiểu tem: không ẩn nền (nền là vùng nhận chạm), chỉ làm trong suốt khi chưa chọn
                slot.background.enabled = true;
                slot.background.color = (!Cur.stampStyle || i == _selected) ? Color.white : new Color(1f, 1f, 1f, 0f);
                slot.icon.enabled = !e.empty && e.icon != null;
                slot.icon.sprite = e.icon;
                if (e.iconRect.width > 0) Place(slot.icon.rectTransform, e.iconRect);
            }
            if (slot.border != null)
            {
                slot.border.enabled = !locked && !Cur.stampStyle;
                slot.border.sprite = !locked && i == _selected ? borderSelected : borderNormal;
            }
            if (slot.button != null) slot.button.interactable = !locked && !(e != null && e.empty);
        }

        if (_selected < list.Length && !list[_selected].locked)
        {
            var sel = list[_selected];
            if (detailImage != null)
            {
                detailImage.sprite = sel.detail != null ? sel.detail : sel.icon;
                detailImage.preserveAspect = true;
                if (sel.detailRect.width > 0) PlaceFigma(detailImage.rectTransform, sel.detailRect);
            }
            if (description != null) description.text = sel.description;
            if (nameLabel != null) nameLabel.text = sel.displayName ?? "";
        }
        if (standingMat != null) standingMat.SetActive(!Cur.stampStyle);
        if (bookImage != null && bookNoTabs != null && bookDefault != null) bookImage.sprite = Cur.stampStyle ? bookNoTabs : bookDefault;
        if (pageLabel != null) pageLabel.text = (_page + 1) + "/" + PageCount;
        SetArrow(prevButton, _page > 0);
        SetArrow(nextButton, _page < PageCount - 1);
    }

    /// <summary>Hết trang thì làm mờ nút và không cho bấm.</summary>
    static void SetArrow(Button b, bool on)
    {
        if (b == null) return;
        b.interactable = on;
        var g = b.targetGraphic != null ? b.targetGraphic : b.GetComponent<Image>();
        if (g != null) g.color = on ? Color.white : new Color(1f, 1f, 1f, 0.4f);
    }

    static void Place(RectTransform rt, Rect r)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = r.size;
        rt.anchoredPosition = new Vector2(r.x + r.width / 2f, -(r.y + r.height / 2f));
    }

    static void PlaceFigma(RectTransform rt, Rect r) => Place(rt, r);

    Sprite LockedFallback(int slotIndex)
    {
        // dùng lại hình ô khoá của trang đầu theo cột
        var list = Cur.entries;
        for (int i = 0; i < list.Length; i++)
            if (list[i].locked && list[i].lockedArt != null && i % 5 == slotIndex % 5) return list[i].lockedArt;
        return slotNormal;
    }
}
