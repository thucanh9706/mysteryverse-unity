using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu Tools > Test: thử nhanh màn Thắng / Thua.
/// - Đang Play trong màn chơi: ép thắng / thua ngay.
/// - Chưa Play: vào thẳng Level1 (bỏ qua Loading, Home) rồi tự thắng / thua sau ~1 giây.
/// Phím tắt: Ctrl+Shift+W (thắng), Ctrl+Shift+L (thua). Trong lúc chơi còn có phím W / L / R (LevelDebugTester).
/// </summary>
[InitializeOnLoad]
public static class LevelTestMenu
{
    public const string PendingKey = "LevelTest.Pending";
    const string LevelScene = "Assets/Scenes/Level1.unity";
    static double _since;

    static LevelTestMenu()
    {
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    [MenuItem("Tools/Win Lose/Thắng màn %#w", false, 0)]
    static void TestWin() => Run("win");

    [MenuItem("Tools/Win Lose/Thắng + nhân vật mới", false, 1)]
    static void TestWinChar() => Run("win_char");

    [MenuItem("Tools/Win Lose/Thắng + pet mới", false, 2)]
    static void TestWinPet() => Run("win_pet");

    [MenuItem("Tools/Win Lose/Thua màn %#l", false, 20)]
    static void TestLose() => Run("lose");

    [MenuItem("Tools/Level 3/Chơi Level 3", false, 0)]
    static void PlayLevel3()
    {
        if (EditorApplication.isPlaying) { SceneManager.LoadScene("Level3"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Level3.unity");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("Tools/Test/Chơi Event 7", false, 1)]
    static void PlayEvent7()
    {
        if (EditorApplication.isPlaying) { SceneManager.LoadScene("LevelE7"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/LevelE7.unity");
        EditorApplication.EnterPlaymode();
    }

    static void Run(string action)
    {
        if (EditorApplication.isPlaying)
        {
            if (LevelController.Instance != null) { Fire(action); return; }
            // đang ở Loading / Home: vào Level1 rồi bắn
            SessionState.SetString(PendingKey, action);
            SceneManager.LoadScene("Level1");
            StartWaiting();
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetString(PendingKey, action);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelScene);
        EditorApplication.EnterPlaymode();
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && !string.IsNullOrEmpty(SessionState.GetString(PendingKey, "")))
            StartWaiting();
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseString(PendingKey);
            PlayFromLoading.Apply();   // trả lại chế độ Play bắt đầu từ Loading
        }
    }

    static void StartWaiting()
    {
        _since = EditorApplication.timeSinceStartup;
        EditorApplication.update -= WaitAndFire;
        EditorApplication.update += WaitAndFire;
    }

    static void WaitAndFire()
    {
        if (!EditorApplication.isPlaying) { EditorApplication.update -= WaitAndFire; return; }
        if (LevelController.Instance == null || EditorApplication.timeSinceStartup - _since < 1.0) return;
        EditorApplication.update -= WaitAndFire;
        var action = SessionState.GetString(PendingKey, "");
        SessionState.EraseString(PendingKey);
        PlayFromLoading.Apply();
        Fire(action);
    }

    static void Fire(string action)
    {
        if (action == "win") LevelDebugTester.Win();
        else if (action == "win_char" && LevelController.Instance != null) LevelController.Instance.ForceWinWithNew(false);
        else if (action == "win_pet" && LevelController.Instance != null) LevelController.Instance.ForceWinWithNew(true);
        else if (action == "lose") LevelDebugTester.Lose();
    }
}
