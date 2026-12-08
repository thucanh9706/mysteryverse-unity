using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Quà hằng ngày, chu kỳ 7 ngày (theo bảng kinh tế "Mystery – Cân bằng kinh tế", tab Nguồn vào).
///  - Ngày 1: 50 vàng · Ngày 2: 100 vàng · Ngày 3: 1 KC · Ngày 4: 150 vàng · Ngày 5: 200 vàng · Ngày 6: 2 KC.
///  - Ngày 7 (hộp quà) đổi theo vòng: V1 Pet 1 → V2 2 Gợi ý → V3 3 KC → V4 mỗi loại booster x1, rồi lặp V2–V4.
///  - Bỏ 1 ngày thì dừng tiến độ, không reset về ngày 1. Mỗi ngày (theo giờ máy) nhận 1 ô.
///  - Xem QC: nhân đôi quà vừa nhận (1 lần/ngày, không áp dụng pet); quay lại sau ngày bỏ chơi thì
///    xem QC để nhận bù thêm 1 ô (1 lần cho mỗi lần quay lại).
/// Ô chưa tới ngày -> xanh, bấm thì lắc. Ô hôm nay -> vàng, nhấp nháy. Ô đã nhận -> xám.
/// Day 7: bấm lần 1 mở hộp, bấm lần 2 nhận. Lưu bằng PlayerPrefs.
/// </summary>
public class DailyRewardPopup : MonoBehaviour
{
    // Thêm giá trị mới ở CUỐI enum để không lệch dữ liệu đã lưu trong scene.
    public enum RewardType { Coin, Gem, Item, Pet }
    public enum DayState { Locked, Today, Claimed }

    [Serializable]
    public class Day
    {
        public Image card;
        public Button button;
        public RewardType type = RewardType.Coin;
        public int amount = 20;
        [Tooltip("Booster: hint / time / step. Pet: id của pet")]
        public string itemId;
        [Tooltip("Quà thêm (để bonusAmount = 0 nếu không có)")]
        public RewardType bonusType = RewardType.Gem;
        public int bonusAmount;
        [Tooltip("Icon + số lượng nằm trên ô (sẽ mờ đi khi đã nhận). Day 7 tự lấy từ day7Slots.")]
        public Graphic[] contents;
        [Tooltip("Bật cho ô hộp quà Day 7")]
        public bool big;
    }

    [Serializable]
    public class Reward
    {
        public RewardType type = RewardType.Coin;
        public int amount = 1;
        [Tooltip("Booster: hint / time / step. Pet: id của pet")]
        public string itemId;
        public Sprite icon;
    }

    [Serializable]
    public class RewardSet
    {
        public string note;
        public Reward[] rewards;
    }

    [Serializable]
    public class Slot
    {
        public Image icon;
        public Text amount;
    }

    [Header("Sprite ô thường (Day 1-6)")]
    public Sprite lockedSprite;   // xanh
    public Sprite todaySprite;    // vàng
    public Sprite claimedSprite;  // xám

    [Header("Sprite Day 7 (hộp quà)")]
    public Sprite bigLockedSprite;   // hộp quà xanh
    public Sprite bigTodaySprite;    // hộp quà vàng (chưa mở)
    public Sprite bigOpenSprite;     // ô vàng sau khi mở hộp
    public Sprite bigClaimedSprite;  // ô xám sau khi nhận

    [Range(0f, 1f)] public float claimedContentAlpha = 0.45f;

    public Day[] days;

