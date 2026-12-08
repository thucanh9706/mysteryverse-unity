using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn event (Christmas Event, frame "event" trong Figma) hiện sau khi thắng một màn.
/// Ô màn nào đã chơi xong thì bị quả cầu tuyết che; màn vừa thắng có hiệu ứng tuyết rơi xuống che ô.
/// Tự dựng giao diện lúc chạy từ Resources/Event (event_bg, event_snow) nên không cần đặt sẵn trong scene.
/// Gọi: EventMapScreen.ShowAfterWin(() => SceneManager.LoadScene("Home"));
/// </summary>
public class EventMapScreen : MonoBehaviour
{
    // Kích thước frame "event" trong Figma và tâm số của từng ô (1..12), toạ độ Figma (gốc trên-trái)
    const float MapW = 1825f, MapH = 838f;
    static readonly Vector2[] Nodes =
    {
        new Vector2(170, 631), new Vector2(327, 648), new Vector2(479, 601), new Vector2(559, 476),
        new Vector2(732, 476), new Vector2(762, 654), new Vector2(928, 663), new Vector2(929, 407),
        new Vector2(1094, 397), new Vector2(1236, 470), new Vector2(1271, 619), new Vector2(1453, 660),
    };
    // Quả cầu tuyết trong Figma: 150x137, lệch so với tâm số một chút (đo từ ô 1)
    static readonly Vector2 SnowSize = new Vector2(150, 137);
    static readonly Vector2 SnowOffset = new Vector2(6, -9.5f);

    public static int NodeCount => Nodes.Length;
    const string Key = "event_done_";

    public static bool IsDone(int level) => PlayerPrefs.GetInt(Key + level, 0) == 1;

    /// <summary>Số màn lấy từ tên scene (Level3 → 3). Không có số → 0.</summary>
    public static int LevelFromScene(string sceneName)
    {
        string digits = "";
        foreach (char c in sceneName) if (char.IsDigit(c)) digits += c;
        return int.TryParse(digits, out int n) ? n : 0;
    }

    /// <summary>Hiện bản đồ event cho màn vừa thắng (theo scene đang mở), bấm để đi tiếp.</summary>
    public static void ShowAfterWin(Action onClose)
    {
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        // chỉ màn event (LevelE<số>) mới hiện bản đồ event; màn thường (Level1, Level3...) đi tiếp luôn
        if (!sceneName.StartsWith("LevelE")) { onClose?.Invoke(); return; }
        int level = LevelFromScene(sceneName);
        if (level < 1 || level > Nodes.Length) { onClose?.Invoke(); return; }   // màn ngoài event: đi tiếp luôn
        Show(level, onClose);
    }

