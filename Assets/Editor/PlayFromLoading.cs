using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Bấm Play luôn bắt đầu từ scene Loading (scene đầu tiên trong Build Settings),
/// dù đang mở scene nào. Bật/tắt ở menu Tools > Play From Loading.
/// </summary>
[InitializeOnLoad]
public static class PlayFromLoading
{
    const string Menu = "Tools/Play From Loading";
    const string Key = "PlayFromLoading.Enabled";
    const string ScenePath = "Assets/Scenes/Loading.unity";

    static PlayFromLoading() => EditorApplication.delayCall += Apply;

    static bool Enabled
    {
        get => EditorPrefs.GetBool(Key, true);
        set => EditorPrefs.SetBool(Key, value);
    }

    [MenuItem(Menu)]
    static void Toggle() { Enabled = !Enabled; Apply(); }

    [MenuItem(Menu, true)]
    static bool ToggleValidate() { Menu.ToString(); UnityEditor.Menu.SetChecked(Menu, Enabled); return true; }

    public static void Apply()
    {
        // Đang chạy test Thắng/Thua (Tools > Test) thì để vào thẳng Level1
        if (!string.IsNullOrEmpty(SessionState.GetString(LevelTestMenu.PendingKey, ""))) return;
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) : null;
    }
}
