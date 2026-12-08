using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup Daily Task: danh sách nhiệm vụ trong ngày với thanh tiến độ và nút ĐI.
/// Tiến độ lưu theo ngày trong PlayerPrefs (sang ngày mới tự về 0). Gọi DailyTaskPopup.AddProgress(id, n) từ gameplay.
/// </summary>
public class DailyTaskPopup : MonoBehaviour
{
    [Serializable]
    public class Task
    {
        public string id;
        public string title;
        public string description;
        public int target = 1;
        public Sprite icon;
        [Tooltip("Số lượng thưởng hiện trên icon (để trống nếu không có)")]
        public string rewardAmount;
    }

    [Serializable]
    public class Row
    {
        public Text title;
        public Text description;
        public Text count;
        public Image fill;
        public Button goButton;
        public Image buttonImage;
        public Image icon;
        public Text rewardAmount;
        [Tooltip("Dấu tích hiện thay nút khi đã nhận thưởng")]
        public GameObject doneMark;
    }

    public Task[] tasks;
    public Row[] rows;
    [Tooltip("Nút vàng GO: chưa xong nhiệm vụ")]
    public Sprite goSprite;
    [Tooltip("Nút xanh CLAIM: đã xong, chưa nhận thưởng")]
    public Sprite claimSprite;
    [Tooltip("Nhân vật bên trái: nhảy mừng khi nhận thưởng")]
    public UIIdleCharacter character;
    [Tooltip("Độ rộng thanh tiến độ khi đầy")]
    public float fillMaxWidth = 234f;
    [Tooltip("Danh sách cuộn chứa các ô nhiệm vụ")]
    public ScrollRect scroll;

    [Header("Số thưởng cạnh vật phẩm")]
    [Tooltip("Số đè lên mép phải của vật phẩm bao nhiêu px (để 2 cái chạm nhau)")]
    public float amountOverlap = 8f;
    [Tooltip("Đáy số cao hơn đáy vật phẩm (tỉ lệ cỡ chữ)")]
    public float amountLift = 0.45f;
    [Tooltip("Mép phải khung icon trong ô nhiệm vụ (px, tính từ mép trái ô) - số không vượt quá")]
    public float iconBoxRight = 108f;
    [Tooltip("Vùng có hình thật của từng icon (bỏ phần trong suốt). Chuột phải > Đo vùng hình icon")]
    public IconArea[] iconAreas;

    [Serializable]
    public class IconArea
    {
        public Sprite sprite;
        [Tooltip("0..1, gốc dưới-trái")]
        public Rect visible = new Rect(0, 0, 1, 1);
        [Tooltip("Mép phải của hình ở phần dưới (45% dưới cùng), chỗ đặt số. 0..1")]
        public float lowRight = 1f;
    }

    /// <summary>Id nhiệm vụ dùng chung với gameplay.</summary>
    public const string WatchAds = "watch_ads";
    public const string UseBoosters = "use_boosters";

    UIPopup _popup;

    static string Today => DateTime.Now.ToString("yyyyMMdd");
    static string Key(string id) => "task_" + Today + "_" + id;
    static string ClaimKey(string id) => "task_claimed_" + Today + "_" + id;

    public static bool IsClaimed(string id) => PlayerPrefs.GetInt(ClaimKey(id), 0) == 1;

    public static int GetProgress(string id) => PlayerPrefs.GetInt(Key(id), 0);

    public static void AddProgress(string id, int amount = 1)
    {
        PlayerPrefs.SetInt(Key(id), GetProgress(id) + amount);
        PlayerPrefs.Save();
    }

    void Awake()
    {
        _popup = GetComponent<UIPopup>();
        for (int i = 0; i < rows.Length; i++)
        {
            int idx = i;
            if (rows[i].goButton != null) rows[i].goButton.onClick.AddListener(() => OnButton(idx));
        }
    }

    void OnEnable()
    {
        Refresh();
        if (scroll != null) { scroll.StopMovement(); scroll.verticalNormalizedPosition = 1f; }   // mở lên luôn ở đầu danh sách
    }

    /// <summary>Chưa xong: GO đóng popup để đi chơi. Xong rồi: CLAIM đánh dấu đã nhận (gắn phần thưởng ở đây).</summary>
    void OnButton(int i)
    {
        if (tasks == null || i >= tasks.Length) return;
        var t = tasks[i];
        if (GetProgress(t.id) >= Mathf.Max(1, t.target))
        {
            if (IsClaimed(t.id)) return;
            PlayerPrefs.SetInt(ClaimKey(t.id), 1);
            PlayerPrefs.Save();
            if (character != null) character.Celebrate();
            AudioManager.Play("reward_claim");
            Refresh();
        }
        else if (_popup != null) _popup.Close();
    }

