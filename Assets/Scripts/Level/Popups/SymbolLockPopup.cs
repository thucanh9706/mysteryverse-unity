using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Khoá cửa kho quà (event 7): 3 nút hình chuông / ngôi sao / kẹo gậy, bấm đủ 3 lần theo đúng thứ tự.
/// Ảnh: Resources/E7/lock_full (panel tuyết 769x769 xuất từ Figma "UI - Khóa kho quà").
/// Sai: cả bảng rung, xoá 3 ô. Nút ? = gợi ý (nút cần bấm tiếp nhấp nháy). Bấm nền tối để đóng.
/// </summary>
public class SymbolLockPopup : MonoBehaviour
{
    static readonly string[] Names = { "bell", "star", "candy" };
    const float PW = 769f, PH = 769f;
    static readonly Vector2[] BtnCenter = { new Vector2(196, 482), new Vector2(386, 482), new Vector2(576, 482) };
    // hàng biểu tượng nhỏ (Figma image 735-737, 54px): hiện hình đã bấm theo thứ tự
    static readonly Vector2[] SlotCenter = { new Vector2(296, 617), new Vector2(376.5f, 617), new Vector2(456.5f, 617) };
    static readonly string[] SmallArt = { "E7/sym_bell", "E7/sym_star", "E7/sym_candy" };

    int[] _code;
    readonly System.Collections.Generic.List<int> _input = new System.Collections.Generic.List<int>();
    Image[] _slots;
    Sprite[] _icons;
    RectTransform _panel;
    Transform[] _btns;
    bool _done, _result, _busy;

    public static IEnumerator Open(string code, Action<bool> onClose)
    {
        var go = new GameObject("[SymbolLock]");
        var p = go.AddComponent<SymbolLockPopup>();
        if (!p.Build(code)) { Destroy(go); onClose?.Invoke(true); yield break; }
        LevelPopups.IsOpen = true;
        while (!p._done) yield return null;
        LevelPopups.IsOpen = false;
        onClose?.Invoke(p._result);
        Destroy(go);
    }

    bool Build(string code)
    {
        var parts = (code ?? "").Split(',');
        _code = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            _code[i] = Array.IndexOf(Names, parts[i].Trim().ToLowerInvariant());
            if (_code[i] < 0) { Debug.LogWarning("[SymbolLock] Mã lạ: " + code); return false; }
        }

        var tex = Resources.Load<Texture2D>("E7/lock_full");
        var root = PopupKit.MakeRoot(gameObject, out var dim);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => Close(false));
        var panel = PopupKit.NewImage("panel", root, PopupKit.Crop(tex, 0, 0, PW, PH, PW, PH));
        _panel = panel.rectTransform;
        _panel.sizeDelta = new Vector2(PW, PH);
        _panel.localScale = Vector3.one * 0.95f;

        _icons = new Sprite[3];
        _btns = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            var c = BtnCenter[i];
            var st = Resources.Load<Texture2D>(SmallArt[i]);
            _icons[i] = st != null ? Sprite.Create(st, new Rect(0, 0, st.width, st.height), new Vector2(0.5f, 0.5f), 100f)
                                   : PopupKit.Crop(tex, c.x - 74, c.y - 74, 148, 148, PW, PH);
            // nút: ảnh nút cắt ra đè lên đúng chỗ để nhún được khi bấm
            var img = Img(_panel, "btn_" + Names[i], PopupKit.Crop(tex, c.x - 92, c.y - 92, 184, 184, PW, PH), c.x - 92, c.y - 92, 184, 184);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Press(k));
            _btns[i] = img.transform;
        }

        _slots = new Image[_code.Length];
        for (int i = 0; i < _code.Length && i < SlotCenter.Length; i++)
        {
            var c = SlotCenter[i];
            var s = Img(_panel, "slot_" + i, null, c.x - 27, c.y - 27, 54, 54);
            s.preserveAspect = true;
            s.raycastTarget = false;
            s.enabled = false;
            _slots[i] = s;
        }

        var hint = PopupKit.Hit(_panel, "btn_hint", 562, 569, 124, 124, Hint);
        PopupKit.Place((RectTransform)hint.transform, 562, 569, 124, 124, PW, PH);

        StartCoroutine(PopupKit.Pop(_panel, 0.95f));
        return true;
    }

    // toạ độ theo khung bảng 769x769 (PopupKit mặc định 1230x820 làm lệch nút / ô / vùng bấm)
    static Image Img(Transform parent, string name, Sprite sp, float x, float y, float w, float h)
    {
        var img = PopupKit.NewImage(name, parent, sp);
        PopupKit.Place(img.rectTransform, x, y, w, h, PW, PH);
        return img;
    }

    void Press(int i)
    {
        if (_done || _busy) return;
        PopupKit.Sfx("item_pickup");
        StartCoroutine(Bump(_btns[i]));
        int n = _input.Count;
        if (n >= _slots.Length) return;
        _input.Add(i);
        _slots[n].sprite = _icons[i];
        _slots[n].enabled = true;
        StartCoroutine(PopupKit.Pop(_slots[n].transform));
        if (_input.Count == _code.Length) StartCoroutine(Check());
    }

    IEnumerator Check()
    {
        _busy = true;
        yield return new WaitForSecondsRealtime(0.25f);
        bool ok = true;
        for (int i = 0; i < _code.Length; i++) if (_input[i] != _code[i]) ok = false;
        if (ok)
        {
            PopupKit.Sfx("reward_claim");
            foreach (var s in _slots) s.color = new Color(0.75f, 1f, 0.7f);
            yield return PopupKit.Pulse(_panel, 1);
            yield return new WaitForSecondsRealtime(0.3f);
            Close(true);
        }
        else
        {
            PopupKit.Sfx("wrong_tap");
            foreach (var s in _slots) s.color = new Color(1f, 0.55f, 0.55f);
            yield return PopupKit.Shake(_panel);
            foreach (var s in _slots) { s.enabled = false; s.color = Color.white; }
            _input.Clear();
        }
        _busy = false;
    }

    void Hint()
    {
        if (_done || _busy) return;
        // ô sai thì xoá trước rồi chỉ nút đầu
        for (int i = 0; i < _input.Count; i++)
            if (_input[i] != _code[i])
            {
                foreach (var s in _slots) s.enabled = false;
                _input.Clear();
                break;
            }
        if (_input.Count < _code.Length) StartCoroutine(PopupKit.Pulse(_btns[_code[_input.Count]]));
    }

    static IEnumerator Bump(Transform t)
    {
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.15f)
        {
            t.localScale = Vector3.one * (1f - 0.1f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    void Close(bool result) { if (!_done) { _result = result; _done = true; } }
}