    [Header("Day 7 xoay vòng")]
    [Tooltip("Quà Day 7 của vòng đầu tiên (V1)")]
    public RewardSet day7FirstCycle;
    [Tooltip("Quà Day 7 từ vòng 2 trở đi, lặp lại theo thứ tự (V2, V3, V4, V2, ...)")]
    public RewardSet[] day7Rotation;
    [Tooltip("Các chỗ hiện icon + số lượng trên ô Day 7, xếp từ trên xuống")]
    public Slot[] day7Slots;
    public float day7SlotSpacing = 118f;
    [Tooltip("Khoảng chừa phía trên ô Day 7 cho chữ DAY 7")]
    public float day7TopPadding = 82f;
    [Tooltip("Khoảng trống dưới đáy ô Day 7")]
    public float day7BottomPadding = 12f;
    [Tooltip("Chiều cao dòng số lượng (x1, PET) dưới mỗi icon Day 7")]
    public float day7TextHeight = 34f;
    [Tooltip("Vùng nền kem bên trong ô Day 7 theo chiều ngang (tỉ lệ 0..1 của chiều rộng ô)")]
    public Vector2 day7InnerX = new Vector2(0.18f, 0.82f);

    [Header("Số lượng cạnh vật phẩm")]
    [Tooltip("Số đè lên mép phải của vật phẩm bao nhiêu px (để 2 cái chạm nhau)")]
    public float amountOverlap = 8f;
    [Tooltip("Đáy số cao hơn đáy vật phẩm (tỉ lệ cỡ chữ)")]
    public float amountLift = 0.45f;
    [Tooltip("Vùng nền kem của ô Day 1-6 theo chiều ngang (tỉ lệ chiều rộng ô)")]
    public Vector2 dayInnerX = new Vector2(0.14f, 0.84f);
    [Tooltip("Cỡ icon tối đa ở ô Day 1-6 (px)")]
    public float dayIconSize = 84f;
    [Tooltip("Vùng có hình thật của từng icon (bỏ phần trong suốt). Tự đo bằng menu chuột phải > Đo vùng hình icon")]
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


    [Tooltip("Nhân vật / pet nhảy mừng khi nhận quà")]
    public UIIdleCharacter[] celebrators;

    [Header("Nơi cộng tiền")]
    public CurrencyDisplay coinDisplay;
    public CurrencyDisplay gemDisplay;

    [Header("Quảng cáo có thưởng (tuỳ chọn)")]
    [Tooltip("Hiện sau khi nhận quà hôm nay: xem QC để nhận thêm 1 lần nữa (1 lần/ngày, không áp dụng pet)")]
    public Button doubleByAdButton;
    [Tooltip("Hiện khi người chơi quay lại sau ngày bỏ chơi: xem QC để nhận bù thêm 1 ô")]
    public Button catchUpByAdButton;

    /// <summary>(dayIndex 0-6, loại quà, số lượng, itemId) — gọi 1 lần cho mỗi phần quà.</summary>
    public static event Action<int, RewardType, int, string> OnRewardClaimed;

    const string KeyCount = "daily_claimed_count";
    const string KeyLast = "daily_last_claim";
    const string KeyOpened = "daily_big_opened";
    const string KeyDebugOffset = "daily_debug_day_offset";
    const string KeyCycle = "daily_cycle";            // số vòng 7 ngày đã hoàn thành
    const string KeyDoubled = "daily_doubled";        // ngày đã dùng QC x2
    const string KeyLastDay = "daily_last_day_index"; // ô đã nhận gần nhất
    const string KeyLastCycle = "daily_last_cycle";   // vòng của ô đó (để biết quà Day 7)
    const string KeyCatchUp = "daily_catchup_day";    // ngày được phép nhận bù

    Coroutine _pulse;
    bool _busy;
    Graphic[] _day7Graphics;

    void Awake()
    {
        for (int i = 0; i < days.Length; i++)
        {
            int idx = i;
            var d = days[i];
            if (d.button == null && d.card != null)
            {
                d.button = d.card.GetComponent<Button>();
                if (d.button == null) d.button = d.card.gameObject.AddComponent<Button>();
            }
            if (d.button != null)
            {
                d.button.transition = Selectable.Transition.None;
                d.button.onClick.AddListener(() => OnDayClicked(idx));
            }
        }
        if (doubleByAdButton != null) doubleByAdButton.onClick.AddListener(OnDoubleByAd);
        if (catchUpByAdButton != null) catchUpByAdButton.onClick.AddListener(OnCatchUpByAd);
    }

