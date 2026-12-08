using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Liên kết ô số 7 trên bản đồ Christmas Event tới scene chơi LevelE7.
/// Nút trong suốt đặt theo đúng khung Figma 1825x838, không làm thay đổi artwork.
/// </summary>
public static class EventNodeLinks
{
    const string PlayNodeName = "PlayNode_LevelE7";
    const float MapW = 1825f, MapH = 838f;
    static readonly Vector2 Level7Center = new Vector2(928f, 663f);
    static readonly Vector2 PlayNodeSize = new Vector2(185f, 185f);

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
                var content = t.Find("Content");
                if (content != null) AddLevel7Button(content);
                return;
            }
    }

    static void AddLevel7Button(Transform content)
    {
        var node = content.Find(PlayNodeName);
        if (node == null)
        {
            var go = new GameObject(PlayNodeName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            node = go.transform;
            node.SetParent(content, false);
        }

        var rect = node as RectTransform;
        rect.anchorMin = new Vector2((Level7Center.x - PlayNodeSize.x * 0.5f) / MapW,
            1f - (Level7Center.y + PlayNodeSize.y * 0.5f) / MapH);
        rect.anchorMax = new Vector2((Level7Center.x + PlayNodeSize.x * 0.5f) / MapW,
            1f - (Level7Center.y - PlayNodeSize.y * 0.5f) / MapH);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        var image = node.GetComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0f);
        image.raycastTarget = true;

        var button = node.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => Play(7));
        node.SetAsLastSibling();
    }

    static void Play(int level)
    {
        string scene = EventMapScreen.SceneOf(level);
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogWarning("[Event] Chưa có scene " + scene); return; }
        if (AudioManager.Instance != null) AudioManager.Play("popup_open");
        SceneManager.LoadScene(scene);
    }
}
