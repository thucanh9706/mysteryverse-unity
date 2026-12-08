using System;
using UnityEngine;

/// <summary>
/// Túi đồ của người chơi: số booster và pet đã có. Lưu bằng PlayerPrefs.
/// Booster id dùng chung cả game: "hint" (Gợi ý), "time" (Thêm 30 giây), "step" (Thêm 1 bước).
/// </summary>
public static class PlayerInventory
{
    public const string Hint = "hint";
    public const string Time = "time";
    public const string Step = "step";

    /// <summary>Gọi mỗi khi số booster hoặc pet thay đổi (để UI cập nhật).</summary>
    public static event Action Changed;

    const string ItemPrefix = "inv_item_";
    const string PetPrefix = "inv_pet_";

    public static int GetItem(string id) => string.IsNullOrEmpty(id) ? 0 : PlayerPrefs.GetInt(ItemPrefix + id, 0);

    public static void AddItem(string id, int amount)
    {
        if (string.IsNullOrEmpty(id) || amount == 0) return;
        PlayerPrefs.SetInt(ItemPrefix + id, Mathf.Max(0, GetItem(id) + amount));
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    /// <summary>Dùng 1 booster. Trả về false nếu không còn.</summary>
    public static bool UseItem(string id)
    {
        if (GetItem(id) <= 0) return false;
        AddItem(id, -1);
        DailyTaskPopup.AddProgress(DailyTaskPopup.UseBoosters);   // nhiệm vụ hằng ngày "Use 2 boosters"
        return true;
    }

    public static bool HasPet(string id) => !string.IsNullOrEmpty(id) && PlayerPrefs.GetInt(PetPrefix + id, 0) == 1;

    const string CharPrefix = "inv_char_";

    /// <summary>Nhân vật đã mở khoá (nhận khi hoàn thành màn chơi).</summary>
    public static bool HasChar(string id) => !string.IsNullOrEmpty(id) && PlayerPrefs.GetInt(CharPrefix + id, 0) == 1;

    public static void UnlockChar(string id)
    {
        if (string.IsNullOrEmpty(id) || HasChar(id)) return;
        GameAnalytics.CharacterUnlock(id);
        PlayerPrefs.SetInt(CharPrefix + id, 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static void UnlockPet(string id)
    {
        if (string.IsNullOrEmpty(id) || HasPet(id)) return;
        GameAnalytics.PetUnlock(id);
        PlayerPrefs.SetInt(PetPrefix + id, 1);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
