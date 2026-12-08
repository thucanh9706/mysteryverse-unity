using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Nhóm tab: đổi sprite active/inactive, bật nội dung tương ứng.</summary>
public class UITabGroup : MonoBehaviour
{
    [Serializable]
    public class Tab
    {
        public Button button;
        public Image background;
        public Text label;
        public GameObject page;
        [Tooltip("Sprite riêng cho tab này (để trống = dùng sprite chung)")]
        public Sprite activeOverride;
        public Sprite inactiveOverride;
    }

    public Sprite activeSprite;
    public Sprite inactiveSprite;
    public Color activeLabel = Color.white;
    public Color inactiveLabel = Color.white;
    public Tab[] tabs;
    public int selected;
    public UnityEvent<int> onTabChanged;

    UnityEngine.Events.UnityAction[] _actions;

    void Bind()
    {
        if (_actions == null || _actions.Length != tabs.Length)
        {
            _actions = new UnityEngine.Events.UnityAction[tabs.Length];
            for (int i = 0; i < tabs.Length; i++) { int idx = i; _actions[i] = () => Select(idx); }
        }
        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i].button != null) { tabs[i].button.onClick.RemoveListener(_actions[i]); tabs[i].button.onClick.AddListener(_actions[i]); }
    }

    void OnEnable() { Bind(); Apply(); }

    /// <summary>Đổi tab mà không bắn sự kiện.</summary>
    public void SetSilently(int i) { selected = i; Apply(); }

    public void Select(int i)
    {
        selected = i;
        Apply();
        onTabChanged?.Invoke(i);
    }

    void Apply()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            bool on = i == selected;
            var t = tabs[i];
            if (t.background != null)
            {
                var a = t.activeOverride != null ? t.activeOverride : activeSprite;
                var b = t.inactiveOverride != null ? t.inactiveOverride : inactiveSprite;
                if (a != null && b != null) t.background.sprite = on ? a : b;
            }
            if (t.label != null) t.label.color = on ? activeLabel : inactiveLabel;
            if (t.page != null) t.page.SetActive(on);
        }
    }
}