    public void Refresh()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            bool has = tasks != null && i < tasks.Length;
            if (!has) continue;
            var t = tasks[i];
            int target = Mathf.Max(1, t.target);
            int p = Mathf.Clamp(GetProgress(t.id), 0, target);
            if (r.title != null) r.title.text = t.title;
            if (r.description != null) r.description.text = t.description;
            if (r.count != null) r.count.text = p + "/" + target;
            if (r.fill != null)
            {
                r.fill.enabled = p > 0;
                var rt = r.fill.rectTransform;
                // không nhỏ hơn 2 lần bo góc để đầu thanh vẫn tròn
                rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.y, fillMaxWidth * p / target), rt.sizeDelta.y);
            }
            bool done = p >= target, claimed = IsClaimed(t.id);
            if (r.buttonImage != null)
            {
                r.buttonImage.sprite = done ? claimSprite : goSprite;
                r.buttonImage.gameObject.SetActive(!claimed); // đã nhận: nút biến mất, hiện dấu tích
            }
            if (r.doneMark != null) r.doneMark.SetActive(claimed);
            if (r.icon != null) { r.icon.sprite = t.icon; r.icon.enabled = t.icon != null; }
            if (r.rewardAmount != null) r.rewardAmount.text = t.rewardAmount;
            if (r.rewardAmount != null && r.icon != null) PlaceAmountBeside(r.icon, r.rewardAmount);
        }
    }

    // ---------- số thưởng cạnh vật phẩm ----------

    float LowRight(Sprite s)
    {
        if (s != null && iconAreas != null)
            foreach (var a in iconAreas) if (a != null && a.sprite == s) return a.lowRight > 0f ? a.lowRight : a.visible.xMax;
        return 0.95f;
    }

    Rect VisibleArea(Sprite s)
    {
        if (s != null && iconAreas != null)
            foreach (var a in iconAreas) if (a != null && a.sprite == s) return a.visible;
        return new Rect(0.05f, 0.05f, 0.9f, 0.9f);
    }

    /// <summary>Số nằm ngay bên phải phần hình thật của icon, đè nhẹ lên mép; đáy số ngang đáy vật phẩm.</summary>
    void PlaceAmountBeside(Image icon, Text amount)
    {
        var irt = icon.rectTransform;
        Vector2 box = irt.sizeDelta * irt.localScale.x, draw = box;
        if (icon.preserveAspect && icon.sprite != null)
        {
            float aspect = icon.sprite.rect.width / icon.sprite.rect.height;
            if (box.x / box.y > aspect) draw.x = box.y * aspect; else draw.y = box.x / aspect;
        }
        var vis = VisibleArea(icon.sprite);
        // đổi tâm icon sang toạ độ của cha chung (ô nhiệm vụ), gốc trên-trái
        Vector2 c = irt.anchoredPosition;
        float visRight = c.x - draw.x * 0.5f + draw.x * LowRight(icon.sprite);   // mép hình ở phần dưới, nơi đặt số
        float visBottom = c.y - draw.y * 0.5f + draw.y * vis.yMin;

        var art = amount.rectTransform;
        art.anchorMin = art.anchorMax = irt.anchorMin;
        art.pivot = new Vector2(0f, 0.5f);
        amount.alignment = TextAnchor.MiddleLeft;
        amount.horizontalOverflow = HorizontalWrapMode.Overflow;
        art.sizeDelta = new Vector2(Mathf.Max(10f, amount.preferredWidth), amount.fontSize * 1.4f);
        float tw = amount.preferredWidth * art.localScale.x, th = amount.fontSize * art.localScale.x;
        float x = Mathf.Min(visRight - amountOverlap, iconBoxRight - tw);
        art.anchoredPosition = new Vector2(x, visBottom + th * amountLift);
    }

#if UNITY_EDITOR
    [ContextMenu("Đo vùng hình icon")]
    public void MeasureIconAreas()
    {
        var list = new System.Collections.Generic.List<IconArea>();
        foreach (var task in tasks)
        {
            var sp = task.icon;
            if (sp == null || list.Exists(a => a.sprite == sp)) continue;
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sp.texture)))) continue;
            var r = sp.rect; float k = tex.width / (float)sp.texture.width;
            int x0 = Mathf.FloorToInt(r.x * k), y0 = Mathf.FloorToInt(r.y * k), w = Mathf.FloorToInt(r.width * k), h = Mathf.FloorToInt(r.height * k);
            var px = tex.GetPixels32();
            int minx = w, miny = h, maxx = -1, maxy = -1;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (px[(y0 + y) * tex.width + x0 + x].a > 40) { minx = Mathf.Min(minx, x); maxx = Mathf.Max(maxx, x); miny = Mathf.Min(miny, y); maxy = Mathf.Max(maxy, y); }
            int lowMax = -1, bandTop = miny + Mathf.RoundToInt((maxy - miny) * 0.45f);
            for (int y = miny; y <= bandTop && y < h; y++) for (int x = w - 1; x > lowMax; x--)
                if (px[(y0 + y) * tex.width + x0 + x].a > 40) { lowMax = x; break; }
            DestroyImmediate(tex);
            if (maxx < 0) continue;
            list.Add(new IconArea { sprite = sp, visible = Rect.MinMaxRect(minx / (float)w, miny / (float)h, (maxx + 1) / (float)w, (maxy + 1) / (float)h), lowRight = (Mathf.Max(lowMax, minx) + 1) / (float)w });
        }
        UnityEditor.Undo.RecordObject(this, "Đo vùng hình icon");
        iconAreas = list.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif

    // ---------- test nhanh (chuột phải vào component trong Inspector) ----------

    [ContextMenu("Test/Hoàn thành tất cả nhiệm vụ")]
    public void DebugCompleteAll()
    {
        foreach (var t in tasks) { PlayerPrefs.SetInt(Key(t.id), Mathf.Max(1, t.target)); PlayerPrefs.DeleteKey(ClaimKey(t.id)); }
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }

    [ContextMenu("Test/Thêm 1 tiến độ mỗi nhiệm vụ")]
    public void DebugAddOne()
    {
        foreach (var t in tasks) AddProgress(t.id, 1);
        if (Application.isPlaying) Refresh();
    }

    [ContextMenu("Test/Reset nhiệm vụ hôm nay")]
    public void DebugReset()
    {
        foreach (var t in tasks) { PlayerPrefs.DeleteKey(Key(t.id)); PlayerPrefs.DeleteKey(ClaimKey(t.id)); }
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }
}
