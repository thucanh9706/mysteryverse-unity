using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Bảng khóa mật mã dùng chung cho mọi màn (hành động CodeLock trong LevelData).
/// Ảnh lấy từ Resources/CodeLock: panel, wheel, arrow_up, arrow_down, btn_ok, check (xuất từ Figma).
/// Số chữ số = độ dài mã (tối đa 4 cột vừa bảng). Bấm nền tối để đóng = huỷ.
/// </summary>
public class CodeLockPopup : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    const float PW = 1155f, PH = 793f;   // kích thước bảng gốc trong Figma

    string _code;
    int[] _digits;
    Text[] _texts;
    RectTransform _panel;
    bool _done, _result;

    static Font _font;

    public static IEnumerator Open(string code, Action<bool> onClose)
    {
        code = (code ?? "").Trim();
        if (code.Length == 0) { onClose?.Invoke(true); yield break; }
        var go = new GameObject("[CodeLock]");
        var p = go.AddComponent<CodeLockPopup>();
        p.Build(code);
        IsOpen = true;
        while (!p._done) yield return null;
        IsOpen = false;
        onClose?.Invoke(p._result);
        Destroy(go);
    }

    static Sprite Load(string name)
    {
        var s = Resources.Load<Sprite>("CodeLock/" + name);
        if (s != null) return s;
        var t = Resources.Load<Texture2D>("CodeLock/" + name);
        return t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f) : null;
    }

    static Font UIFont()
    {
        if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return _font;
    }

    void Build(string code)
    {
        _code = code;
        _digits = new int[code.Length];
        _texts = new Text[code.Length];

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1825, 838);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // nền tối – bấm để đóng
        var dim = NewImage("dim", transform, null);
        Stretch(dim.rectTransform);
        dim.color = new Color(0, 0, 0, 0.6f);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Close(false));

        var panelImg = NewImage("panel", transform, Load("panel"));
        _panel = panelImg.rectTransform;
        _panel.sizeDelta = new Vector2(PW, PH);
        _panel.localScale = Vector3.one * 0.82f;

        // cột số canh dưới 3 huy hiệu ma (Figma: x 270 / 529 / 778)
        float[] xs = code.Length == 3 ? new[] { 270f, 529f, 778f } : Spread(code.Length);
        for (int i = 0; i < code.Length; i++)
        {
            int k = i;
            float x = xs[i], y = 383f;
            var up = NewImage("arrow_up_" + i, _panel, Load("arrow_up"));
            Place(up.rectTransform, x + 8, y - 12, 81, 54);
            up.preserveAspect = true;
            up.gameObject.AddComponent<Button>().onClick.AddListener(() => Step(k, 1));

            var wheel = NewImage("wheel_" + i, _panel, Load("wheel"));
            Place(wheel.rectTransform, x, y + 45, 97, 105);
            wheel.preserveAspect = true;
            wheel.gameObject.AddComponent<Button>().onClick.AddListener(() => Step(k, 1));

            var t = new GameObject("digit", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(wheel.transform, false);
            Stretch(t.rectTransform);
            t.font = UIFont();
            t.fontSize = 64;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color32(0x6B, 0x3A, 0x12, 0xFF);
            t.raycastTarget = false;
            t.text = "0";
            _texts[i] = t;

            var down = NewImage("arrow_down_" + i, _panel, Load("arrow_down"));
            Place(down.rectTransform, x + 8, y + 150, 81, 54);
            down.preserveAspect = true;
            down.gameObject.AddComponent<Button>().onClick.AddListener(() => Step(k, -1));
        }

        var ok = NewImage("btn_ok", _panel, Load("btn_ok"));
        Place(ok.rectTransform, 453, 606, 250, 65);
        ok.gameObject.AddComponent<Button>().onClick.AddListener(Submit);
        var check = NewImage("check", ok.transform, Load("check"));
        check.raycastTarget = false;
        check.preserveAspect = true;
        check.rectTransform.sizeDelta = new Vector2(73, 61);

        StartCoroutine(Pop(_panel, 0.82f));
    }

    static float[] Spread(int n)
    {
        var r = new float[n];
        float total = n * 97f + (n - 1) * 60f, x0 = (PW - total) / 2f;
        for (int i = 0; i < n; i++) r[i] = x0 + i * 157f;
        return r;
    }

    static Image NewImage(string name, Transform parent, Sprite s)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = s;
        if (s == null && name != "dim") img.color = new Color(1, 1, 1, 0.3f);
        return img;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    /// <summary>Đặt theo toạ độ Figma trong bảng (gốc trên-trái).</summary>
    static void Place(RectTransform r, float x, float y, float w, float h)
    {
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x + w / 2f - PW / 2f, PH / 2f - (y + h / 2f));
    }

    void Step(int i, int d)
    {
        if (_done) return;
        _digits[i] = (_digits[i] + d + 10) % 10;
        _texts[i].text = _digits[i].ToString();
        Sfx("item_pickup");
        StartCoroutine(Bump(_texts[i].transform));
    }

    void Submit()
    {
        if (_done) return;
        var s = "";
        foreach (var d in _digits) s += d;
        if (s == _code) StartCoroutine(Success());
        else { Sfx("wrong_tap"); StartCoroutine(Wrong()); }
    }

    void Close(bool result) { if (!_done) { _result = result; _done = true; } }

    IEnumerator Success()
    {
        foreach (var t in _texts) t.color = new Color32(0x3E, 0x9A, 0x16, 0xFF);
        Sfx("reward_claim");
        yield return new WaitForSecondsRealtime(0.55f);
        Close(true);
    }

    IEnumerator Wrong()
    {
        foreach (var t in _texts) t.color = new Color32(0xD8, 0x3A, 0x2A, 0xFF);
        Vector2 p0 = _panel.anchoredPosition;
        for (float k = 0; k < 0.35f; k += Time.unscaledDeltaTime)
        {
            _panel.anchoredPosition = p0 + new Vector2(Mathf.Sin(k * 60f) * 14f * (1 - k / 0.35f), 0);
            yield return null;
        }
        _panel.anchoredPosition = p0;
        foreach (var t in _texts) t.color = new Color32(0x6B, 0x3A, 0x12, 0xFF);
    }

    static IEnumerator Pop(Transform t, float to)
    {
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.25f)
        {
            float s = 1f + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2);
            t.localScale = Vector3.one * to * s;
            yield return null;
        }
        t.localScale = Vector3.one * to;
    }

    static IEnumerator Bump(Transform t)
    {
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.12f)
        {
            t.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    static void Sfx(string id) { if (AudioManager.Instance != null) AudioManager.Play(id); }
}
