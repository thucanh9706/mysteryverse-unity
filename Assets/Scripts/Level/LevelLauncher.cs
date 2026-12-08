using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tự gắn nút Play ở Home để vào màn chơi, và cập nhật số vàng trên HUD Home
/// theo số đã lưu (LevelController.Coins). Không cần sửa scene Home.
/// </summary>
public static class LevelLauncher
{
    public const string FirstLevelScene = "Level1";
    const string CurrentLevelKey = "game_current_level";

    /// <summary>Màn chơi thường đang mở tiếp theo; bỏ qua LevelE* của event.</summary>
    public static int CurrentLevel
    {
        get
        {
            if (PlayerPrefs.HasKey(CurrentLevelKey))
                return Mathf.Max(1, PlayerPrefs.GetInt(CurrentLevelKey, 1));

            // Hỗ trợ người đã qua Level1 trước khi có khóa tiến trình này.
            if (PlayerPrefs.GetInt("cleared_level_1", 0) == 1 &&
                Application.CanStreamedLevelBeLoaded("Level3")) return 3;
            return 1;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += (s, m) => Hook(s);
        Hook(SceneManager.GetActiveScene());
    }

    static void Hook(Scene scene)
    {
        if (scene.name != "Home") return;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var btn in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                if (btn.name == "BtnPlay")
                {
                    btn.onClick.RemoveListener(Play);
                    btn.onClick.AddListener(Play);
                }
            foreach (var cd in root.GetComponentsInChildren<CurrencyDisplay>(true))
                if (cd.name.ToLower().Contains("coin") || (cd.label != null && cd.label.name.ToLower().Contains("coin")))
                    cd.SetValue(LevelController.Coins);
        }
    }

    public static void MarkCompleted(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("Level") || sceneName.StartsWith("LevelE")) return;
        if (!int.TryParse(sceneName.Substring("Level".Length), out int completedLevel)) return;

        int nextLevel = 0;
        for (int level = completedLevel + 1; level <= 999; level++)
        {
            if (Application.CanStreamedLevelBeLoaded("Level" + level))
            {
                nextLevel = level;
                break;
            }
        }

        int progress = Mathf.Max(CurrentLevel, nextLevel > 0 ? nextLevel : completedLevel);
        PlayerPrefs.SetInt(CurrentLevelKey, progress);
        PlayerPrefs.Save();
    }

    static void Play()
    {
        string scene = "Level" + CurrentLevel;
        if (!Application.CanStreamedLevelBeLoaded(scene)) scene = FirstLevelScene;
        SceneManager.LoadScene(scene);
    }
}
