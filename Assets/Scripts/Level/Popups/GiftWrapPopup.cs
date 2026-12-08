using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mini-game độc nhất "gói quà theo hình mẫu" (event 7). Ảnh: Resources/E7/gift_full (1230x820, Figma "ui_popup_E7_gift").
/// Luật: (1) bấm nút xoay cho ngôi sao trên hộp nằm ở mặt trên rồi mới gấp; sai hướng thì mép giấy không khớp (rung).
/// (2) gấp 6 mép theo thứ tự số chấm 1→6; gấp sai thứ tự thì mép đó bung lại (rung).
/// (3) bấm nút + buộc ruy băng chéo, rồi bấm nút nơ đặt nơ vào giao điểm ruy băng.
/// Nút ? (2 nút) = gợi ý: chỗ cần làm tiếp nhấp nháy. Nút X = đóng (làm lại từ đầu lần sau).
/// </summary>
public class GiftWrapPopup : MonoBehaviour
{
    // mép giấy theo số chấm 1..6: vị trí trên giấy và chỗ nằm sau khi gấp lên hộp
    static readonly Rect[] FlapFrom =
    {
        new Rect(444, 181, 152, 104), new Rect(300, 232, 132, 146), new Rect(598, 232, 129, 146),
        new Rect(305, 380, 120, 130), new Rect(605, 380, 118, 130), new Rect(436, 532, 156, 110),
    };
    static readonly Rect[] FlapTo =
    {
        new Rect(425, 285, 182, 95), new Rect(428, 288, 86, 86), new Rect(518, 288, 86, 86),
        new Rect(425, 330, 92, 160), new Rect(515, 330, 92, 160), new Rect(425, 440, 182, 95),
    };
    static readonly Rect Box = new Rect(422, 283, 188, 254);
    static readonly Vector2[] StarAt = { new Vector2(516, 302), new Vector2(592, 410), new Vector2(516, 520), new Vector2(440, 410) };

    RectTransform _panel, _box, _star, _rotBtn, _ribbonBtn, _bowBtn;
    Image[] _flaps, _patches;
    Image _wrap, _ribbonV, _ribbonH, _bow, _sheetCover, _final;
    int _rot = 2, _folded;
    bool _ribbon, _done, _result, _busy;

    public static IEnumerator Open(Action<bool> onClose)
    {
        var go = new GameObject("[GiftWrap]");
        var p = go.AddComponent<GiftWrapPopup>();
        p.Build();
        LevelPopups.IsOpen = true;
        while (!p._done) yield return null;
        LevelPopups.IsOpen = false;
        onClose?.Invoke(p._result);
        Destroy(go);
    }

    static Sprite C(Texture2D t, Rect r) => PopupKit.Crop(t, r.x, r.y, r.width, r.height);

    void Build()
    {
        var tex = Resources.Load<Texture2D>("E7/gift_full");
        var lockTex = Resources.Load<Texture2D>("E7/lock_full");
        var root = PopupKit.MakeRoot(gameObject, out _);
        var panel = PopupKit.NewImage("panel", root, PopupKit.Crop(tex, 0, 0, 1230, 820));
        _panel = panel.rectTransform;
        _panel.sizeDelta = new Vector2(1230, 820);
        _panel.localScale = Vector3.one * 0.95f;

        var patch = PopupKit.Crop(tex, 268, 530, 160, 132);   // giấy trơn (che chỗ mép đã gấp)
        _patches = new Image[6];
        for (int i = 0; i < 6; i++)
        {
            var r = FlapFrom[i];
            _patches[i] = PopupKit.Img(_panel, "paper_" + (i + 1), patch, r.x, r.y, r.width, r.height);
            _patches[i].raycastTarget = false;
            _patches[i].enabled = false;
        }

        // gói xong thì tờ giấy đã bọc quanh hộp: che chỗ tờ giấy trải bằng màu nền bảng
        _sheetCover = PopupKit.Img(_panel, "sheet_cover", null, 256, 148, 512, 530);
        _sheetCover.color = new Color(0.992f, 0.918f, 0.78f);
        _sheetCover.raycastTarget = false;
        _sheetCover.enabled = false;

        var box = PopupKit.Img(_panel, "box", C(tex, Box), Box.x, Box.y, Box.width, Box.height);
        box.raycastTarget = false;
        _box = box.rectTransform;

        var star = PopupKit.NewImage("star", _box, PopupKit.Crop(lockTex, 564, 436, 103, 96));
        star.raycastTarget = false;
        _star = star.rectTransform;
        _star.sizeDelta = new Vector2(44, 41);
        _star.anchoredPosition = StarLocal(_rot);

        _flaps = new Image[6];
        for (int i = 0; i < 6; i++)
        {
            int k = i;
            var r = FlapFrom[i];
            var f = PopupKit.Img(_panel, "flap_" + (i + 1), C(tex, r), r.x, r.y, r.width, r.height);
            var b = f.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => TapFlap(k));
            _flaps[i] = f;
        }

