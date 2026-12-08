using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tự gắn nút Play ở Home để vào màn chơi, và cập nhật số vàng trên HUD Home
/// theo số đã lưu (LevelController.Coins). Không cần sửa scene Home.
/// </summary>
public static class LevelLauncher
{
    public const string FirstLevelScene = "Level1";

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

    static void Play() => SceneManager.LoadScene(FirstLevelScene);
}
