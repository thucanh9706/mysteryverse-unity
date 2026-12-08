using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup QR (frame Figma "qr": hiện khi bấm nút mua trong Shop và No Ads) và màn Event (frame Figma "event",
/// mở từ nút BtnChristmasEvent ở Home). PopupBuilder gọi AddTo() sau khi dựng PopupLayer;
/// menu Tools/Popups/Thêm QR + Event để thêm vào scene Home đang mở.
/// </summary>
public static class HomeExtrasBuilder
{
    const string ART = "Assets/Art/Popups/";
    const float FW = 1825f, FH = 838f;

    [MenuItem("Tools/Popups/Thêm QR + Event")]
    public static void AddToOpenScene()
    {
        var layer = GameObject.Find("PopupLayer");
        var hud = GameObject.Find("HomeHUD");
        if (layer == null) { Debug.LogWarning("[HomeExtras] Không thấy PopupLayer. Mở scene Home trước."); return; }
        Debug.Log("[HomeExtras] " + AddTo(layer.transform, hud));
        EditorSceneManager.MarkSceneDirty(layer.scene);
    }

    /// <summary>Dựng lại 2 popup (xoá bản cũ nếu có) và gắn nút. Trả về tóm tắt.</summary>
    public static string AddTo(Transform layer, GameObject hud)
    {
        foreach (var n in new[] { "QrPopup", "EventPopup" })
        {
            var old = layer.Find(n);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // ---- QR: ảnh 854x1228, thu nhỏ cho vừa chiều cao khung (cao 780), đặt giữa ----
        var qr = Root(layer, "QrPopup", out var qc);
        float h = 780f, w = 854f * h / 1228f;
        Img(qc, "Qr", ART + "Shop/qr_popup.png", (FW - w) / 2f, (FH - h) / 2f, w, h);
        qr.closeOnDim = true;   // chạm ra ngoài để đóng

        // ---- Event: ảnh frame 1866x838 (tràn 7px bên trái như Figma) ----
        var ev = Root(layer, "EventPopup", out var ec);
        // phủ kín màn hình: khung con "Fit" phóng to giữ tỉ lệ (popup vẫn có hiệu ứng mở); nút X neo góc phải trên màn hình
        var fit = new GameObject("Fit", typeof(RectTransform)).GetComponent<RectTransform>();
        fit.SetParent(ec, false);
        var cover = fit.gameObject.AddComponent<UIFitCover>();
        cover.designSize = new Vector2(FW, FH);
        cover.reference = (RectTransform)ev.transform;
        BuildEventLayers(fit);
        var close = Img((RectTransform)ev.transform, "BtnClose", ART + "Settings/btn_close.png", 0f, 0f, 110f, 115f);
        close.rectTransform.anchorMin = close.rectTransform.anchorMax = new Vector2(1f, 1f);
        close.rectTransform.pivot = new Vector2(1f, 1f); close.rectTransform.anchoredPosition = new Vector2(-28f, -22f);
        var cb = close.gameObject.AddComponent<Button>();
        cb.targetGraphic = close;
        UnityEventTools.AddPersistentListener(cb.onClick, ev.Close);
        ev.closeOnDim = true;

        qr.gameObject.SetActive(false);
        ev.gameObject.SetActive(false);

        // ---- Gắn nút ----
        int buy = 0;
        foreach (var popupName in new[] { "ShopPopup", "NoAdsPopup" })   // mọi nút trả tiền thật
        {
            var pop = layer.Find(popupName);
            if (pop == null) continue;
            foreach (var b in pop.GetComponentsInChildren<Button>(true))
                if (b.name == "BuyButton") { Wire(b, qr); buy++; }
        }

        bool evWired = false;
        if (hud != null)
        {
            var t = hud.transform.Find("TopRight/BtnChristmasEvent");
            var b = t ? t.GetComponent<Button>() : null;
            if (b != null) { Wire(b, ev); evWired = true; }
        }
        return "QR gắn vào " + buy + " nút mua; Event " + (evWired ? "gắn vào BtnChristmasEvent" : "KHÔNG thấy BtnChristmasEvent");
    }

    // ---------------- EVENT: từng lớp, đúng thứ tự Figma (dưới -> trên) ----------------
    const string EV = ART + "Event/Layers/";

    static void BuildEventLayers(RectTransform c)
    {
        Img(c, "Bg", EV + "bg.png", 0, 0, 1825, 838);
        Char(c, "CharNutcracker", "char_nutcracker", 82, 0, 245, 299, 0.0f);
        Img(c, "Lantern", EV + "lantern.png", 12, 141, 161, 202);
        Char(c, "CharMushroom", "char_mushroom", 280, 0, 287, 262, 0.7f);
        Img(c, "SignMerry", EV + "sign_merry.png", -7, 242, 516, 275);
        Img(c, "SnowLeft", EV + "snow_left.png", -7, 66, 641, 337);
        Char(c, "CharCatGirl", "char_catgirl", 1373, 0, 359, 238, 1.9f);
        Img(c, "SnowmanTop", EV + "snowman_top.png", 1684, 66, 174.7f, 214.2f);
        Img(c, "SnowRight", EV + "snow_right.png", 1276, 82, 549, 337);
        Char(c, "CharWitch", "char_witch", 538, 0, 282, 227, 1.3f);
        Char(c, "CharReindeer", "char_reindeer", 1087, 0, 321, 257, 0.4f);
        Char(c, "CharDetective", "char_detective", 820, 0, 309, 203, 1.6f);
        Img(c, "Title", EV + "title.png", 423, 110, 979, 329);
        Img(c, "SnowmanBottom", EV + "snowman_bottom.png", 1116, 646, 120, 166);
        var gs = Img(c, "GiftSmall", EV + "gift_small.png", 869, 615, 118, 97);
        var ps = gs.gameObject.AddComponent<UIPulse>(); ps.amount = 0.08f; ps.speed = 1.3f; ps.wobble = 4f;
        Img(c, "BurstA", EV + "burst_a.png", 831, 556, 85.5f, 89.8f);
        Img(c, "BurstB", EV + "burst_b.png", 970.6f, 607.8f, 66.6f, 75.5f);
        Img(c, "SnowAndNumbers", EV + "overlay_snow_numbers.png", 0, 0, 1825, 838).raycastTarget = false;
        var gb = Img(c, "GiftBig", EV + "gift_big.png", 1434, 315, 306, 269);
        var pb = gb.gameObject.AddComponent<UIPulse>(); pb.amount = 0.06f; pb.speed = 1.0f; pb.phase = 0.35f;
        foreach (var g in c.GetComponentsInChildren<Image>(true)) if (g.name != "BtnClose") g.raycastTarget = g.name == "Bg";
    }

    /// <summary>Nhân vật event: gốc ở chân, thở + thỉnh thoảng nhún / nghiêng nhẹ (biên độ nhỏ để không lộ phần bị tuyết che).</summary>
    static void Char(RectTransform c, string name, string file, float x, float y, float w, float h, float delay)
    {
        var img = Img(c, name, EV + file + ".png", x, y, w, h);
        var rt = img.rectTransform;
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition += new Vector2(0, -h / 2f);
        var idle = img.gameObject.AddComponent<UIIdleCharacter>();
        idle.randomActions = true;
        idle.hopHeight = 8f;
        idle.leanAngle = 3f;
        idle.actionInterval = new Vector2(2.5f + delay, 5.5f + delay);
    }

    static UIPopup Root(Transform parent, string name, out RectTransform content)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        go.transform.SetAsLastSibling();   // trên Shop
        Stretch((RectTransform)go.transform);
        var p = go.AddComponent<UIPopup>();

        var d = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        d.transform.SetParent(go.transform, false);
        d.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ART + "Common/white.png");
        d.color = new Color(0, 0, 0, PlayerSettings.colorSpace == ColorSpace.Linear ? 0.85f : 0.69f);
        Stretch(d.rectTransform);
        var db = d.gameObject.AddComponent<Button>();
        db.transition = Selectable.Transition.None;
        p.dimButton = db;

        var c = new GameObject("Content", typeof(RectTransform));
        c.transform.SetParent(go.transform, false);
        content = (RectTransform)c.transform;
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.sizeDelta = new Vector2(FW, FH);
        p.content = content;
        return p;
    }

    static Image Img(RectTransform parent, string name, string path, float x, float y, float w, float h)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (img.sprite == null) Debug.LogWarning("[HomeExtras] Thiếu sprite " + path);
        img.preserveAspect = true;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
        return img;
    }

    static void Wire(Button b, UIPopup popup)
    {
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            if (b.onClick.GetPersistentTarget(i) is UIPopup) UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddPersistentListener(b.onClick, popup.Open);
        EditorUtility.SetDirty(b);
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
