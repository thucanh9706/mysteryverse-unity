using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Giữ màn Christmas Event ở Home dưới dạng bản đồ xem; chưa mở màn chơi level event.
/// Các ô trên bản đồ hiện chưa liên kết tới scene chơi.
/// Tự chạy khi vào Home, không cần sửa scene.
/// </summary>
public static class EventNodeLinks
{
    // tên ảnh trong EventPopup/Content | số màn event
    static readonly (string node, int level)[] Links = { };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Wire(SceneManager.GetActiveScene());
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Wire(s);

    static void Wire(Scene s)
    {
        if (s.name != "Home") return;
        foreach (var root in s.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "EventPopup") continue;
                foreach (var (node, level) in Links)
                {
                    var n = t.Find("Content/" + node);
                    if (n == null) continue;
                    var img = n.GetComponent<Image>();
                    if (img) img.raycastTarget = true;
                    var b = n.GetComponent<Button>() ?? n.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.onClick.RemoveAllListeners();
                    int lv = level;
                    b.onClick.AddListener(() => Play(lv));
                }
                return;
            }
    }

    static void Play(int level)
    {
        string scene = EventMapScreen.SceneOf(level);
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogWarning("[Event] Chưa có scene " + scene); return; }
        if (AudioManager.Instance != null) AudioManager.Play("popup_open");
        SceneManager.LoadScene(scene);
    }
}