    void OnEnable() { _busy = false; Refresh(); }
    void OnDisable() { StopPulse(); }

    // ---------- trạng thái ----------

    static DateTime Today => DateTime.Now.Date.AddDays(PlayerPrefs.GetInt(KeyDebugOffset, 0));
    static string TodayKey => Today.ToString("yyyy-MM-dd");

    static bool TryGetLastClaim(out DateTime date)
    {
        var s = PlayerPrefs.GetString(KeyLast, "");
        return DateTime.TryParseExact(s, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out date);
    }

    /// <summary>Đã nhận quà hôm nay chưa.</summary>
    public static bool ClaimedToday => TryGetLastClaim(out var last) && last >= Today;

    /// <summary>Số vòng 7 ngày đã hoàn thành (0 = đang ở vòng đầu).</summary>
    public static int Cycle => PlayerPrefs.GetInt(KeyCycle, 0);

    /// <summary>Hộp quà Day 7 đã được mở hôm nay (chưa nhận).</summary>
    static bool BigOpenedToday => PlayerPrefs.GetString(KeyOpened, "") == TodayKey;

    int ClaimedCount
    {
        get
        {
            int c = Mathf.Clamp(PlayerPrefs.GetInt(KeyCount, 0), 0, days.Length);
            if (c >= days.Length && !ClaimedToday) c = 0; // xong 1 vòng, sang ngày mới -> bắt đầu lại
            return c;
        }
    }

    public DayState GetState(int i)
    {
        int c = ClaimedCount;
        if (i < c) return DayState.Claimed;
        if (i == c && !ClaimedToday) return DayState.Today;
        return DayState.Locked;
    }

    /// <summary>Quà Day 7 của một vòng: vòng 0 dùng day7FirstCycle, sau đó lặp day7Rotation.</summary>
    public RewardSet Day7Set(int cycle)
    {
        if (cycle <= 0 || day7Rotation == null || day7Rotation.Length == 0) return day7FirstCycle;
        return day7Rotation[(cycle - 1) % day7Rotation.Length];
    }

    /// <summary>Danh sách quà của một ô ở một vòng.</summary>
    Reward[] RewardsFor(int dayIndex, int cycle)
    {
        var d = days[dayIndex];
        if (d.big)
        {
            var set = Day7Set(cycle);
            return set != null && set.rewards != null ? set.rewards : Array.Empty<Reward>();
        }
        if (d.bonusAmount > 0)
            return new[] { new Reward { type = d.type, amount = d.amount, itemId = d.itemId },
                           new Reward { type = d.bonusType, amount = d.bonusAmount } };
        return new[] { new Reward { type = d.type, amount = d.amount, itemId = d.itemId } };
    }

    public void Refresh()
    {
        StopPulse();
        if (days == null) return;
        for (int i = 0; i < days.Length; i++)
        {
            var d = days[i];
            if (d.card == null) continue;
            var st = GetState(i);
            bool opened = d.big && st == DayState.Today && BigOpenedToday;

            if (d.big)
            {
                // ô đã nhận hôm nay thuộc vòng vừa xong (Cycle đã tăng), các trạng thái khác thuộc vòng hiện tại
                int cycle = st == DayState.Claimed ? Mathf.Max(0, Cycle - 1) : Cycle;
                ApplyDay7(d, Day7Set(cycle));
                d.card.sprite = st == DayState.Claimed ? bigClaimedSprite
                              : st == DayState.Today ? (opened ? bigOpenSprite : bigTodaySprite)
                              : bigLockedSprite;
            }
            else
                d.card.sprite = st == DayState.Claimed ? claimedSprite
                              : st == DayState.Today ? todaySprite
                              : lockedSprite;

            // hộp quà: chỉ thấy quà khi đã mở / đã nhận; ô đã nhận: quà mờ đi
            bool showContents = !d.big || opened || st == DayState.Claimed;
            SetContents(d, showContents, st == DayState.Claimed ? claimedContentAlpha : 1f);

            d.card.rectTransform.localScale = Vector3.one;
            d.card.rectTransform.localRotation = Quaternion.identity;
            if (st == DayState.Today) _pulse = StartCoroutine(Pulse(d.card.rectTransform));
        }
        PlaceDayAmounts();
        RefreshAdButtons();
    }

