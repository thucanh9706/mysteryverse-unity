using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Đồ nghề chung cho các bảng giải đố trong màn (khoá hình, mini-game...).
/// Toạ độ đặt theo ảnh bảng gốc trong Figma (gốc trên-trái), mặc định 1230x820.
/// </summary>
public static class PopupKit
{
    public static RectTransform MakeRoot(GameObject go, out Image dim)
    {
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1825, 838);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        dim = NewImage("dim", go.transform, null);
        var d = dim.rectTransform;
        d.anchorMin = Vector2.zero; d.anchorMax = Vector2.one; d.offsetMin = d.offsetMax = Vector2.zero;
        dim.color = new Color(0, 0, 0, 0.6f);
        return (RectTransform)go.transform;
    }

    public static Image NewImage(string name, Transform parent, Sprite s)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(parent, false);
        img.sprite = s;
        return img;
    }

    /// <summary>Cắt sprite theo toạ độ ảnh gốc refW x refH (gốc trên-trái).</summary>
    public static Sprite Crop(Texture2D t, float x, float y, float w, float h, float refW = 1230, float refH = 820)
    {
        if (t == null) return null;
        float kx = t.width / refW, ky = t.height / refH;
        var r = new Rect(x * kx, (refH - y - h) * ky, w * kx, h * ky);
        return Sprite.Create(t, r, new Vector2(0.5f, 0.5f), 100f);
    }

    public static void Place(RectTransform r, float x, float y, float w, float h, float PW = 1230, float PH = 820)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = Pos(x + w / 2f, y + h / 2f, PW, PH);
    }

    public static Vector2 Pos(float cx, float cy, float PW = 1230, float PH = 820) => new Vector2(cx - PW / 2f, PH / 2f - cy);

    public static Image Img(Transform parent, string name, Sprite s, float x, float y, float w, float h)
    {
        var i = NewImage(name, parent, s);
        Place(i.rectTransform, x, y, w, h);
        return i;
    }

    /// <summary>Vùng bấm trong suốt (dùng khi nút đã vẽ sẵn trong ảnh bảng).</summary>
    public static Button Hit(Transform parent, string name, float x, float y, float w, float h, Action onClick)
    {
        var i = NewImage(name, parent, null);
        i.color = new Color(1, 1, 1, 0);
        Place(i.rectTransform, x, y, w, h);
        var b = i.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => onClick());
        return b;
    }

    public static void Sfx(string id) { if (AudioManager.Instance != null) AudioManager.Play(id); }

    public static IEnumerator Pop(Transform t, float to = 1f, float time = 0.25f)
    {
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / time)
        {
            float s = 1f + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2);
            t.localScale = Vector3.one * to * s;
            yield return null;
        }
        t.localScale = Vector3.one * to;
    }

    public static IEnumerator Shake(RectTransform t, float time = 0.35f, float amount = 14f)
    {
        Vector2 p0 = t.anchoredPosition;
        for (float k = 0; k < time; k += Time.unscaledDeltaTime)
        {
            t.anchoredPosition = p0 + new Vector2(Mathf.Sin(k * 60f) * amount * (1 - k / time), 0);
            yield return null;
        }
        t.anchoredPosition = p0;
    }

    /// <summary>Nhấp nháy to/nhỏ 3 lần để chỉ chỗ cần làm (gợi ý).</summary>
    public static IEnumerator Pulse(Transform t, int times = 3)
    {
        Vector3 s0 = t.localScale;
        for (int i = 0; i < times; i++)
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.35f)
            {
                t.localScale = s0 * (1f + 0.18f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
        t.localScale = s0;
    }

    public static IEnumerator MoveRect(RectTransform r, Vector2 toPos, Vector2 toSize, float time)
    {
        Vector2 p0 = r.anchoredPosition, s0 = r.sizeDelta;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / time)
        {
            float e = 1 - (1 - k) * (1 - k);
            r.anchoredPosition = Vector2.Lerp(p0, toPos, e);
            r.sizeDelta = Vector2.Lerp(s0, toSize, e);
            yield return null;
        }
        r.anchoredPosition = toPos; r.sizeDelta = toSize;
    }
}

/// <summary>Mở bảng giải đố theo chuỗi khai báo trong LevelData (hành động Popup).</summary>
public static class LevelPopups
{
    public static bool IsOpen { get; set; }

    /// <summary>"symlock:star,bell,candy" = khoá 3 nút hình (kho quà event 7); "giftwrap" = mini-game gói quà.</summary>
    public static IEnumerator Run(string spec, Action<bool> done)
    {
        spec = (spec ?? "").Trim();
        int c = spec.IndexOf(':');
        string kind = c >= 0 ? spec.Substring(0, c) : spec;
        string arg = c >= 0 ? spec.Substring(c + 1) : "";
        switch (kind)
        {
            case "symlock": return SymbolLockPopup.Open(arg, done);
            case "giftwrap": return GiftWrapPopup.Open(done);
            case "code": return CodeLockPopup.Open(arg, done);
        }
        Debug.LogWarning("[Popup] Không biết bảng: " + spec);
        done?.Invoke(true);
        return null;
    }
}