        _wrap = PopupKit.Img(_panel, "wrapped", patch, 425, 285, 182, 250);
        _wrap.raycastTarget = false;
        _wrap.enabled = false;
        var wo = _wrap.gameObject.AddComponent<Outline>();
        wo.effectColor = new Color(0.45f, 0.05f, 0.05f);
        wo.effectDistance = new Vector2(4, -4);
        _wrap.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(8, -10);

        var gold = new Color(0.99f, 0.8f, 0.16f);
        _ribbonV = PopupKit.Img(_panel, "ribbon_v", null, 500, 285, 32, 250);
        _ribbonH = PopupKit.Img(_panel, "ribbon_h", null, 425, 394, 182, 32);
        foreach (var rb in new[] { _ribbonV, _ribbonH })
        {
            rb.color = gold;
            rb.raycastTarget = false;
            var o = rb.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.78f, 0.5f, 0.05f);
            o.effectDistance = new Vector2(3, -3);
            rb.enabled = false;
        }
        _bow = PopupKit.Img(_panel, "bow", Resources.Load<Sprite>("E7/bow"), 456, 350, 120, 96);
        if (_bow.sprite == null)
        {
            var bt = Resources.Load<Texture2D>("E7/bow");
            if (bt) _bow.sprite = Sprite.Create(bt, new Rect(0, 0, bt.width, bt.height), new Vector2(0.5f, 0.5f));
        }
        _bow.preserveAspect = true;
        _bow.raycastTarget = false;
        _bow.enabled = false;

        var gd = Resources.Load<Texture2D>("E7/gift_done");
        _final = PopupKit.Img(_panel, "gift_done", gd ? Sprite.Create(gd, new Rect(0, 0, gd.width, gd.height), new Vector2(0.5f, 0.5f)) : PopupKit.Crop(tex, 770, 104, 172, 152), 386, 280, 260, 230);
        _final.preserveAspect = true;
        _final.raycastTarget = false;
        _final.enabled = false;

        _rotBtn = Btn(tex, "btn_rotate", new Rect(806, 279, 112, 112), Rotate);
        _ribbonBtn = Btn(tex, "btn_ribbon", new Rect(806, 404, 112, 112), Ribbon);
        _bowBtn = Btn(tex, "btn_bow", new Rect(806, 527, 112, 112), PutBow);
        PopupKit.Hit(_panel, "btn_close", 912, 22, 100, 96, () => Close(false));
        PopupKit.Hit(_panel, "btn_help", 258, 63, 86, 86, Hint);
        PopupKit.Hit(_panel, "btn_hint", 878, 640, 106, 106, Hint);

        StartCoroutine(PopupKit.Pop(_panel, 0.95f));
    }

    RectTransform Btn(Texture2D tex, string name, Rect r, Action click)
    {
        var img = PopupKit.Img(_panel, name, C(tex, r), r.x, r.y, r.width, r.height);
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => click());
        return img.rectTransform;
    }

    Vector2 StarLocal(int rot)
    {
        var c = StarAt[rot];
        return new Vector2(c.x - (Box.x + Box.width / 2f), (Box.y + Box.height / 2f) - c.y);
    }

    void Wrong(RectTransform t)
    {
        PopupKit.Sfx("wrong_tap");
        StartCoroutine(PopupKit.Shake(t, 0.3f, 10f));
    }

    void Rotate()
    {
        if (_done || _busy) return;
        if (_folded > 0) { Wrong(_rotBtn); return; }
        PopupKit.Sfx("item_pickup");
        _rot = (_rot + 1) % 4;
        StartCoroutine(RotateAnim());
    }

    IEnumerator RotateAnim()
    {
        _busy = true;
        Vector2 a = _star.anchoredPosition, b = StarLocal(_rot);
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.3f)
        {
            _box.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * -12f);
            _star.anchoredPosition = Vector2.Lerp(a, b, k);
            yield return null;
        }
        _box.localRotation = Quaternion.identity;
        _star.anchoredPosition = b;
        _busy = false;
    }

    void TapFlap(int i)
    {
        if (_done || _busy || i < _folded) return;
        var t = _flaps[i].rectTransform;
        if (_rot != 0 || i != _folded) { Wrong(t); return; }   // sai hướng hoặc sai thứ tự: mép bung lại
        StartCoroutine(Fold(i));
    }

    IEnumerator Fold(int i)
    {
        _busy = true;
        PopupKit.Sfx("item_pickup");
        _patches[i].enabled = true;
        _flaps[i].raycastTarget = false;
        // mép đã gấp: tấm giấy hồng phẳng có viền, đè lên hộp (mép gấp sau nằm trên)
        _flaps[i].sprite = null;
        _flaps[i].color = new Color(0.96f, 0.52f, 0.64f);
        var ol = _flaps[i].gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.78f, 0.3f, 0.42f);
        ol.effectDistance = new Vector2(3, -3);
        var to = FlapTo[i];
        yield return PopupKit.MoveRect(_flaps[i].rectTransform, PopupKit.Pos(to.x + to.width / 2f, to.y + to.height / 2f), new Vector2(to.width, to.height), 0.25f);
        _folded++;
        if (_folded == 6)
        {
            yield return new WaitForSecondsRealtime(0.15f);
            foreach (var f in _flaps) f.enabled = false;
            _star.gameObject.SetActive(false);
            foreach (var pt in _patches) pt.enabled = false;
            _sheetCover.enabled = true;
            _wrap.enabled = true;
            yield return PopupKit.Pop(_wrap.transform);
        }
        _busy = false;
    }

    void Ribbon()
    {
        if (_done || _busy) return;
        if (_folded < 6 || _ribbon) { Wrong(_ribbonBtn); return; }
        _ribbon = true;
        PopupKit.Sfx("item_pickup");
        _ribbonV.enabled = _ribbonH.enabled = true;
        StartCoroutine(PopupKit.Pop(_ribbonV.transform));
        StartCoroutine(PopupKit.Pop(_ribbonH.transform));
    }

    void PutBow()
    {
        if (_done || _busy) return;
        if (!_ribbon) { Wrong(_bowBtn); return; }
        StartCoroutine(Finish());
    }

    IEnumerator Finish()
    {
        _busy = true;
        _bow.enabled = true;
        yield return PopupKit.Pop(_bow.transform);
        yield return new WaitForSecondsRealtime(0.25f);
        // hiện hộp quà giống hình mẫu
        _wrap.enabled = _ribbonV.enabled = _ribbonH.enabled = _bow.enabled = false;
        _box.gameObject.SetActive(false);
        _final.enabled = true;
        PopupKit.Sfx("reward_claim");
        yield return PopupKit.Pop(_final.transform);
        yield return new WaitForSecondsRealtime(0.5f);
        Close(true);
    }

    void Hint()
    {
        if (_done || _busy) return;
        Transform t;
        if (_folded == 0 && _rot != 0) t = _rotBtn;
        else if (_folded < 6) t = _flaps[_folded].transform;
        else if (!_ribbon) t = _ribbonBtn;
        else t = _bowBtn;
        StartCoroutine(PopupKit.Pulse(t));
    }

    void Close(bool result) { if (!_done) { _result = result; _done = true; } }
}
