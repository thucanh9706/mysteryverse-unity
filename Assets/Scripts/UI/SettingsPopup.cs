using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Popup Setting: bật/tắt Music, Sound, Vibration (lưu PlayerPrefs) + các nút Support/Privacy.</summary>
public class SettingsPopup : MonoBehaviour
{
    [Serializable]
    public class ToggleRow
    {
        public string prefKey = "music";
        public Button button;
        public Image image;
    }

    public Sprite toggleOn;
    public Sprite toggleOff;
    public ToggleRow[] toggles;

    public static event Action<string, bool> OnSettingChanged;

    public static bool Get(string key) => PlayerPrefs.GetInt("setting_" + key, 1) == 1;

    void Awake()
    {
        foreach (var row in toggles)
        {
            var r = row;
            if (r.button != null) r.button.onClick.AddListener(() => Flip(r));
        }
    }

    void OnEnable()
    {
        foreach (var r in toggles) Refresh(r);
    }

    void Flip(ToggleRow r)
    {
        bool v = !Get(r.prefKey);
        PlayerPrefs.SetInt("setting_" + r.prefKey, v ? 1 : 0);
        PlayerPrefs.Save();
        Refresh(r);
        OnSettingChanged?.Invoke(r.prefKey, v);
    }

    void Refresh(ToggleRow r)
    {
        if (r.image == null) return;
        bool on = Get(r.prefKey);
        r.image.sprite = on ? toggleOn : toggleOff;
    }

    [Tooltip("Link mở khi bấm nút Support")]
    public string supportUrl = "https://www.facebook.com/thucanh.tranmai/?locale=vi_VN";

    public void OpenSupport()
    {
        if (!string.IsNullOrEmpty(supportUrl)) Application.OpenURL(supportUrl);   // mở trình duyệt / app Facebook
    }
    public void OpenPrivacy() => Debug.Log("[Settings] Privacy");
}
