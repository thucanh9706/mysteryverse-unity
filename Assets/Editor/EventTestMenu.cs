using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Menu test bản đồ event: Tools > Event.</summary>
public static class EventTestMenu
{
    [MenuItem("Tools/Event/Event level 7")]
    static void Level7() => Play(7);

    /// <summary>Coi như đã chơi xong màn 1..(level-1), rồi vào Play mở ngay bản đồ event với màn 'level' vừa thắng (có hiệu ứng tuyết rơi).</summary>
    static void Play(int level)
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[Event] Thoát Play trước khi test"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        for (int i = 1; i <= EventMapScreen.NodeCount; i++)
        {
            if (i < level) PlayerPrefs.SetInt("event_done_" + i, 1);
            else PlayerPrefs.DeleteKey("event_done_" + i);
        }
        // Màn đã có scene chơi (LevelE<số>): mở bản đồ cho bấm vào chơi; chưa có thì test hiệu ứng thắng như cũ
        if (System.IO.File.Exists("Assets/Scenes/" + EventMapScreen.SceneOf(level) + ".unity"))
            PlayerPrefs.SetInt(EventMapScreen.PickKey, level);
        else
            PlayerPrefs.SetInt(EventMapScreen.TestKey, level);
        PlayerPrefs.Save();
        EditorSceneManager.OpenScene("Assets/Scenes/Home.unity");
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Event/Xoá tiến độ event")]
    static void Reset()
    {
        for (int i = 1; i <= EventMapScreen.NodeCount; i++) PlayerPrefs.DeleteKey("event_done_" + i);
        PlayerPrefs.DeleteKey(EventMapScreen.TestKey);
        PlayerPrefs.Save();
        Debug.Log("[Event] Đã xoá tiến độ event");
    }
}