    // Test từ menu Tools > Event: vào Play là hiện ngay bản đồ event (đóng lại thì về Home)
    public const string TestKey = "event_test_level";
    /// <summary>Test chọn màn: mở bản đồ, ô màn này sáng lên, bấm vào để chơi (scene LevelE&lt;số&gt;).</summary>
    public const string PickKey = "event_pick_level";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void TestHook()
    {
        // Bản đồ test phải hiện ở Home (Loading chuyển scene sẽ xoá nó): chưa tới Home thì đợi
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Home" &&
            (PlayerPrefs.GetInt(PickKey, 0) > 0 || PlayerPrefs.GetInt(TestKey, 0) > 0))
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedForTest;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoadedForTest;
            return;
        }
        RunTest();
    }

    static void OnSceneLoadedForTest(UnityEngine.SceneManagement.Scene sc, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (sc.name != "Home") return;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoadedForTest;
        RunTest();
    }

    static void RunTest()
    {
        int pick = PlayerPrefs.GetInt(PickKey, 0);
        if (pick > 0)
        {
            PlayerPrefs.DeleteKey(PickKey);
            PlayerPrefs.Save();
            ShowPick(pick, () =>
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Home")
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Home");
            });
            return;
        }
        int lv = PlayerPrefs.GetInt(TestKey, 0);
        if (lv <= 0) return;
        PlayerPrefs.DeleteKey(TestKey);
        PlayerPrefs.Save();
        Show(lv, () =>
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "Home")
                UnityEngine.SceneManagement.SceneManager.LoadScene("Home");
        });
    }

    static bool _showing;

    /// <summary>Scene của màn event số n (vd LevelE7).</summary>
    public static string SceneOf(int level) => "LevelE" + level;

    /// <summary>Bản đồ để chọn màn: các ô đã xong bị tuyết che, ô 'level' sáng nhấp nháy, bấm vào thì vào chơi.</summary>
    public static void ShowPick(int level, Action onClose)
    {
        if (_showing) return;
        _showing = true;
        var go = new GameObject("EventMapScreen");
        var m = go.AddComponent<EventMapScreen>();
        m._pick = level;
        m.Build(-1, false, onClose);
    }

    int _pick;

    public static void Show(int justDone, Action onClose)
    {
        if (_showing) return;   // bấm nút 2 lần liền
        _showing = true;
        bool fresh = !IsDone(justDone);
        PlayerPrefs.SetInt(Key + justDone, 1);
        PlayerPrefs.Save();
        var go = new GameObject("EventMapScreen");
        go.AddComponent<EventMapScreen>().Build(justDone, fresh, onClose);
    }

    // ---------------------------------------------------------------
    Action _onClose;
    CanvasGroup _group;
    bool _canClose;

    void Build(int justDone, bool fresh, Action onClose)
    {
        _onClose = onClose;
        var bg = Resources.Load<Sprite>("Event/event_bg");
        var snow = Resources.Load<Sprite>("Event/event_snow");

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // trên mọi popup
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1825, 838);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;

        // Nền tối, bấm vào để đi tiếp
        var dim = NewImage("Dim", transform, null, new Color(0f, 0f, 0f, 0.65f));
        Stretch(dim.rectTransform);
        var btn = dim.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(Close);

        // Bản đồ: giữ đúng tỉ lệ Figma, vừa khít màn hình (chừa lề)
        var holder = new GameObject("MapHolder", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(transform, false);
        Stretch(holder);
        holder.offsetMin = new Vector2(40, 40); holder.offsetMax = new Vector2(-40, -40);
        var map = NewImage("Map", holder, bg, Color.white);
        map.raycastTarget = false;
        var fit = map.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = MapW / MapH;

        // Tuyết che các ô đã chơi xong
        RectTransform freshSnow = null;
        for (int i = 1; i <= Nodes.Length; i++)
        {
            if (!IsDone(i)) continue;
            var s = NewImage("Snow_" + i, map.transform, snow, Color.white);
            s.raycastTarget = false;
            PlaceOnMap(s.rectTransform, Nodes[i - 1] + SnowOffset, SnowSize);
            if (i == justDone && fresh) freshSnow = s.rectTransform;
        }

        if (_pick >= 1 && _pick <= Nodes.Length) AddPlayNode(map.transform, _pick);

        StartCoroutine(Run(map.rectTransform, freshSnow));
    }

    IEnumerator Run(RectTransform map, RectTransform freshSnow)
    {
        if (freshSnow != null) freshSnow.localScale = Vector3.zero;
        if (AudioManager.Instance != null) AudioManager.Play("popup_open");

        // hiện dần + bản đồ nảy nhẹ
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
        {
            _group.alpha = t;
            float sc = Mathf.LerpUnclamped(0.88f, 1f, EaseOutBack(t));
            map.localScale = new Vector3(sc, sc, 1f);
            yield return null;
        }
        _group.alpha = 1f; map.localScale = Vector3.one;

        if (freshSnow != null)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            // quả cầu tuyết rơi từ trên xuống, chạm ô thì bẹp nhẹ rồi nảy về
            Vector2 end = freshSnow.anchoredPosition;
            Vector2 start = end + new Vector2(0, 160f);
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.32f)
            {
                float k = t * t;
                freshSnow.anchoredPosition = Vector2.LerpUnclamped(start, end, k);
                freshSnow.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, t);
                yield return null;
            }
            freshSnow.anchoredPosition = end;
            if (AudioManager.Instance != null) AudioManager.Play("item_found");
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.28f)
            {
                float squash = Mathf.Sin(t * Mathf.PI) * (1f - t) * 0.35f;
                freshSnow.localScale = new Vector3(1f + squash, 1f - squash, 1f);
                yield return null;
            }
            freshSnow.localScale = Vector3.one;
        }
        _canClose = true;
    }

    // ô màn được chọn: vòng sáng vàng nhấp nháy, bấm để vào chơi
    void AddPlayNode(Transform map, int level)
    {
        var ring = NewImage("PlayNode_" + level, map, RingSprite(), new Color(1f, 0.42f, 0.12f));
        PlaceOnMap(ring.rectTransform, Nodes[level - 1], new Vector2(185, 185));
        ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        var b = ring.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => PlayLevel(level, ring.rectTransform));
        StartCoroutine(PulseNode(ring.rectTransform));
    }

    IEnumerator PulseNode(RectTransform r)
    {
        while (r != null)
        {
            float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f);
            r.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
    }

    void PlayLevel(int level, RectTransform node)
    {
        string scene = SceneOf(level);
        if (!Application.CanStreamedLevelBeLoaded(scene)) { Debug.LogWarning("[Event] Chưa có scene " + scene); return; }
        if (AudioManager.Instance != null) AudioManager.Play("popup_open");
        _showing = false;
        UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
    }

    static Sprite _ring;
    static Sprite RingSprite()
    {
        if (_ring != null) return _ring;
        const int N = 128;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.13f);
                float glow = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.22f) * 0.45f;
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(ring, glow)));
            }
        t.Apply();
        _ring = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f));
        return _ring;
    }

    void Close()
    {
        if (!_canClose) return;   // đợi tuyết rơi xong
        _canClose = false;
        StartCoroutine(CloseRoutine());
    }

    IEnumerator CloseRoutine()
    {
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.2f) { _group.alpha = t; yield return null; }
        _showing = false;
        var cb = _onClose;
        Destroy(gameObject);
        cb?.Invoke();
    }

    void OnDestroy() { _showing = false; }

    // ---------- tiện ích ----------
    static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = sprite != null;
        return img;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    // Đặt theo toạ độ Figma (gốc trên-trái) bằng anchor tỉ lệ, nên co giãn theo bản đồ
    static void PlaceOnMap(RectTransform r, Vector2 center, Vector2 size)
    {
        r.anchorMin = new Vector2((center.x - size.x / 2f) / MapW, 1f - (center.y + size.y / 2f) / MapH);
        r.anchorMax = new Vector2((center.x + size.x / 2f) / MapW, 1f - (center.y - size.y / 2f) / MapH);
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        r.pivot = new Vector2(0.5f, 0.3f);   // bẹp/nảy từ phía dưới
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}