    /// <summary>Đổ icon + số lượng của bộ quà vào các slot trên ô Day 7, căn giữa theo chiều dọc.
    /// Số lượng nằm bên phải, chạm vào mép vật phẩm (giống Day 1-6); cả cụm icon + số căn giữa ô.</summary>
    void ApplyDay7(Day d, RewardSet set)
    {
        if (day7Slots == null || day7Slots.Length == 0) return;
        var rewards = set != null && set.rewards != null ? set.rewards : Array.Empty<Reward>();
        int n = Mathf.Min(rewards.Length, day7Slots.Length);
        var list = new System.Collections.Generic.List<Graphic>();
        var cardRect = d.card.rectTransform.rect;
        float cardH = cardRect.height, cardW = cardRect.width;
        float innerL = cardW * day7InnerX.x, innerR = cardW * day7InnerX.y;

        // Chia phần dưới chữ "DAY 7" thành n hàng bằng nhau; mỗi hàng = icon + số bên cạnh.
        float areaTop = day7TopPadding;
        float areaH = Mathf.Max(1f, cardH - day7TopPadding - day7BottomPadding);
        float slotH = n > 0 ? areaH / n : areaH;
        if (n == 1) slotH = Mathf.Min(slotH, day7SlotSpacing + day7TextHeight);
        float textScale = n >= 3 ? 0.85f : 1f;
        float blockH = n * slotH;
        float startY = -(areaTop + (areaH - blockH) * 0.5f);

        for (int s = 0; s < day7Slots.Length; s++)
        {
            var slot = day7Slots[s];
            bool used = s < n;
            if (slot.icon != null) slot.icon.gameObject.SetActive(used);
            if (slot.amount != null) slot.amount.gameObject.SetActive(used);
            if (!used || slot.icon == null) continue;

            var r = rewards[s];
            if (r.icon != null) slot.icon.sprite = r.icon;
            float rowY = startY - s * slotH - slotH * 0.5f;

            if (slot.amount != null)
            {
                slot.amount.text = "x" + Mathf.Max(1, r.amount);
                slot.amount.rectTransform.localScale = new Vector3(textScale, textScale, 1f);
            }

            // icon to nhất vừa hàng; số nằm bên phải chạm vào icon; cả cụm căn giữa ô
            var rt = slot.icon.rectTransform;
            var vis = VisibleArea(slot.icon.sprite);
            float native = Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y);
            float byH = (slotH - 6f) / Mathf.Max(0.5f, vis.height);
            float maxSize = Mathf.Min(byH, native);
            float rowCenter = rowY;
            if (slot.amount != null)
            {
                LayoutRow(slot.icon, slot.amount, innerL, innerR, rowCenter, maxSize);
                // đưa tâm phần hình thật vào giữa hàng
                float size = native * rt.localScale.x;
                var p = rt.anchoredPosition; p.y = rowY - size * (vis.center.y - 0.5f); rt.anchoredPosition = p;
                PlaceAmountBeside(slot.icon, slot.amount, innerR);
                list.Add(slot.icon);
                list.Add(slot.amount);
            }
            else list.Add(slot.icon);
        }
        _day7Graphics = list.ToArray();
        d.contents = _day7Graphics;
    }

    // ---------- số lượng cạnh vật phẩm ----------

    /// <summary>Vùng có hình thật trong sprite (0..1, y tính từ dưới). Đo sẵn trong editor (iconAreas).</summary>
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

    /// <summary>Đặt số lượng ngay bên phải vật phẩm, đè nhẹ lên mép hình, đáy số ngang đáy vật phẩm.
    /// Không vượt quá maxRight (mép phải vùng trong của ô).</summary>
    void PlaceAmountBeside(Image icon, Text amount, float maxRight)
    {
        var irt = icon.rectTransform;
        float sc = irt.localScale.x;
        Vector2 box = irt.sizeDelta * sc;
        // kích thước hình được vẽ (preserveAspect)
        Vector2 draw = box;
        if (icon.preserveAspect && icon.sprite != null)
        {
            float aspect = icon.sprite.rect.width / icon.sprite.rect.height;
            if (box.x / box.y > aspect) draw.x = box.y * aspect; else draw.y = box.x / aspect;
        }
        var vis = VisibleArea(icon.sprite);
        Vector2 c = irt.anchoredPosition;
        float visRight = c.x - draw.x * 0.5f + draw.x * LowRight(icon.sprite);   // mép hình ở phần dưới, nơi đặt số
        float visBottom = c.y - draw.y * 0.5f + draw.y * vis.yMin;

        var art = amount.rectTransform;
        float ts = art.localScale.x;
        amount.alignment = TextAnchor.MiddleLeft;
        amount.horizontalOverflow = HorizontalWrapMode.Overflow;
        art.pivot = new Vector2(0f, 0.5f);
        art.sizeDelta = new Vector2(Mathf.Max(10f, amount.preferredWidth), amount.fontSize * 1.4f);
        float tw = amount.preferredWidth * ts, th = amount.fontSize * ts;
        float x = Mathf.Min(visRight - amountOverlap, maxRight - tw);
        art.anchoredPosition = new Vector2(x, visBottom + th * amountLift);
    }

    void PlaceDayAmounts()
    {
        // Lượt 1: cỡ icon lớn nhất mà ô chật nhất (số dài nhất) còn vừa -> 6 ô dùng chung 1 cỡ
        float common = dayIconSize;
        for (int i = 0; i < days.Length; i++)
        {
            if (!DayParts(days[i], out var icon, out var amount)) continue;
            float w = days[i].card.rectTransform.rect.width;
            var vis = VisibleArea(icon.sprite);
            float tw = amount.preferredWidth * amount.rectTransform.localScale.x;
            common = Mathf.Min(common, (w * (dayInnerX.y - dayInnerX.x) - tw + amountOverlap) / Mathf.Max(0.5f, vis.width));
        }
        // Lượt 2: xếp từng ô với cỡ chung
        for (int i = 0; i < days.Length; i++)
        {
            if (!DayParts(days[i], out var icon, out var amount)) continue;
            float w = days[i].card.rectTransform.rect.width;
            LayoutRow(icon, amount, w * dayInnerX.x, w * dayInnerX.y, icon.rectTransform.anchoredPosition.y, common);
        }
    }

    static bool DayParts(Day d, out Image icon, out Text amount)
    {
        icon = null; amount = null;
        if (d.big || d.contents == null || d.card == null) return false;
        foreach (var g in d.contents) { if (g is Image im && icon == null) icon = im; else if (g is Text tx && amount == null) amount = tx; }
        return icon != null && amount != null;
    }

    /// <summary>Một hàng quà: phần hình thật của icon + số bên phải chạm vào nhau, cả cụm căn giữa [innerL, innerR].
    /// Icon to nhất là maxSize, tự nhỏ lại nếu không đủ chỗ ngang.</summary>
    void LayoutRow(Image icon, Text amount, float innerL, float innerR, float centerY, float maxSize)
    {
        var rt = icon.rectTransform;
        float native = Mathf.Max(rt.sizeDelta.x, rt.sizeDelta.y);
        var vis = VisibleArea(icon.sprite);
        float ts = amount.rectTransform.localScale.x;
        float tw = amount.preferredWidth * ts;
        float byW = (innerR - innerL - tw + amountOverlap) / Mathf.Max(0.5f, LowRight(icon.sprite) - vis.xMin);
        float size = Mathf.Clamp(Mathf.Min(maxSize, byW), native * 0.3f, Mathf.Max(native, maxSize));
        float sc = size / native;
        rt.localScale = new Vector3(sc, sc, 1f);
        // bề ngang cả cụm: từ mép trái hình tới hết số (số bám mép phải phần dưới của hình)
        float lr = LowRight(icon.sprite);
        float groupW = Mathf.Max(size * vis.width, size * (lr - vis.xMin) + tw - amountOverlap);
        float groupL = (innerL + innerR) * 0.5f - groupW * 0.5f;
        rt.anchoredPosition = new Vector2(groupL - size * vis.xMin + size * 0.5f, centerY);
        PlaceAmountBeside(icon, amount, innerR);
    }

    static void SetContents(Day d, bool visible, float alpha)
    {
        if (d.contents == null) return;
        foreach (var g in d.contents)
        {
            if (g == null) continue;
            g.gameObject.SetActive(visible);
            g.canvasRenderer.SetAlpha(alpha);
            if (!d.big) g.rectTransform.localScale = Vector3.one;
        }
    }

    // ---------- bấm ô ----------

    void OnDayClicked(int i)
    {
        if (_busy) return;
        var d = days[i];
        var st = GetState(i);
        if (st == DayState.Locked) { AudioManager.Play("wrong_tap"); StartCoroutine(Shake(d.card.rectTransform)); return; }
        if (st != DayState.Today) return;

        if (d.big && !BigOpenedToday) StartCoroutine(OpenBox(i));
        else Claim(i);
    }

    void Claim(int i)
    {
        var d = days[i];
        // bỏ ít nhất 1 ngày kể từ lần nhận trước -> cho phép xem QC nhận bù hôm nay
        if (TryGetLastClaim(out var last) && (Today - last).TotalDays >= 2)
            PlayerPrefs.SetString(KeyCatchUp, TodayKey);

        GiveDay(i, Cycle);

        PlayerPrefs.SetInt(KeyCount, i + 1);
        PlayerPrefs.SetString(KeyLast, TodayKey);
        PlayerPrefs.DeleteKey(KeyOpened);
        PlayerPrefs.Save();

        Refresh();
        StartCoroutine(Pop(d.card.rectTransform));
    }

    /// <summary>Phát toàn bộ quà của 1 ô, ghi lại để QC x2 biết, và tăng vòng nếu là Day 7.</summary>
    void GiveDay(int i, int cycle)
    {
        var rewards = RewardsFor(i, cycle);
        AudioManager.Play("reward_claim");
        if (celebrators != null) foreach (var c in celebrators) if (c != null) c.Celebrate();
        bool hasCoin = false;
        foreach (var r in rewards) { Give(i, r.type, r.amount, r.itemId); hasCoin |= r.type == RewardType.Coin; }
        if (hasCoin) AudioManager.Play("coin_collect");

        PlayerPrefs.SetInt(KeyLastDay, i);
        PlayerPrefs.SetInt(KeyLastCycle, cycle);
        if (days[i].big) PlayerPrefs.SetInt(KeyCycle, cycle + 1);
    }

    void Give(int day, RewardType type, int amount, string itemId)
    {
        if (amount <= 0) return;
        switch (type)
        {
            case RewardType.Coin: if (coinDisplay != null) coinDisplay.Add(amount); GameAnalytics.EarnCurrency("gold", amount, "daily_reward"); break;
            case RewardType.Gem: if (gemDisplay != null) gemDisplay.Add(amount); GameAnalytics.EarnCurrency("gem", amount, "daily_reward"); break;
            case RewardType.Item: PlayerInventory.AddItem(itemId, amount); break;
            case RewardType.Pet: PlayerInventory.UnlockPet(itemId); break;
        }
        OnRewardClaimed?.Invoke(day, type, amount, itemId);
    }

    // ---------- quảng cáo có thưởng ----------

    bool CanDouble
    {
        get
        {
            if (!ClaimedToday || PlayerPrefs.GetString(KeyDoubled, "") == TodayKey) return false;
            int i = PlayerPrefs.GetInt(KeyLastDay, -1);
            if (i < 0 || i >= days.Length) return false;
            foreach (var r in RewardsFor(i, PlayerPrefs.GetInt(KeyLastCycle, 0)))
                if (r.type != RewardType.Pet && r.amount > 0) return true;
            return false;
        }
    }

    bool CanCatchUp => ClaimedToday && PlayerPrefs.GetString(KeyCatchUp, "") == TodayKey
                       && PlayerPrefs.GetInt(KeyCount, 0) < days.Length;

    void RefreshAdButtons()
    {
        if (doubleByAdButton != null) doubleByAdButton.gameObject.SetActive(CanDouble && RewardedAd.IsAvailable);
        if (catchUpByAdButton != null) catchUpByAdButton.gameObject.SetActive(CanCatchUp && RewardedAd.IsAvailable);
    }

    void OnDoubleByAd()
    {
        if (_busy || !CanDouble) return;
        _busy = true;
        RewardedAd.Show("daily_double", ok =>
        {
            _busy = false;
            if (!ok || !CanDouble) { RefreshAdButtons(); return; }
            int i = PlayerPrefs.GetInt(KeyLastDay, 0);
            foreach (var r in RewardsFor(i, PlayerPrefs.GetInt(KeyLastCycle, 0)))
                if (r.type != RewardType.Pet) Give(i, r.type, r.amount, r.itemId);
            AudioManager.Play("coin_collect");
            PlayerPrefs.SetString(KeyDoubled, TodayKey);
            PlayerPrefs.Save();
            Refresh();
        });
    }

    void OnCatchUpByAd()
    {
        if (_busy || !CanCatchUp) return;
        _busy = true;
        RewardedAd.Show("daily_catchup", ok =>
        {
            _busy = false;
            if (!ok || !CanCatchUp) { RefreshAdButtons(); return; }
            int i = PlayerPrefs.GetInt(KeyCount, 0);   // ô kế tiếp
            GiveDay(i, Cycle);
            PlayerPrefs.SetInt(KeyCount, i + 1);
            PlayerPrefs.DeleteKey(KeyCatchUp);
            PlayerPrefs.DeleteKey(KeyDoubled);          // ô nhận bù cũng được x2 thêm 1 lần
            PlayerPrefs.Save();
            Refresh();
            StartCoroutine(Pop(days[i].card.rectTransform));
        });
    }

    // ---------- hiệu ứng ----------

    void StopPulse()
    {
        if (_pulse != null) StopCoroutine(_pulse);
        _pulse = null;
    }

    IEnumerator OpenBox(int i)
    {
        _busy = true;
        StopPulse();
        var d = days[i];
        var rt = d.card.rectTransform;

        // hộp rung mạnh dần
        float t = 0f, dur = 0.45f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = t / dur;
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 70f) * 7f * k);
            float s = 1f + 0.06f * k;
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localRotation = Quaternion.identity;

        // mở ra ô vàng: tiếng "ding" lấp lánh như phát hiện manh mối
        AudioManager.Play("item_found");
        PlayerPrefs.SetString(KeyOpened, TodayKey);
        PlayerPrefs.Save();
        d.card.sprite = bigOpenSprite;
        ApplyDay7(d, Day7Set(Cycle));
        SetContents(d, true, 1f);

        // nảy + quà bật ra
        var targets = new Vector3[d.contents.Length];
        for (int c = 0; c < d.contents.Length; c++) targets[c] = d.contents[c] != null ? d.contents[c].rectTransform.localScale : Vector3.one;
        t = 0f; dur = 0.3f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / dur);
            float s = 1.06f + 0.12f * Mathf.Sin(k * Mathf.PI) - 0.06f * k;
            rt.localScale = new Vector3(s, s, 1f);
            float cs = EaseOutBack(k);
            for (int c = 0; c < d.contents.Length; c++)
                if (d.contents[c] != null) d.contents[c].rectTransform.localScale = targets[c] * cs;
            yield return null;
        }

        _busy = false;
        Refresh(); // ô vàng đã mở, nhấp nháy chờ bấm nhận
    }

    IEnumerator Pulse(RectTransform rt)
    {
        float t = 0f;
        while (true)
        {
            t += Time.unscaledDeltaTime;
            float s = 1f + 0.04f * (0.5f + 0.5f * Mathf.Sin(t * 4f));
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
    }

    IEnumerator Pop(RectTransform rt)
    {
        float t = 0f, dur = 0.25f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float s = 1f + 0.18f * Mathf.Sin(t / dur * Mathf.PI);
            rt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    IEnumerator Shake(RectTransform rt)
    {
        float t = 0f, dur = 0.3f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 6f * (1f - t / dur));
            yield return null;
        }
        rt.localRotation = Quaternion.identity;
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }

    // ---------- test nhanh (chuột phải vào component trong Inspector) ----------

