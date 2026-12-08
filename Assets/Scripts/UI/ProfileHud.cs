using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ảnh đại diện + tên người chơi trên Home. Đọc từ PlayerPrefs khi vào màn, ProfilePopup gọi Apply() sau khi đổi.
/// </summary>
public class ProfileHud : MonoBehaviour
{
    public const string AvatarKey = "profile_avatar";
    public const string NameKey = "profile_name";

    public Image avatar;
    public Text nameText;
    public Text levelText;
    [Tooltip("Chữ LEVEL trên nút Play")]
    public Text playLevelText;
    [Tooltip("Ảnh đại diện tròn, theo thứ tự ô trong popup Profile")]
    public Sprite[] avatars;
    public string defaultName = "Tomata";

    public int AvatarIndex => Mathf.Clamp(PlayerPrefs.GetInt(AvatarKey, 0), 0, Mathf.Max(0, avatars.Length - 1));
    public string PlayerName => PlayerPrefs.GetString(NameKey, defaultName);

    public int Level
    {
        get
        {
            if (levelText == null) return 1;
            var digits = System.Text.RegularExpressions.Regex.Match(levelText.text, @"\d+").Value;
            return int.TryParse(digits, out var lv) ? lv : 1;
        }
    }

    void Start() => Apply();

    public void Apply()
    {
        if (nameText != null) nameText.text = PlayerName;
        // Play hiển thị màn chơi tiếp theo, không dùng cấp tài khoản ở profile (vd Lv. 97).
        // Chỉ đổi nội dung chữ để giữ nguyên font, cỡ chữ và căn chỉnh trong scene.
        if (playLevelText != null) playLevelText.text = "LEVEL " + LevelLauncher.CurrentLevel;
        // chỉ thay ảnh khi người chơi đã chọn (giữ ảnh gốc của HUD cho lần đầu)
        if (avatar != null && avatars != null && avatars.Length > 0 && PlayerPrefs.HasKey(AvatarKey))
            avatar.sprite = avatars[AvatarIndex];
    }

    public void Save(int avatarIndex, string playerName)
    {
        PlayerPrefs.SetInt(AvatarKey, avatarIndex);
        if (!string.IsNullOrWhiteSpace(playerName)) PlayerPrefs.SetString(NameKey, playerName.Trim());
        PlayerPrefs.Save();
        Apply();
    }
}
