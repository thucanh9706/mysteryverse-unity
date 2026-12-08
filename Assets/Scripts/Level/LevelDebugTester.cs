#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Công cụ test thắng / thua. Chỉ có trong Editor và bản Development Build, bản phát hành không có.
/// Tự xuất hiện ở mọi màn chơi (scene có LevelController):
///   phím W = thắng ngay, L = thua ngay (hết giờ), R = chơi lại, H = ẩn/hiện bảng test.
/// Góc trên-trái có bảng nút bấm tương ứng (bấm được trên điện thoại khi chạy bản Development).
/// </summary>
public class LevelDebugTester : MonoBehaviour
{
    public static bool ShowPanel = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Ensure();
    }

    static void OnLoaded(Scene s, LoadSceneMode m) => Ensure();

    /// <summary>Tạo bảng test nếu đang ở màn chơi (LevelController.Start cũng gọi).</summary>
    public static void Ensure()
    {
        if (LevelController.Instance == null) return;
        if (FindAnyObjectByType<LevelDebugTester>() != null) return;
        new GameObject("[Test Win-Lose]").AddComponent<LevelDebugTester>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.wKey.wasPressedThisFrame) Win();
        if (kb.lKey.wasPressedThisFrame) Lose();
        if (kb.rKey.wasPressedThisFrame) Retry();
        if (kb.hKey.wasPressedThisFrame) ShowPanel = !ShowPanel;
        if (kb.sKey.wasPressedThisFrame) SolveStep();
    }

    public static void Win()
    {
        var c = LevelController.Instance;
        if (c == null) { Debug.LogWarning("[Test] Chưa ở trong màn chơi."); return; }
        Debug.Log("[Test] Ép THẮNG màn");
        c.ForceWin();
    }

    public static void Lose()
    {
        var c = LevelController.Instance;
        if (c == null) { Debug.LogWarning("[Test] Chưa ở trong màn chơi."); return; }
        Debug.Log("[Test] Ép THUA màn (hết giờ)");
        c.ForceLose();
    }

    public static void Retry()
    {
        if (LevelController.Instance == null) return;
        Time.timeScale = 1f;
        LevelController.Instance.Retry();
    }

    public static void SolveStep()
    {
        var c = LevelController.Instance;
        if (c == null) return;
        if (CodeLockPopup.IsOpen || LevelPopups.IsOpen) { Debug.Log("[Test] Đang mở bảng mật mã – nhập mã hoặc bấm nền tối để đóng."); return; }
        bool ok = c.DebugSolveStep();
        Debug.Log(ok ? "[Test] Giải 1 bước" : "[Test] Không còn bước nào tự giải được");
    }

    GUIStyle _btn;
    GUIStyle _info;

    void OnGUI()
    {
        if (!ShowPanel || LevelController.Instance == null) return;
        float s = Mathf.Max(1f, Screen.height / 720f);
        if (_btn == null) _btn = new GUIStyle(GUI.skin.button);
        _btn.fontSize = Mathf.RoundToInt(15 * s);
        _btn.fontStyle = FontStyle.Bold;

        float w = 120 * s, h = 40 * s, x = 10 * s, y = Screen.height * 0.22f;
        GUI.color = new Color(1f, 1f, 1f, 0.85f);
        GUI.Box(new Rect(x - 4 * s, y - 26 * s, w + 8 * s, h * 4 + 46 * s), "TEST (H: hide)");
        GUI.backgroundColor = new Color(0.4f, 0.9f, 0.4f);
        if (GUI.Button(new Rect(x, y, w, h), "WIN (W)", _btn)) Win();
        GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
        if (GUI.Button(new Rect(x, y + h + 6 * s, w, h), "LOSE (L)", _btn)) Lose();
        GUI.backgroundColor = Color.white;
        if (GUI.Button(new Rect(x, y + 2 * (h + 6 * s), w, h), "RETRY (R)", _btn)) Retry();
        GUI.backgroundColor = new Color(1f, 0.85f, 0.3f);
        if (GUI.Button(new Rect(x, y + 3 * (h + 6 * s), w, h), "SOLVE 1 STEP (S)", _btn)) SolveStep();
        GUI.backgroundColor = Color.white;

        var d = LevelController.Instance as DataLevelController;
        if (d != null)
        {
            if (_info == null) _info = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            _info.fontSize = Mathf.RoundToInt(12 * s);
            string code = d.CodeHint;
            string txt = "Step: " + d.StepName + (string.IsNullOrEmpty(code) ? "" : "\nCode: " + code) + "\nFlags: " + d.Flags;
            GUI.Box(new Rect(x - 4 * s, y + 4 * (h + 6 * s) + 8 * s, 230 * s, 110 * s), txt, _info);
        }
    }
}
#endif