#if UNITY_EDITOR
    [ContextMenu("Đo vùng hình icon")]
    public void MeasureIconAreas()
    {
        var sprites = new System.Collections.Generic.List<Sprite>();
        void Add(Sprite s) { if (s != null && !sprites.Contains(s)) sprites.Add(s); }
        foreach (var d in days) if (d.contents != null) foreach (var g in d.contents) if (g is Image im) Add(im.sprite);
        foreach (var s in day7Slots) if (s.icon != null) Add(s.icon.sprite);
        var sets = new System.Collections.Generic.List<RewardSet> { day7FirstCycle };
        if (day7Rotation != null) sets.AddRange(day7Rotation);
        foreach (var set in sets) if (set != null && set.rewards != null) foreach (var r in set.rewards) Add(r.icon);

        var list = new System.Collections.Generic.List<IconArea>();
        foreach (var sp in sprites)
        {
            var path = UnityEditor.AssetDatabase.GetAssetPath(sp.texture);
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) continue;
            var r = sp.rect; float k = tex.width / (float)sp.texture.width;   // ảnh gốc có thể lớn hơn bản import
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

    [ContextMenu("Test/Reset Daily Reward")]
    public void DebugReset()
    {
        foreach (var k in new[] { KeyCount, KeyLast, KeyOpened, KeyDebugOffset, KeyCycle, KeyDoubled, KeyLastDay, KeyLastCycle, KeyCatchUp })
            PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }

    [ContextMenu("Test/Sang ngày tiếp theo")]
    public void DebugNextDay()
    {
        PlayerPrefs.SetInt(KeyDebugOffset, PlayerPrefs.GetInt(KeyDebugOffset, 0) + 1);
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }

    [ContextMenu("Test/Bỏ 1 ngày (thử nhận bù)")]
    public void DebugSkipDay()
    {
        PlayerPrefs.SetInt(KeyDebugOffset, PlayerPrefs.GetInt(KeyDebugOffset, 0) + 2);
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }

    [ContextMenu("Test/Nhảy tới Day 7")]
    public void DebugJumpToDay7()
    {
        PlayerPrefs.SetInt(KeyCount, days.Length - 1);
        PlayerPrefs.SetString(KeyLast, "2000-01-01");
        PlayerPrefs.DeleteKey(KeyOpened);
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }

    [ContextMenu("Test/Sang vòng tiếp theo (đổi quà Day 7)")]
    public void DebugNextCycle()
    {
        PlayerPrefs.SetInt(KeyCycle, Cycle + 1);
        PlayerPrefs.Save();
        if (Application.isPlaying) Refresh();
    }
}
