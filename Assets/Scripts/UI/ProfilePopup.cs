using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup Profile: chọn ảnh đại diện (dấu tích xanh), sửa tên (nút bút chì), nút tích xanh để lưu và đóng.
/// </summary>
[RequireComponent(typeof(UIPopup))]
public class ProfilePopup : MonoBehaviour
{
    [Serializable]
    public class Cell
    {
        public Button button;
        public Image ring;
        public GameObject badge;
    }

    public ProfileHud hud;
    public Cell[] cells;
    public Sprite ringNormal;
    public Sprite ringSelected;
    public Image bigAvatar;
    public Text levelText;
    public InputField nameInput;
    public Button editNameButton;
    public Button confirmButton;
    public Button closeButton;

    int _selected;
    UIPopup _popup;

    void Awake()
    {
        _popup = GetComponent<UIPopup>();
        for (int i = 0; i < cells.Length; i++)
        {
            int idx = i;
            if (cells[i].button != null) cells[i].button.onClick.AddListener(() => Select(idx));
        }
        if (editNameButton != null) editNameButton.onClick.AddListener(EditName);
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        if (closeButton != null) closeButton.onClick.AddListener(() => _popup.Close());
    }

    void OnEnable()
    {
        if (hud == null) return;
        _selected = hud.AvatarIndex;
        if (levelText != null) levelText.text = "Level: " + hud.Level;
        if (nameInput != null)
        {
            nameInput.text = hud.PlayerName;
            nameInput.interactable = true;
        }
        Refresh();
    }

    public void Select(int index)
    {
        _selected = Mathf.Clamp(index, 0, cells.Length - 1);
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            bool on = i == _selected;
            if (cells[i].ring != null) cells[i].ring.sprite = on ? ringSelected : ringNormal;
            if (cells[i].badge != null) cells[i].badge.SetActive(on);
        }
        if (bigAvatar != null && hud != null && hud.avatars != null && _selected < hud.avatars.Length)
            bigAvatar.sprite = hud.avatars[_selected];
    }

    public void EditName()
    {
        if (nameInput == null) return;
        nameInput.interactable = true;
        nameInput.Select();
        nameInput.ActivateInputField();
    }

    public void Confirm()
    {
        if (hud != null) hud.Save(_selected, nameInput != null ? nameInput.text : null);
        _popup.Close();
    }
}
