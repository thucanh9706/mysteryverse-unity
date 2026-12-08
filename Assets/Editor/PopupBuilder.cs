using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dựng các popup (Setting, Daily Reward, Shop, Collection, Ranking) trong scene Home theo đúng toạ độ Figma (khung 1825x838).
/// Menu: Tools/Popups/Build In Home Scene. Chạy lại sẽ xoá và dựng lại PopupLayer.
/// </summary>
public static class PopupBuilder
{
    const string ART = "Assets/Art/Popups/";
    const float FW = 1825f, FH = 838f;
    static Font _rammetto, _momo, _nunitoBlack, _nunitoBold;

    [MenuItem("Tools/Popups/Build In Home Scene")]
    public static void Build()
    {
        _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        _momo = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/MomoTrustDisplay-Regular.ttf");
        _nunitoBlack = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Nunito-Black.ttf");
        _nunitoBold = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Nunito-Bold.ttf");

        var old = GameObject.Find("PopupLayer");
        if (old != null) Object.DestroyImmediate(old);

        var hud = GameObject.Find("HomeHUD");
        var cam = Camera.main;

        var layer = new GameObject("PopupLayer", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = layer.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        canvas.sortingOrder = 300;
        var scaler = layer.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(FW, FH);
        scaler.matchWidthOrHeight = 0f;

        // Thanh vàng / kim cương được đưa lên trên khi mở Shop & Collection (như Figma)
        Canvas[] currency = null;
        if (hud != null)
        {
            var coin = hud.transform.Find("TopRight/CoinBar");
            var gem = hud.transform.Find("TopRight/GemBar");
            currency = new[] { EnsureSubCanvas(coin), EnsureSubCanvas(gem) };
        }

        var settings = BuildSettings(layer.transform);
        var daily = BuildDailyReward(layer.transform);
        var shop = BuildShop(layer.transform, currency);
        var collection = BuildCollection(layer.transform, currency);
        var ranking = BuildRanking(layer.transform);
        var noAds = BuildNoAdsPopup(layer.transform);
        var profile = BuildProfilePopup(layer.transform, hud);
        var dailyTask = BuildDailyTaskPopup(layer.transform);
        HomeExtrasBuilder.AddTo(layer.transform, hud);   // popup QR (nút mua trong Shop) + màn Event

        if (hud != null)
        {
            Wire(hud, "TopRight/BtnSettings", settings);
            Wire(hud, "LeftColumn/BtnCalendar", daily);
            Wire(hud, "LeftColumn/BtnShop", shop);
            Wire(hud, "LeftColumn/BtnCards", collection);
            Wire(hud, "LeftColumn/BtnTrophy", ranking);
            Wire(hud, "TopRight/BtnAds", noAds); // nút No Ads ở Home mở thẳng gói No Ads
            Wire(hud, "Profile/ProfilePanel", profile);
            Wire(hud, "TopRight/BtnGift", dailyTask); // hộp quà bên phải mở Daily Task
        }

        // Số lượng thưởng: chữ trắng viền nâu như Figma
        foreach (var t in layer.GetComponentsInChildren<Text>(true))
            if (t.name.EndsWith("Amount") && t.GetComponent<Outline>() == null)
            {
                var o = t.gameObject.AddComponent<Outline>();
                o.effectColor = Hex("6b3415");
                o.effectDistance = new Vector2(t.fontSize >= 20 ? 2f : 1.5f, t.fontSize >= 20 ? -2f : -1.5f);
            }

        settings.gameObject.SetActive(false);
        daily.gameObject.SetActive(false);
        shop.gameObject.SetActive(false);
        collection.gameObject.SetActive(false);
        ranking.gameObject.SetActive(false);
        noAds.gameObject.SetActive(false);
        profile.gameObject.SetActive(false);
        dailyTask.gameObject.SetActive(false);

        Undo.RegisterCreatedObjectUndo(layer, "Build popups");
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(layer.scene);
        Debug.Log("[PopupBuilder] Đã dựng Setting, Daily Reward, Shop, Collection, Ranking.");
    }

    // ---------------- SETTINGS ----------------
    static UIPopup BuildSettings(Transform parent)
    {
        var root = PopupRoot(parent, "SettingsPopup", true, out var content);
        root.closeOnDim = false; // Setting chỉ đóng bằng nút X
        var S = ART + "Settings/";
        Img(content, "Panel", S + "panel", 446, 71, 931.5f, 675);

        var brown = Hex("5b2e14");
        var F = S + "Figma/"; // asset cắt từ Figma (frame Setting)
        Img(content, "IcMusic", F + "ic_music", 546, 203, 135, 134);
        Img(content, "IcSound", F + "ic_sound", 546, 336, 135, 128);
        Img(content, "IcVibration", F + "ic_vibration", 546, 463, 135, 127);
        TxtCenter(content, "LblMusic", "Music", _rammetto, 48, brown, 784.5f, 221);
        TxtCenter(content, "LblSound", "Sound", _rammetto, 48, brown, 799f, 352);
        TxtCenter(content, "LblVibration", "Vibration", _rammetto, 48, brown, 842f, 496);

        var tMusic = Img(content, "ToggleMusic", F + "toggle_on", 1115, 204, 157, 101);
        var tSound = Img(content, "ToggleSound", F + "toggle_on", 1115, 340, 157, 101);
        var tVib = Img(content, "ToggleVibration", F + "toggle_off", 1115, 476, 157, 101);

        var sp = root.gameObject.AddComponent<SettingsPopup>();
        sp.toggleOn = Spr(F + "toggle_on");
        sp.toggleOff = Spr(F + "toggle_off");
        sp.toggles = new[]
        {
            Row("music", tMusic), Row("sound", tSound), Row("vibration", tVib)
        };

        // chữ Privacy/Support đã có sẵn trong hình nút
        var bPriv = Img(content, "BtnPrivacy", F + "btn_privacy", 939, 626, 300, 116);
        Btn(bPriv, sp, nameof(SettingsPopup.OpenPrivacy));

        var bSup = Img(content, "BtnSupport", F + "btn_support", 602, 626, 300, 120);
        Btn(bSup, sp, nameof(SettingsPopup.OpenSupport));

        var close = Img(content, "BtnClose", S + "btn_close", 1267, 54, 127.2f, 133.2f);
        Btn(close, root, nameof(UIPopup.Close));
        return root;
    }

    static SettingsPopup.ToggleRow Row(string key, Image img)
    {
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        return new SettingsPopup.ToggleRow { prefKey = key, button = b, image = img };
    }

    // ---------------- DAILY REWARD ----------------
    static UIPopup BuildDailyReward(Transform parent)
    {
        var root = PopupRoot(parent, "DailyRewardPopup", true, out var content);
        var D = ART + "DailyReward/";
        var C = ART + "Common/";
        Img(content, "Panel", D + "panel", 256, 42, 1341, 755);
        Img(content, "Day1", D + "day_card_green", 608, 274, 159, 206);
        Img(content, "Day2", D + "day_card_green", 767, 274, 159, 206);
        Img(content, "Day3", D + "day_card_today", 926, 274, 159, 206);
        Img(content, "Day4", D + "day_card_green_empty", 608, 480, 159, 206);
        Img(content, "Day5", D + "day_card_green_empty", 767, 480, 159, 206);
        Img(content, "Day6", D + "day_card_green_empty", 926, 480, 159, 206);
        var girl = Img(content, "CharWitchGirl", D + "char_witch_girl", 194, 231, 470, 498);
        SetPivot(girl.rectTransform, new Vector2(0.5f, 0.05f));
        var girlIdle = girl.gameObject.AddComponent<UIIdleCharacter>(); // thở + nhảy mừng khi nhận quà
        Img(content, "Books", D + "books", 454, 618, 272, 156);
        var bear = Img(content, "BearGift", D + "bear_gift", 1239, 377, 293, 320);
        SetPivot(bear.rectTransform, new Vector2(0.5f, 0.05f));
        var bearIdle = bear.gameObject.AddComponent<UIIdleCharacter>();
        bearIdle.breathSpeed = 0.7f;
        var title = Img(content, "Title", D + "title", 482, 13, 889, 296);
        Anim(title.gameObject, speed: 0.4f, scale: new Vector2(0.012f, 0.012f));
        TxtCenter(content, "LblDay1", "DAY 1", _rammetto, 16, Color.white, 687f, 323);
        TxtCenter(content, "LblDay4", "DAY 4", _rammetto, 16, Color.white, 687f, 529);
        TxtCenter(content, "LblDay2", "DAY 2", _rammetto, 16, Color.white, 846.5f, 323);
        TxtCenter(content, "LblDay5", "DAY 5", _rammetto, 16, Color.white, 846.5f, 529);
        TxtCenter(content, "LblDay3", "DAY 3", _rammetto, 16, Color.white, 1008f, 323);
        TxtCenter(content, "LblDay6", "DAY 6", _rammetto, 16, Color.white, 1008.5f, 529);
        Img(content, "Day7", D + "day7_card", 1074, 285, 196, 391);
        TxtCenter(content, "LblDay7", "DAY 7", _rammetto, 20, Color.white, 1172f, 343);
        Img(content, "Day1Coin", C + "icon_coin", 644, 361, 75, 76);
        TxtCenter(content, "Day1Amount", "20", _rammetto, 24, Color.white, 714f, 405);
        Img(content, "Day2Gem", C + "icon_gem", 808, 358, 83, 83);
        TxtCenter(content, "Day2Amount", "2", _rammetto, 24, Color.white, 859.5f, 405);
        Img(content, "Day3Item", C + "item_1", 957, 351, 97, 95);
        TxtCenter(content, "Day3Amount", "1", _rammetto, 24, Color.white, 1040f, 405);
        Img(content, "Day4Item", C + "item_2", 638, 556, 99, 97);
        TxtCenter(content, "Day4Amount", "1", _rammetto, 24, Color.white, 717f, 613);
        Img(content, "Day5Item", C + "item_3", 797, 556, 98, 96);
        TxtCenter(content, "Day5Amount", "1", _rammetto, 24, Color.white, 883f, 611);
        Img(content, "Day6Coin", C + "icon_coin", 963, 566, 75, 76);
        TxtCenter(content, "Day6Amount", "40", _rammetto, 24, Color.white, 1029.5f, 611);
        SetupDailyRewardLogic(root.gameObject);
        root.GetComponent<DailyRewardPopup>().celebrators = new[] { girlIdle, bearIdle };
        return root;
    }

    /// <summary>Gắn DailyRewardPopup (xanh = chưa tới ngày, vàng = hôm nay, xám = đã nhận) vào popup đã dựng.</summary>
    /// <summary>Gắn DailyRewardPopup (xanh = chưa tới ngày, vàng = hôm nay, xám = đã nhận) vào popup đã dựng.</summary>
    public static void SetupDailyRewardLogic(GameObject popupRoot)
    {
        const string D = ART + "DailyReward/";
        const string C = ART + "Common/";
        var content = popupRoot.transform.Find("Content");
        var logic = popupRoot.GetComponent<DailyRewardPopup>();
        if (logic == null) logic = popupRoot.AddComponent<DailyRewardPopup>();
        logic.lockedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day_card_green_empty.png");
        logic.todaySprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day_card_today.png");
        logic.claimedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day_card_green.png");
        logic.bigLockedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day7_card.png");
        logic.bigTodaySprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day7_card_today.png");
        logic.bigOpenSprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day7_open_today.png");
        logic.bigClaimedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(D + "day7_open_claimed.png");

        // Quà trong hộp Day 7 (ẩn cho tới khi mở hộp)
        if (content.Find("Day7Coin") == null && content.Find("Day7/Day7Coin") == null)
        {
            if (_rammetto == null) _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
            Img(content, "Day7Coin", C + "icon_coin", 1117, 380, 110, 112);
            TxtCenter(content, "Day7CoinAmount", "100", _rammetto, 30, Color.white, 1182f, 462);
            Img(content, "Day7Gem", C + "icon_gem", 1119, 515, 106, 106);
            TxtCenter(content, "Day7GemAmount", "5", _rammetto, 30, Color.white, 1196f, 592);
            var srcAmt = content.Find("Day1Amount") ?? content.Find("Day1/Day1Amount");
            var srcOutline = srcAmt != null ? srcAmt.GetComponent<Outline>() : null;
            foreach (var n in new[] { "Day7CoinAmount", "Day7GemAmount" })
            {
                var t = content.Find(n);
                var o = t.GetComponent<Outline>();
                if (o == null) o = t.gameObject.AddComponent<Outline>();
                if (srcOutline != null) { o.effectColor = srcOutline.effectColor; o.effectDistance = srcOutline.effectDistance; }
            }
        }

        var types = new[] { DailyRewardPopup.RewardType.Coin, DailyRewardPopup.RewardType.Gem, DailyRewardPopup.RewardType.Item,
                            DailyRewardPopup.RewardType.Item, DailyRewardPopup.RewardType.Item, DailyRewardPopup.RewardType.Coin,
                            DailyRewardPopup.RewardType.Coin };
        var amounts = new[] { 20, 2, 1, 1, 1, 40, 100 };
        var items = new[] { null, null, "item_1", "item_2", "item_3", null, null };
        var contentNames = new[]
        {
            new[] { "Day1Coin", "Day1Amount" }, new[] { "Day2Gem", "Day2Amount" }, new[] { "Day3Item", "Day3Amount" },
            new[] { "Day4Item", "Day4Amount" }, new[] { "Day5Item", "Day5Amount" }, new[] { "Day6Coin", "Day6Amount" },
            new[] { "Day7Coin", "Day7CoinAmount", "Day7Gem", "Day7GemAmount" },
        };

        logic.days = new DailyRewardPopup.Day[7];
        for (int i = 0; i < 7; i++)
        {
            var card = content.Find("Day" + (i + 1)).GetComponent<Image>();
            var btn = card.GetComponent<Button>();
            if (btn == null) btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            card.raycastTarget = true;
            var gs = new System.Collections.Generic.List<Graphic>();
            foreach (var n in contentNames[i]) { var t = content.Find(n) ?? card.transform.Find(n); if (t != null) gs.Add(t.GetComponent<Graphic>()); }
            logic.days[i] = new DailyRewardPopup.Day
            {
                card = card, button = btn, type = types[i], amount = amounts[i], itemId = items[i],
                bonusType = DailyRewardPopup.RewardType.Gem, bonusAmount = i == 6 ? 5 : 0,
                contents = gs.ToArray(), big = i == 6,
            };
        }

        // chữ & icon nằm trên ô không được chặn cú bấm
        foreach (Transform t in content)
        {
            if (t.name.StartsWith("LblDay") || (t.name.StartsWith("Day") && t.name.Length > 4))
            {
                var g = t.GetComponent<Graphic>();
                if (g != null) g.raycastTarget = false;
            }
        }
        // icon + số + nhãn DAY thành con của ô để nảy / lắc cùng ô
        for (int i = 0; i < 7; i++)
        {
            var card = logic.days[i].card.transform;
            foreach (var g in logic.days[i].contents) if (g != null) g.transform.SetParent(card, true);
            var lbl = content.Find("LblDay" + (i + 1));
            if (lbl == null) lbl = card.Find("LblDay" + (i + 1));
            if (lbl != null) { lbl.SetParent(card, true); lbl.SetAsLastSibling(); }
        }

        var hud = GameObject.Find("HomeHUD");
        if (hud != null)
        {
            var coin = hud.transform.Find("TopRight/CoinBar");
            var gem = hud.transform.Find("TopRight/GemBar");
            if (coin != null) logic.coinDisplay = coin.GetComponent<CurrencyDisplay>();
            if (gem != null) logic.gemDisplay = gem.GetComponent<CurrencyDisplay>();
        }
        EditorUtility.SetDirty(logic);
    }

    // ---------------- SHOP ----------------
    static UIPopup BuildShop(Transform parent, Canvas[] currency)
    {
        var root = PopupRoot(parent, "ShopPopup", true, out var content);
        root.raiseOnOpen = currency;
        var P = ART + "Shop/";
        Img(content, "Panel", P + "panel", 95, 44, 1634, 751);
        var keeper = Img(content, "CharShopkeeper", P + "char_shopkeeper", 211, 220, 415, 439);
        SetPivot(keeper.rectTransform, new Vector2(0.5f, 0.1f));
        Anim(keeper.gameObject, speed: 0.5f, phase: 0.2f, rot: 1.2f, scale: new Vector2(-0.006f, 0.012f));

        var tabsGo = new GameObject("Tabs", typeof(RectTransform));
        tabsGo.transform.SetParent(content, false);
        Stretch(tabsGo.GetComponent<RectTransform>());
        var tg = tabsGo.AddComponent<UITabGroup>();
        tg.activeSprite = Spr(P + "tab_active");
        tg.inactiveSprite = Spr(P + "tab_inactive");

        var giftPage = new GameObject("Page_GiftPacks", typeof(RectTransform));
        giftPage.transform.SetParent(content, false);
        Stretch(giftPage.GetComponent<RectTransform>());
        var itemsPage = new GameObject("Page_Items", typeof(RectTransform));
        itemsPage.transform.SetParent(content, false);
        Stretch(itemsPage.GetComponent<RectTransform>());
        var coinsPage = new GameObject("Page_Coins", typeof(RectTransform));
        coinsPage.transform.SetParent(content, false);
        Stretch(coinsPage.GetComponent<RectTransform>());

        tg.tabs = new[]
        {
            ShopTab(tabsGo.transform, "TabGiftPacks", "Gift Packs", 659, P + "tab_active", giftPage),
            ShopTab(tabsGo.transform, "TabItems", "Items", 987, P + "tab_inactive", itemsPage),
            ShopTab(tabsGo.transform, "TabCoins", "Coins & Gems", 1316, P + "tab_inactive", coinsPage, 19),
        };

        BuildShopPages(giftPage.transform, itemsPage.transform, coinsPage.transform);
        tabsGo.transform.SetAsLastSibling();
        return root;
    }

    // Vùng vuốt của mỗi tab (toạ độ Figma khung 1825x838) và độ rộng 1 trang
    const float SHOP_VX = 629f, SHOP_VY = 250f, SHOP_VW = 985f, SHOP_VH = 450f, SHOP_PAGE = 963f;
    static float _sx, _sy; // gốc toạ độ thẻ (= góc vùng vuốt)

    /// <summary>
    /// Nội dung 3 tab theo Figma (frame Shop / Shop - items / Shop - coins và các gói đặt cạnh frame).
    /// Ảnh thẻ xuất nguyên khối từ Figma (đã bỏ chữ); tên gói / số lượng / giá là chữ Unity đè lên.
    /// Mỗi tab cuộn ngang liền mạch (như Ranking): phần sau = các gói đặt cạnh frame trong Figma.
    /// </summary>
    public static void BuildShopPages(Transform giftPage, Transform itemsPage, Transform coinsPage)
    {
        if (_rammetto == null) _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        var F2 = ART + "Shop/Figma2/card_";
        const float P2 = SHOP_PAGE;
        Color G = new Color(0.118f, 0.541f, 0.063f), B = new Color(0.439f, 0.208f, 0.098f);
        Color PK = new Color(1f, 0.435f, 0.612f), OR = new Color(0.941f, 0.635f, 0.118f), PU = new Color(0.651f, 0.42f, 1f);
        Color BL = new Color(0.367f, 0.654f, 0.857f), MI = new Color(0.32f, 0.695f, 0.569f), PE = new Color(0.911f, 0.566f, 0.348f);

        // ---- Gift Packs ----
        var g = ShopScroll(giftPage, "PackScroll");
        ShopCard(g, "Pack_Starter", F2 + "gift1", 683, 270, 252, 415,
            ST("Title", "STARTER", 762, 325, 93, 27, 16, PU, 1), ST("Coin", "550", 759, 510, 40, 25, 15, B, 1), ST("Gem", "9", 858, 510, 14, 25, 15, B, 1),
            ST("Count1", "1", 756, 579, 9, 25, 15, B, 1), ST("Count2", "1", 817, 579, 9, 25, 15, B, 1), ST("Count3", "1", 882, 579, 9, 25, 15, B, 1),
            ST("Price", "22.000", 747, 635, 122, 28, 20, G, 2));
        ShopCard(g, "Pack_Essential", F2 + "gift2", 984, 260, 271, 434,
            ST("Title", "ESSENTIAL", 1064, 329, 106, 27, 16, PK, 1), ST("Coin", "850", 1067, 513, 40, 25, 15, B, 1), ST("Gem", "12", 1169, 513, 22, 25, 15, B, 1),
            ST("Count1", "1", 1065, 578, 9, 25, 15, B, 1), ST("Count2", "1", 1126, 578, 9, 25, 15, B, 1), ST("Count3", "1", 1191, 578, 9, 25, 15, B, 1),
            ST("Price", "49.000", 1050.7f, 636.6f, 131.2f, 29.8f, 20, G, 2));
        ShopCard(g, "Pack_Deluxe", F2 + "gift3", 1305, 258, 271, 434,
            ST("Title", "DELUXE", 1398, 326, 76, 27, 16, OR, 1), ST("Coin", "1800", 1384, 512, 48, 25, 15, B, 1), ST("Gem", "29", 1487, 512, 26, 25, 15, B, 1),
            ST("Count1", "3", 1382, 576, 14, 25, 15, B, 1), ST("Count2", "3", 1443, 576, 14, 25, 15, B, 1), ST("Count3", "3", 1508, 576, 14, 25, 15, B, 1),
            ST("Price", "99.000", 1372, 636, 131.2f, 29.8f, 20, G, 2));
        // trang 2 (pack_ocean / pack_mint / pack_peach cạnh frame Shop): toạ độ chữ tính từ góc thẻ
        ShopCardLocal(g, "Pack_Premium", F2 + "gift4", 683 + P2, 258, 271, 434,
            ST("Title", "PREMIUM", 85, 68, 96, 27, 16, BL, 1), ST("Coin", "8000", 77, 252, 53, 25, 15, B, 1), ST("Gem", "95", 182, 252, 27, 25, 15, B, 1),
            ST("Count1", "6", 79, 322, 14, 25, 15, B, 1), ST("Count2", "6", 140, 322, 14, 25, 15, B, 1), ST("Count3", "6", 205, 322, 14, 25, 15, B, 1),
            ST("Price", "249.000", 66.7f, 376.6f, 131.2f, 29.8f, 20, G, 2));
        ShopCardLocal(g, "Pack_Ultimate", F2 + "gift5", 984 + P2, 258, 271, 434,
            ST("Title", "ULTIMATE", 84, 68, 98, 27, 16, MI, 1), ST("Coin", "20 400", 77, 252, 70, 25, 15, B, 1), ST("Gem", "218", 178, 250, 35, 25, 15, B, 1),
            ST("Count1", "10", 73, 318, 22, 25, 15, B, 1), ST("Count2", "10", 134, 318, 22, 25, 15, B, 1), ST("Count3", "10", 199, 318, 22, 25, 15, B, 1),
            ST("Price", "499.000", 66.7f, 376.6f, 131.2f, 29.8f, 20, G, 2));
        ShopCardLocal(g, "Pack_NoAds", F2 + "gift6", 1305 + P2, 258, 271, 434,
            ST("Title", "NO ADS", 97, 69, 76, 27, 16, PE, 1), ST("Gem", "10", 167, 315, 29, 34, 20, B, 1),
            ST("Price", "99.000", 66.7f, 376.6f, 131.2f, 29.8f, 20, G, 2));

        // ---- Items: 5 booster lẻ + 3 combo, trang 2: 4 booster + combo vàng ----
        // 2 dòng, mỗi dòng cuộn riêng: booster lẻ / combo
        var itA = ShopScroll(itemsPage, "BoosterRow", 317, 175);
        var itB = ShopScroll(itemsPage, "ComboRow", 497, 176);
        float[][] itPos = { new[] { 675f, 322, 770, 394, 14, 704, 436 }, new[] { 861f, 322, 952, 394, 22, 890, 436 }, new[] { 1052f, 322, 1141, 394, 26, 1081, 436 },
                            new[] { 1243f, 322, 1338, 394, 14, 1272, 436 }, new[] { 1432f, 323, 1523, 395, 22, 1461, 437 } };
        string[] itName = { "Hint_4", "Hint_12", "Hint_27", "Time_6", "Time_18" };
        string[] itAmt = { "4", "12", "27", "6", "18" };
        string[] itPrice = { "22.000", "49.000", "99.000", "22.000", "49.000" };
        for (int i = 0; i < 5; i++)
        {
            var q = itPos[i];
            ShopCard(itA, "Item_" + itName[i], F2 + "item" + (i + 1), q[0], q[1], 152, 165,
                ST("Amount", itAmt[i], q[2], q[3], q[4], 25, 15, B, 1), ST("Price", itPrice[i], q[5], q[6], 94.5f, 21.8f, 16, G, 2));
        }
        ShopCard(itB, "Combo_Small", F2 + "combo1", 675, 502, 267, 166,
            ST("Count1", "2", 838, 539, 13, 25, 15, B, 1), ST("Count2", "2", 910, 539, 13, 25, 15, B, 1), ST("Count3", "2", 881, 568, 13, 25, 15, B, 1),
            ST("Price", "22.000", 816, 617, 94.5f, 21.8f, 16, G, 2));
        ShopCard(itB, "Combo_Medium", F2 + "combo2", 969, 503, 267, 166,
            ST("Count1", "5", 1131, 540, 14, 25, 15, B, 1), ST("Count2", "5", 1203, 540, 14, 25, 15, B, 1), ST("Count3", "5", 1174, 569, 14, 25, 15, B, 1),
            ST("Price", "49.000", 1110, 618, 94.5f, 21.8f, 16, G, 2));
        ShopCard(itB, "Combo_Large", F2 + "combo3", 1263, 504, 267, 166,
            ST("Count1", "12", 1417, 541, 22, 25, 15, B, 1), ST("Count2", "12", 1489, 541, 22, 25, 15, B, 1), ST("Count3", "12", 1460, 570, 22, 25, 15, B, 1),
            ST("Price", "99.000", 1404, 619, 94.5f, 21.8f, 16, G, 2));
        // trang 2 (Group 14/15/17/18 + Group 19 - Yellow cạnh frame Shop - items)
        float[] it2X = { 675, 861, 1052, 1243 };
        string[] it2Name = { "Hint_41", "Plus1_3", "Plus1_7", "Plus1_16" };
        string[] it2Amt = { "41", "3", "7", "16" };
        float[] it2AX = { 91, 95, 96, 91 }, it2AW = { 23, 14, 13, 22 };
        string[] it2Price = { "99.000", "29.000", "49.000", "99.000" };
        for (int i = 0; i < 4; i++)
            ShopCardLocal(itA, "Item_" + it2Name[i], F2 + "item" + (i + 6), it2X[i] + P2, 322, 152, 165,
                ST("Amount", it2Amt[i], it2AX[i], 72, it2AW[i], 25, 15, B, 1), ST("Price", it2Price[i], 29, 114, 94.5f, 21.8f, 16, G, 2));
        ShopCardLocal(itB, "Combo_Huge", F2 + "combo4", 675 + P2, 502, 267, 166,
            ST("Count1", "38", 149, 37, 27, 25, 15, B, 1), ST("Count2", "38", 221, 37, 27, 25, 15, B, 1), ST("Count3", "38", 192, 66, 27, 25, 15, B, 1),
            ST("Price", "249.000", 141, 115, 94.5f, 21.8f, 16, G, 2));

        // ---- Coins & Gems: hàng vàng + hàng kim cương, trang 2: Kho vàng / Kho KC ----
        // 2 dòng, mỗi dòng cuộn riêng: vàng / kim cương
        var cgA = ShopScroll(coinsPage, "GoldRow", 303, 192);
        var cgB = ShopScroll(coinsPage, "GemRow", 494, 192);
        float[] cx = { 685, 865, 1045, 1225, 1405 };
        string[] gName = { "Gold_Bag", "Gold_Jar", "Gold_Envelope", "Gold_Chest", "Gold_Safe" };
        string[] eName = { "Gem_Bag", "Gem_Jar", "Gem_Pouch", "Gem_Chest", "Gem_Safe" };
        string[] gAmt = { "500", "1.500", "3.400", "5.000", "10.500" };
        string[] eAmt = { "10", "30", "68", "100", "210" };
        // số lượng đặt sát góc dưới-phải hình gói (mép phải hình - 8)
        float[][] gTx = { new[] { 786.7f, 40 }, new[] { 945.9f, 54 }, new[] { 1124.2f, 60 }, new[] { 1314.5f, 59 }, new[] { 1485.4f, 67 } };
        float[][] eTx = { new[] { 781.8f, 22 }, new[] { 955.6f, 27 }, new[] { 1138.8f, 27 }, new[] { 1323.1f, 35 }, new[] { 1499f, 35 } };
        string[] cPrice = { "22.000", "49.000", "99.000", "129.000", "249.000" };
        for (int i = 0; i < 5; i++)
        {
            ShopCard(cgA, gName[i], F2 + "gold" + (i + 1), cx[i], 308, 167, 182,
                ST("Amount", gAmt[i], gTx[i][0], 394, gTx[i][1], 25, 15, B, 1), ST("Price", cPrice[i], cx[i] + 38, 438, 94.5f, 21.8f, 16, G, 2));
            ShopCard(cgB, eName[i], F2 + "gem" + (i + 1), cx[i], 499, 167, 182,
                ST("Amount", eAmt[i], eTx[i][0], 585, eTx[i][1], 25, 15, B, 1), ST("Price", cPrice[i], cx[i] + 38, 629, 94.5f, 21.8f, 16, G, 2));
        }
        ShopCardLocal(cgA, "Gold_Vault", F2 + "gold6", 685 + P2, 308, 167, 182,
            ST("Amount", "22.700", 78, 86, 70, 25, 15, B, 1), ST("Price", "499.000", 38, 130, 94.5f, 21.8f, 16, G, 2));
        ShopCardLocal(cgB, "Gem_Vault", F2 + "gem6", 685 + P2, 499, 167, 182,
            ST("Amount", "454", 107, 86, 41, 25, 15, B, 1), ST("Price", "499.000", 38, 130, 94.5f, 21.8f, 16, G, 2));

        LayoutShopRow(g);
        LayoutShopRow(itA); LayoutShopRow(itB); LayoutShopRow(cgA); LayoutShopRow(cgB);
    }

    const float SHOP_ROW_MARGIN = 46f, SHOP_ROW_GAP = 24f;

    /// <summary>Xếp thẻ trong 1 dòng cách đều nhau (lề trái/phải bằng nhau, căn giữa theo chiều dọc) và đặt độ rộng vùng cuộn vừa khít.</summary>
    static void LayoutShopRow(Transform cards)
    {
        var rt = (RectTransform)cards;
        float x = SHOP_ROW_MARGIN, h = rt.sizeDelta.y;
        foreach (RectTransform c in cards)
        {
            c.anchoredPosition = new Vector2(x + c.sizeDelta.x / 2f, -h / 2f);
            x += c.sizeDelta.x + SHOP_ROW_GAP;
        }
        rt.sizeDelta = new Vector2(Mathf.Max(SHOP_VW, x - SHOP_ROW_GAP + SHOP_ROW_MARGIN), h);
    }

    /// <summary>Độ rộng vùng cuộn vừa khít các thẻ: lề phải bằng lề trái, để cuộn dừng đúng ở thẻ cuối.</summary>
    static void FitShopScroll(Transform cards)
    {
        float minX = float.MaxValue, maxX = 0f;
        foreach (RectTransform c in cards)
        {
            float half = c.sizeDelta.x / 2f;
            minX = Mathf.Min(minX, c.anchoredPosition.x - half);
            maxX = Mathf.Max(maxX, c.anchoredPosition.x + half);
        }
        var rt = (RectTransform)cards;
        rt.sizeDelta = new Vector2(Mathf.Max(SHOP_VW, maxX + Mathf.Max(0f, minX)), SHOP_VH);
    }

    /// <summary>Vùng cuộn ngang (cắt theo khung). Trả về content để đặt thẻ.</summary>
    static Transform ShopScroll(Transform page, string name, float vy = SHOP_VY, float vh = SHOP_VH)
    {
        var viewGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewGo.transform.SetParent(page, false);
        var view = viewGo.GetComponent<RectTransform>();
        Place(view, SHOP_VX, vy, SHOP_VW, vh);
        viewGo.GetComponent<Image>().color = new Color(1, 1, 1, 0); // nhận thao tác vuốt
        var contentGo = new GameObject("Cards", typeof(RectTransform));
        contentGo.transform.SetParent(view, false);
        var content = contentGo.GetComponent<RectTransform>();
        content.anchorMin = content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 1f);
        content.sizeDelta = new Vector2(SHOP_VW + SHOP_PAGE, vh);
        content.anchoredPosition = Vector2.zero;
        var sr = viewGo.GetComponent<ScrollRect>();
        sr.content = content; sr.viewport = view; sr.horizontal = true; sr.vertical = false;
        // cuộn liền mạch như Ranking: kéo tự do, có quán tính, nảy ở 2 đầu, không khớp trang
        sr.movementType = ScrollRect.MovementType.Elastic; sr.inertia = true; sr.scrollSensitivity = 40;
        _sx = SHOP_VX; _sy = vy;
        return content;
    }

    struct ShopText { public string name, text; public float x, y, w, h, sw; public int size; public Color stroke; }

    /// <summary>Chữ trên thẻ Shop (toạ độ Figma khung 1825x838, viền chữ = stroke trong Figma).</summary>
    static ShopText ST(string name, string text, float x, float y, float w, float h, int size, Color stroke, float sw) =>
        new ShopText { name = name, text = text, x = x, y = y, w = w, h = h, size = size, stroke = stroke, sw = sw };

    /// <summary>Thẻ Shop: ảnh nền (toạ độ Figma) + chữ; chữ "Price" kèm vùng bấm mua trong suốt trùng nút giá.</summary>
    static void ShopCard(Transform page, string name, string sprite, float x, float y, float w, float h, params ShopText[] texts)
    {
        var card = Img(page, name, sprite, x - _sx, y - _sy, w, h);
        card.raycastTarget = false;
        foreach (var t in texts)
        {
            var tx = TxtBox(card.transform, t.name, t.text, _rammetto, t.size, Color.white, t.x - x - 20, t.y - y, t.w + 40, t.h, TextAnchor.MiddleCenter);
            var ol = tx.gameObject.AddComponent<Outline>();
            ol.effectColor = t.stroke;
            ol.effectDistance = new Vector2(t.sw, -t.sw);
            if (t.name != "Price") continue;
            var hit = NewImage(card.transform, "BuyButton", null);
            hit.color = new Color(1, 1, 1, 0);
            Place(hit.rectTransform, t.x - x + t.w / 2f - 68, t.y - y + t.h / 2f - 26, 136, 52);
            hit.gameObject.AddComponent<Button>().targetGraphic = hit;
            hit.transform.SetSiblingIndex(0);
        }
    }

    /// <summary>Như ShopCard nhưng toạ độ chữ tính từ góc trên-trái thẻ (gói đặt ngoài frame trong Figma).</summary>
    static void ShopCardLocal(Transform page, string name, string sprite, float x, float y, float w, float h, params ShopText[] texts)
    {
        for (int i = 0; i < texts.Length; i++) { texts[i].x += x; texts[i].y += y; }
        ShopCard(page, name, sprite, x, y, w, h, texts);
    }

    /// <summary>Popup gói No Ads (pack_peach trong Figma) mở từ nút No Ads ở Home: thẻ gói phóng to giữa màn, chạm ra ngoài để đóng.</summary>
    public static UIPopup BuildNoAdsPopup(Transform parent)
    {
        if (_rammetto == null) _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        var root = PopupRoot(parent, "NoAdsPopup", true, out var content);
        const float W = 271f, H = 434f, S = 1.6f;
        _sx = _sy = 0f;
        ShopCardLocal(content, "Pack_NoAds", ART + "Shop/Figma2/noads_card", (FW - W) / 2f, (FH - H) / 2f, W, H,
            ST("Title", "NO ADS", 97, 69, 76, 27, 16, new Color(0.911f, 0.566f, 0.348f), 1), ST("Gem", "10", 167, 315, 29, 34, 20, new Color(0.439f, 0.208f, 0.098f), 1),
            ST("Price", "99.000", 66.7f, 376.6f, 131.2f, 29.8f, 20, new Color(0.118f, 0.541f, 0.063f), 2));
        var card = content.Find("Pack_NoAds");
        card.localScale = new Vector3(S, S, 1f);
        card.GetComponent<Image>().raycastTarget = true; // chạm vào thẻ không đóng popup, chỉ chạm ra ngoài mới đóng
        // Hình TV No Ads tách riêng để nhún nhảy + lắc nhẹ cho sinh động
        var icon = Img(card, "Icon", ART + "Shop/Figma2/noads_icon", 54, 113, 167, 161);
        icon.raycastTarget = false;
        SetPivot(icon.rectTransform, new Vector2(0.5f, 0.08f));
        Anim(icon.gameObject, speed: 0.7f, move: new Vector2(0f, 6f), hop: true, rot: 4f, scale: new Vector2(0.03f, -0.03f));
        return root;
    }

    // ---------------- PROFILE (Figma frame "profile") ----------------
    public static UIPopup BuildProfilePopup(Transform parent, GameObject hud)
    {
        if (_rammetto == null) _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        var A = ART + "Profile/";
        var root = PopupRoot(parent, "ProfilePopup", true, out var content);
        var pp = root.gameObject.AddComponent<ProfilePopup>();
        // nền popup xuất từ Figma (đã có tiêu đề, khung, nút tích, nút đóng, nút bút chì)
        Img(content, "Panel", A + "profile_bg", 402, 79, 1022, 680);

        // Ảnh lớn bên trái
        // cắt tròn ảnh lớn cho nằm gọn trong viền (như Mask group trong Figma)
        var mask = NewImage(content, "BigAvatarMask", Spr(A + "circle_mask"));
        Place(mask.rectTransform, 500, 213, 200, 200);
        mask.raycastTarget = false;
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var big = Img(mask.transform, "BigAvatar", A + "avatar_1", 0, 0, 200, 200);
        big.raycastTarget = false;
        pp.bigAvatar = big;
        var lv = TxtBox(content, "LevelText", "Level: 97", _rammetto, 28, Color.white, 475, 399, 250, 56, TextAnchor.MiddleCenter);
        var lvo = lv.gameObject.AddComponent<Outline>(); lvo.effectColor = Hex("a65a08"); lvo.effectDistance = new Vector2(2.5f, -2.5f);
        pp.levelText = lv;

        // Ô tên: InputField, chỉ cho sửa khi bấm nút bút chì
        // Ô nhập tên: vùng bấm trong suốt phủ ô tên (Figma "Ô tên"), chữ là con; bấm vào ô hoặc bút chì để sửa
        var field = NewImage(content, "NameField", null);
        field.color = new Color(1, 1, 1, 0);
        Place(field.rectTransform, 465, 508, 214, 54);
        var nameTxt = TxtBox(field.transform, "Text", "Tomata", _rammetto, 28, Hex("7a4a2e"), 0, 3.5f, 214, 47, TextAnchor.MiddleCenter);
        nameTxt.supportRichText = false;
        var input = field.gameObject.AddComponent<InputField>();
        input.targetGraphic = field; input.textComponent = nameTxt; input.characterLimit = 12;
        input.lineType = InputField.LineType.SingleLine; input.transition = Selectable.Transition.None;
        input.caretColor = Hex("7a4a2e"); input.customCaretColor = true; input.caretWidth = 3;
        input.selectionColor = new Color(1f, 0.75f, 0.3f, 0.5f);
        pp.nameInput = input;
        pp.editNameButton = HitButton(content, "BtnEditName", 682, 508, 54, 54);
        pp.confirmButton = HitButton(content, "BtnConfirm", 475, 615, 250, 65);
        pp.closeButton = HitButton(content, "BtnClose", 1296, 89, 127, 133);

        // Lưới ảnh đại diện 4x2
        var avatars = new Sprite[8];
        pp.cells = new ProfilePopup.Cell[8];
        pp.ringNormal = Spr(A + "avatar_ring");
        pp.ringSelected = Spr(A + "avatar_ring_sel");
        for (int i = 0; i < 8; i++)
        {
            float cx = 788 + (i % 4) * 148, cy = 274 + (i / 4) * 150;
            var ring = Img(content, "Avatar" + (i + 1), A + "avatar_ring", cx, cy, 128, 132);
            var b = ring.gameObject.AddComponent<Button>(); b.targetGraphic = ring; b.transition = Selectable.Transition.None;
            ring.alphaHitTestMinimumThreshold = 0f;
            var face = Img(ring.transform, "Face", A + "avatar_" + (i + 1), 8, 8, 112, 112);
            face.raycastTarget = false;
            avatars[i] = face.sprite;
            var badge = Img(ring.transform, "Badge", A + "avatar_badge", 92, -4, 40, 40);
            badge.raycastTarget = false;
            pp.cells[i] = new ProfilePopup.Cell { button = b, ring = ring, badge = badge.gameObject };
        }

        // Gắn dữ liệu người chơi trên HUD Home
        if (hud != null)
        {
            var p = hud.transform.Find("Profile");
            var ph = p.GetComponent<ProfileHud>() ?? p.gameObject.AddComponent<ProfileHud>();
            ph.avatar = p.Find("Avatar")?.GetComponent<Image>();
            ph.nameText = p.Find("NameText")?.GetComponent<Text>();
            ph.levelText = p.Find("LevelText")?.GetComponent<Text>();
            ph.avatars = avatars;
            EditorUtility.SetDirty(ph);
            pp.hud = ph;
        }
        return root;
    }

    // ---------------- DAILY TASK (Figma frame "daily task") ----------------
    public static UIPopup BuildDailyTaskPopup(Transform parent)
    {
        if (_nunitoBlack == null) _nunitoBlack = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Nunito-Black.ttf");
        if (_rammetto == null) _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        var A = ART + "DailyTask/";
        var root = PopupRoot(parent, "DailyTaskPopup", true, out var content);
        var dt = root.gameObject.AddComponent<DailyTaskPopup>();
        // lớp sau: khung + nền trời; nhân vật nhún nhảy; lớp trước: sách + bụi hoa trái
        Img(content, "Back", A + "task_back", 252, 47, 1321, 744);
        var ch = Img(content, "Character", A + "task_char", 267, 221, 412, 473);
        ch.raycastTarget = false;
        SetPivot(ch.rectTransform, new Vector2(0.5f, 0.12f));
        dt.character = ch.gameObject.AddComponent<UIIdleCharacter>(); // thở + động tác ngẫu nhiên, nhảy mừng khi CLAIM
        Img(content, "FrontLeft", A + "task_front_left", 288, 524, 411, 229).raycastTarget = false;

        float[][] rowPos = { new[] { 721f, 262 }, new[] { 716f, 411 }, new[] { 716f, 560 } };
        // icon nhiệm vụ (toạ độ trong ô) và vị trí số thưởng trên icon
        float[][] iconPos = { new[] { 28f, 28, 80, 80 }, new[] { 21f, 20, 90, 88 }, new[] { 20f, 26, 81, 82 } };
        dt.rows = new DailyTaskPopup.Row[rowPos.Length];
        for (int i = 0; i < rowPos.Length; i++)
        {
            var row = Img(content, "Task" + (i + 1), A + "task_row", rowPos[i][0], rowPos[i][1], 753, 133);
            var r = row.transform;
            var ic = iconPos[i];
            var icon = Img(r, "Icon", A + "icon_" + (i + 1), ic[0], ic[1], ic[2], ic[3]);
            icon.raycastTarget = false;
            var amt = TxtBox(r, "RewardAmount", "", _rammetto, 24, Color.white, 40, 71, 70, 41, TextAnchor.MiddleRight);
            var ao = amt.gameObject.AddComponent<Outline>(); ao.effectColor = Hex("783d22"); ao.effectDistance = new Vector2(1.5f, -1.5f);
            var title = TxtBox(r, "Title", "", _nunitoBlack, 26, Hex("7a4a2e"), 132, 10.5f, 280, 35, TextAnchor.MiddleLeft);
            var desc = TxtBox(r, "Description", "", _nunitoBlack, 17, Hex("b08a70"), 132, 45.5f, 280, 25, TextAnchor.MiddleLeft);
            var fill = Img(r, "Fill", A + "task_fill", 135, 85, 77, 23);
            fill.type = Image.Type.Sliced; fill.raycastTarget = false;
            var frt = fill.rectTransform;
            frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = new Vector2(135, -(85 + 23 / 2f));
            var count = TxtBox(r, "Count", "", _nunitoBlack, 24, Hex("7a4a2e"), 380, 77.5f, 60, 38, TextAnchor.MiddleLeft);
            var btnImg = Img(r, "Button", A + "btn_go", 545, 26.5f, 190, 81);
            var go = btnImg.gameObject.AddComponent<Button>(); go.targetGraphic = btnImg; go.transition = Selectable.Transition.None;
            var done = Img(r, "Done", A + "btn_done", 608, 31, 73, 71);
            done.raycastTarget = false;
            done.gameObject.SetActive(false);
            dt.rows[i] = new DailyTaskPopup.Row { title = title, description = desc, count = count, fill = fill, goButton = go, buttonImage = btnImg, icon = icon, rewardAmount = amt, doneMark = done.gameObject };
        }
        Img(content, "FrontBush", A + "task_front_bush", 1266, 574, 251, 172).raycastTarget = false;
        var dtTitle = Img(content, "Title", A + "task_title", 519, 15, 787, 262);
        dtTitle.raycastTarget = false;
        Anim(dtTitle.gameObject, speed: 0.4f, scale: new Vector2(0.012f, 0.012f)); // phập phồng nhẹ như tiêu đề Ranking
        dt.goSprite = Spr(A + "btn_go");
        dt.claimSprite = Spr(A + "btn_claim");
        dt.tasks = new[]
        {
            new DailyTaskPopup.Task { id = "find_items", title = "Find 3 hidden items", description = "Find items in any level", target = 3, icon = Spr(A + "icon_1"), rewardAmount = "3" },
            new DailyTaskPopup.Task { id = "win_levels", title = "Complete 5 levels", description = "Solve puzzles to clear levels", target = 5, icon = Spr(A + "icon_2"), rewardAmount = "" },
            new DailyTaskPopup.Task { id = "spend_gold", title = "Spend 100 gold", description = "Buy boosters in the shop", target = 1, icon = Spr(A + "icon_3"), rewardAmount = "50" },
        };
        return root;
    }

    /// <summary>Vùng bấm trong suốt đặt lên nút đã vẽ sẵn trong ảnh nền.</summary>
    static Button HitButton(Transform parent, string name, float x, float y, float w, float h)
    {
        var img = NewImage(parent, name, null);
        img.color = new Color(1, 1, 1, 0);
        Place(img.rectTransform, x, y, w, h);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.None;
        return b;
    }

    static UITabGroup.Tab ShopTab(Transform parent, string name, string label, float x, string sprite, GameObject page, int fontSize = 20)
    {
        var holder = new GameObject(name, typeof(RectTransform));
        holder.transform.SetParent(parent, false);
        Place(holder.GetComponent<RectTransform>(), x, 190, 260, 90);
        var bg = Img(holder.transform, "Bg", sprite, 16, 6, 228, 84);
        var b = holder.AddComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.None;
        var t = TxtBox(holder.transform, "Label", label, _rammetto, fontSize, Color.white, 0, 26, 260, 34, TextAnchor.MiddleCenter);
        return new UITabGroup.Tab { button = b, background = bg, label = t, page = page };
    }

    // ---------------- COLLECTION ----------------
    static UIPopup BuildCollection(Transform parent, Canvas[] currency)
    {
        // Figma (frame collection): popup trên nền Home tối, chạm ra ngoài để đóng
        var root = PopupRoot(parent, "CollectionScreen", true, out var popupContent);
        var C = ART + "Collection/";
        // Bố cục sách giữ toạ độ cũ, phóng to 131.168/118 và dời (-121.23, -95.39) cho khớp Figma
        var layoutGo = new GameObject("BookLayout", typeof(RectTransform));
        layoutGo.transform.SetParent(popupContent, false);
        var content = layoutGo.GetComponent<RectTransform>();
        Stretch(content);
        const float BS = 131.168f / 118f;
        content.localScale = new Vector3(BS, BS, 1f);
        content.anchoredPosition = new Vector2(-121.23f - (1f - BS) * FW / 2f, 95.39f + (1f - BS) * FH / 2f);

        Img(content, "Book", C + "book", 244, 124, 1371, 677);

        var cs = root.gameObject.AddComponent<CollectionScreen>();

        // Tabs
        var tabsGo = new GameObject("Tabs", typeof(RectTransform));
        tabsGo.transform.SetParent(content, false);
        Stretch(tabsGo.GetComponent<RectTransform>());
        var tg = tabsGo.AddComponent<UITabGroup>();
        tg.activeSprite = Spr(C + "tab_active");
        tg.inactiveSprite = Spr(C + "tab_inactive");
        tg.activeLabel = Hex("7a3b12");
        tg.inactiveLabel = Hex("8a4a2e");
        tg.tabs = new[]
        {
            CollTab(tabsGo.transform, "TabCharacters", "Characters", 884, 956, 171, C + "tab_active", C + "tab_icon_characters", 890, 165),
            CollTab(tabsGo.transform, "TabPets", "Pets", 1168, 1288, 173, C + "tab_inactive", C + "tab_icon_pets", 1227, 163),
        };
        tg.selected = 0;
        cs.tabs = tg;

        // Lưới ô
        var mask = Spr(C + "slot_mask");
        var grid = Group(content, "Grid");
        cs.slots = new CollectionScreen.Slot[15];
        for (int i = 0; i < 15; i++)
        {
            int col = i % 5, row = i / 5;
            float x = 831.5f + col * 132f, y = 238f + row * 132f;
            var slotGo = new GameObject("Slot" + (i + 1), typeof(RectTransform));
            slotGo.transform.SetParent(grid, false);
            Place(slotGo.GetComponent<RectTransform>(), x, y, 118, 122);
            var bgImg = NewImage(slotGo.transform, "Bg", Spr(C + "slot_normal"));
            Place(bgImg.rectTransform, 0, 0, 118, 122);
            var clip = NewImage(slotGo.transform, "Clip", mask);
            Place(clip.rectTransform, 0, 0, 118, 118);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var icon = NewImage(clip.transform, "Icon", null);
            icon.raycastTarget = false;
            Place(icon.rectTransform, 0, 0, 118, 118);
            var border = NewImage(slotGo.transform, "Border", Spr(C + "slot_border_normal"));
            border.raycastTarget = false;
            Place(border.rectTransform, 0, 0, 118, 118);
            var b = slotGo.AddComponent<Button>();
            b.targetGraphic = bgImg;
            b.transition = Selectable.Transition.None;
            cs.slots[i] = new CollectionScreen.Slot { button = b, background = bgImg, icon = icon, border = border };
        }
        cs.slotNormal = Spr(C + "slot_normal");
        cs.slotSelected = Spr(C + "slot_selected");
        cs.borderNormal = Spr(C + "slot_border_normal");
        cs.borderSelected = Spr(C + "slot_border_selected");

        // Phân trang
        var prev = Img(content, "BtnPrev", C + "btn_prev", 1021.5f, 638, 54, 58);
        var next = Img(content, "BtnNext", C + "btn_next", 1233.5f, 638, 54, 58);
        cs.prevButton = prev.gameObject.AddComponent<Button>();
        cs.nextButton = next.gameObject.AddComponent<Button>();
        Img(content, "PageBg", C + "page_bg", 1089.5f, 642, 130, 46);
        cs.pageLabel = TxtBox(content, "PageLabel", "1/2", _nunitoBlack, 28, Hex("7a3b12"), 1089.5f, 642, 130, 46, TextAnchor.MiddleCenter);

        // Chi tiết bên trái
        Img(content, "StandingMat", C + "standing_mat", 462, 433, 278, 98).raycastTarget = false;
        var floatGroup = Group(content, "DetailFloat");
        Anim(floatGroup.gameObject, speed: 0.45f, move: new Vector2(0, 5));
        var detail = Img(floatGroup, "DetailImage", C + "Art/detective", 524.18f, 242, 153.649f, 232);
        detail.raycastTarget = false;
        cs.detailImage = detail;
        var spk = Img(content, "Sparkles", C + "sparkles", 454, 279, 302, 160);
        spk.raycastTarget = false;
        spk.gameObject.AddComponent<UITwinkle>();
        Img(content, "NamePlate", C + "name_plate", 426, 529, 322, 107);
        ImgCenter(content, "Magnifier", C + "magnifier", 480.5f, 645.2f);
        var desc = TxtBox(content, "Description", "A curious detective\nalways on the case!", _nunitoBold, 21, Hex("8e5e45"), 503, 622, 240, 50, TextAnchor.UpperLeft);
        desc.lineSpacing = 0.85f;
        cs.description = desc;

        // Dữ liệu
        cs.categories = new[]
        {
            new CollectionScreen.Category { name = "Characters", entries = CharEntries(C) },
            new CollectionScreen.Category { name = "Pets", entries = PetEntries(C) },
        };

        tabsGo.transform.SetAsLastSibling();
        return root;
    }

    static CollectionScreen.Entry[] CharEntries(string C)
    {
        string A = C + "Art/";
        var list = new System.Collections.Generic.List<CollectionScreen.Entry>
        {
            E("detective", C + "icon_detective", new Rect(15.5f, 10, 87, 108), A + "detective", "A curious detective\nalways on the case!", new Rect(524.18f, 242, 153.649f, 232)),
            E("pirate", C + "icon_pirate", new Rect(11.5f, 3, 95, 115), A + "pirate", "", new Rect(485.6f, 238.4f, 227.9f, 249.4f)),
            E("witch", C + "icon_witch", new Rect(0, 0, 118, 118), A + "witch", "", new Rect(499.7f, 241.7f, 202.9f, 232.3f)),
            E("cat_girl", C + "icon_cat_girl", new Rect(4.5f, 10, 109, 108), A + "cat_girl", "", new Rect(512.5f, 241.4f, 177.6f, 232.7f)),
            E("char_5", C + "icon_char_5", new Rect(0, 6, 118, 112), A + "char_5", "", new Rect(495.3f, 239.4f, 218.5f, 239.1f)),
            new CollectionScreen.Entry { id = "empty_6", empty = true },
            E("mushroom", C + "icon_mushroom", new Rect(0, 6, 118, 112), A + "mushroom", "", new Rect(446.4f, 204.7f, 311.9f, 308.4f)),
            new CollectionScreen.Entry { id = "empty_8", empty = true },
            E("alien_boy", C + "icon_alien_boy", new Rect(12, 6, 94, 112), A + "alien_boy", "", new Rect(529.8f, 241.5f, 142.8f, 232.5f)),
            E("char_10", C + "icon_char_10", new Rect(0, 6, 118, 112), A + "char_10_single", "", new Rect(485.4f, 186.8f, 245.2f, 325.4f)),
        };
        for (int i = 0; i < 20; i++) list.Add(Locked("char_locked_" + (i + 1), C + "char_locked_" + (i % 5 + 1)));
        return list.ToArray();
    }

    static CollectionScreen.Entry[] PetEntries(string C)
    {
        string A = C + "Art/";
        var r = new Rect(0, 10, 118, 108);
        var list = new System.Collections.Generic.List<CollectionScreen.Entry>
        {
            E("witch_cat", C + "icon_pet_witch_cat", r, A + "pet_witch_cat", "A little witch cat\nfull of sparkly magic!", new Rect(496.52f, 278, 208.955f, 200)),
            E("pet_2", C + "icon_pet_2", r, A + "pet_2", "", new Rect(480.3f, 280.9f, 237.3f, 197.8f)),
            E("pet_3", C + "icon_pet_3", r, A + "pet_3", "", new Rect(490.0f, 281.0f, 207.1f, 197.6f)),
            E("pet_4", C + "icon_pet_4", r, A + "pet_4", "", new Rect(495.4f, 285.4f, 206.0f, 188.5f)),
            E("pet_5", C + "icon_pet_5", r, A + "pet_5", "", new Rect(494.9f, 277.0f, 220.3f, 201.3f)),
        };
        for (int i = 0; i < 25; i++) list.Add(Locked("pet_locked_" + (i + 1), C + "pet_locked_" + (i % 5 + 1)));
        return list.ToArray();
    }

    static CollectionScreen.Entry E(string id, string icon, Rect r, string detail, string desc = "", Rect detailRect = default)
    {
        var e = new CollectionScreen.Entry { id = id, icon = Spr(icon), iconRect = r, description = desc, detail = Spr(detail) };
        if (detailRect.width > 0) e.detailRect = detailRect;
        else
        {
            float aspect = e.detail != null ? e.detail.rect.width / e.detail.rect.height : 0.66f;
            float h = 232f, w = h * aspect;
            if (w > 240f) { w = 240f; h = w / aspect; }
            e.detailRect = new Rect(601f - w / 2f, 474f - h, w, h);
        }
        return e;
    }

    static CollectionScreen.Entry Locked(string id, string art) =>
        new CollectionScreen.Entry { id = id, locked = true, lockedArt = Spr(art) };

    static UITabGroup.Tab CollTab(Transform parent, string name, string label, float x, float labelX, float labelY, string sprite, string icon, float ix, float iy)
    {
        var holder = new GameObject(name, typeof(RectTransform));
        holder.transform.SetParent(parent, false);
        Stretch(holder.GetComponent<RectTransform>());
        var bg = Img(holder.transform, "Bg", sprite, x, 156, 270, 72);
        var b = bg.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        var t = TxtBox(holder.transform, "Label", label, _rammetto, 27, Color.white, labelX, labelY, 200, 46, TextAnchor.UpperLeft);
        t.raycastTarget = false;
        Img(holder.transform, "Icon", icon, ix, iy, 63, 54).raycastTarget = false;
        return new UITabGroup.Tab { button = b, background = bg, label = t };
    }

    // ---------------- RANKING ----------------
    static UIPopup BuildRanking(Transform parent)
    {
        var root = PopupRoot(parent, "RankingPopup", true, out var content);
        var R = ART + "Ranking/";
        var brown = Hex("7a3a17");
        Img(content, "Panel", R + "panel", 307, 0, 1210, 807);
        var rp = root.gameObject.AddComponent<RankingPopup>();

        // Vùng cuộn: 5 hàng đầu đúng toạ độ Figma, kéo xuống để xem tới hạng 20
        const int COUNT = 20;
        const float VX = 440f, VY = 238f, VW = 945f, VH = 500f, PITCH = 96.96f;
        var viewGo = new GameObject("RankScroll", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
        viewGo.transform.SetParent(content, false);
        var view = viewGo.GetComponent<RectTransform>();
        Place(view, VX, VY, VW, VH);
        viewGo.GetComponent<Image>().color = new Color(1, 1, 1, 0); // nhận thao tác kéo
        viewGo.GetComponent<RectMask2D>().softness = new Vector2Int(0, 14); // mờ dần ở mép trên/dưới
        var listGo = new GameObject("Rows", typeof(RectTransform));
        listGo.transform.SetParent(view, false);
        var list = listGo.GetComponent<RectTransform>();
        list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f);
        list.pivot = new Vector2(0.5f, 1f);
        float lastY = 642.07f + PITCH * (COUNT - 5);
        list.sizeDelta = new Vector2(0f, lastY + 86.96f - VY + 10f);
        list.anchoredPosition = Vector2.zero;
        var sr = viewGo.GetComponent<ScrollRect>();
        sr.content = list; sr.viewport = view; sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic; sr.inertia = true; sr.decelerationRate = 0.135f; sr.scrollSensitivity = 40f;
        rp.scroll = sr;

        // Lớp toạ độ Figma bên trong danh sách (trừ gốc vùng cuộn)
        var figGo = new GameObject("FigmaSpace", typeof(RectTransform));
        figGo.transform.SetParent(list, false);
        var fig = figGo.GetComponent<RectTransform>();
        fig.anchorMin = fig.anchorMax = new Vector2(0f, 1f); fig.pivot = new Vector2(0f, 1f);
        fig.sizeDelta = new Vector2(FW, FH); fig.anchoredPosition = new Vector2(-VX, VY);

        float[] topY = { 251f, 349.57f, 448.15f, 545.11f, 642.07f };
        float[] topH = { 88.57f, 88.57f, 86.96f, 86.96f, 86.96f };
        rp.rows = new RankingPopup.Row[COUNT];
        for (int i = 0; i < COUNT; i++)
        {
            float y = i < 5 ? topY[i] : 642.07f + PITCH * (i - 4);
            float h = i < 5 ? topH[i] : 86.96f;
            float dy = y - (i < 5 ? topY[i] : 642.07f); // hàng 6+ lặp lại bố cục hàng 5
            int style = i < 3 ? i + 1 : 4;
            // vị trí các phần trong hàng theo Figma (tương đối với đỉnh hàng)
            float barY = (i < 5 ? new[] { 265f, 363.92f, 461.89f, 558.27f, 655.05f }[i] : 655.05f + dy);
            float pillY = (i < 5 ? new[] { 265.49f, 364.07f, 461.84f, 558f, 655f }[i] : 655f + dy);
            float cupY = (i < 5 ? new[] { 254f, 355f, 453f, 550f, 647f }[i] : 647f + dy);
            float avY = (i < 5 ? new[] { 253f, 353f, 451f, 544f, 643f }[i] : 643f + dy);
            var row = Group(fig, "Row" + (i + 1));
            string s = style.ToString();
            Img(row, "Bg", R + "row_bg_" + s, 453, y, 917.95f, h).raycastTarget = false;
            Img(row, "NameBar", R + "name_bar_" + s, 695.22f, barY, 348, 54).raycastTarget = false;
            Img(row, "ScorePill", R + "score_pill_" + s, 1133.4f, pillY, 186.8f, 53.14f).raycastTarget = false;
            Img(row, "Trophy", R + "trophy", 1107, cupY, 78, 70.7f).raycastTarget = false;
            var av = Img(row, "Avatar", R + "avatar_frame", 614, avY, 81, 81);
            av.raycastTarget = false;
            if (i < 3) Img(row, "Badge", R + "badge_" + (i + 1), 477, new[] { 244f, 343f, 441f }[i], 100, 98).raycastTarget = false;
            else
            {
                // số hạng: căn giữa theo cột huy hiệu và mặt trên của hàng (bỏ phần đế 7px)
                var rank = TxtBox(row, "Rank", (i + 1).ToString(), _rammetto, i < 9 ? 50 : 42, brown, 477, y, 100, h - 7f, TextAnchor.MiddleCenter);
                rank.rectTransform.anchoredPosition += new Vector2(0f, RANK_NUDGE);
            }
            // tên + điểm: để trống như Figma, điền bằng RankingPopup.SetRow
            var nameT = TxtBox(row, "Name", "", _nunitoBlack, 28, brown, 715.22f, barY, 308, 54, TextAnchor.MiddleLeft);
            var scoreT = TxtBox(row, "Score", "", _rammetto, 24, brown, 1185f, pillY, 125, 53.14f, TextAnchor.MiddleCenter);
            rp.rows[i] = new RankingPopup.Row { nameText = nameT, scoreText = scoreT, avatar = av };
        }

        var title = Img(content, "Title", R + "title", 593, 16, 638, 212);
        title.raycastTarget = false;
        Anim(title.gameObject, speed: 0.4f, scale: new Vector2(0.012f, 0.012f));
        return root;
    }

    /// <summary>Bù lệch dọc của font Rammetto (chữ số nằm thấp hơn tâm dòng).</summary>
    const float RANK_NUDGE = -2.5f;

    // ---------------- HELPERS ----------------
    static HomeElement Anim(GameObject go, float speed = 0.5f, float phase = 0f, Vector2 move = default, bool hop = false, float rot = 0f, Vector2 scale = default)
    {
        var h = go.AddComponent<HomeElement>();
        h.speed = speed; h.phase = phase; h.moveAmplitude = move; h.hop = hop; h.rotateAmplitude = rot; h.scaleAmplitude = scale;
        return h;
    }

    /// <summary>Lá cây đung đưa quanh điểm treo (pivot).</summary>
    static void Sway(Image img, Vector2 pivot, float degrees, float speed, float phase)
    {
        img.raycastTarget = false;
        SetPivot(img.rectTransform, pivot);
        Anim(img.gameObject, speed: speed, phase: phase, rot: degrees);
    }

    /// <summary>Đổi pivot nhưng giữ nguyên vị trí hiển thị.</summary>
    static void SetPivot(RectTransform rt, Vector2 pivot)
    {
        var size = rt.rect.size;
        var delta = pivot - rt.pivot;
        rt.pivot = pivot;
        rt.anchoredPosition += new Vector2(delta.x * size.x, delta.y * size.y);
    }
    static UIPopup PopupRoot(Transform parent, string name, bool dim, out RectTransform content)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>());
        var p = go.AddComponent<UIPopup>();
        if (dim)
        {
            var d = NewImage(go.transform, "Dim", Spr(ART + "Common/white"));
            // Figma: đen 69%. Project dùng Linear color space nên cần alpha cao hơn để tối tương đương.
            d.color = new Color(0, 0, 0, PlayerSettings.colorSpace == ColorSpace.Linear ? 0.85f : 0.69f);
            Stretch(d.rectTransform);
            var b = d.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            p.dimButton = b;
        }
        var c = new GameObject("Content", typeof(RectTransform));
        c.transform.SetParent(go.transform, false);
        content = c.GetComponent<RectTransform>();
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
        content.sizeDelta = new Vector2(FW, FH);
        p.content = dim ? content : null;
        return p;
    }

    static Canvas EnsureSubCanvas(Transform t)
    {
        if (t == null) return null;
        var c = t.GetComponent<Canvas>();
        if (c == null) c = t.gameObject.AddComponent<Canvas>();
        c.overrideSorting = false;
        if (t.GetComponent<GraphicRaycaster>() == null) t.gameObject.AddComponent<GraphicRaycaster>();
        return c;
    }

    static void Wire(GameObject hud, string path, UIPopup popup)
    {
        var t = hud.transform.Find(path);
        if (t == null) { Debug.LogWarning("Không thấy " + path); return; }
        var b = t.GetComponent<Button>();
        for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            if (b.onClick.GetPersistentTarget(i) is UIPopup) UnityEventTools.RemovePersistentListener(b.onClick, i);
        UnityEventTools.AddPersistentListener(b.onClick, popup.Open);
        EditorUtility.SetDirty(b);
    }

    static void Btn(Image img, Object target, string method)
    {
        var b = img.gameObject.GetComponent<Button>() ?? img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var action = System.Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction), target, method) as UnityEngine.Events.UnityAction;
        UnityEventTools.AddPersistentListener(b.onClick, action);
    }

    static Transform Group(Transform parent, string name)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        Stretch(g.GetComponent<RectTransform>());
        return g.transform;
    }

    static Sprite Spr(string pathNoExt) => AssetDatabase.LoadAssetAtPath<Sprite>(pathNoExt + ".png");

    static Image NewImage(Transform parent, string name, Sprite s)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = s;
        return img;
    }

    /// <summary>Ảnh đặt theo khung Figma (x, y góc trên-trái, w, h).</summary>
    static Image Img(Transform parent, string name, string sprite, float x, float y, float w, float h)
    {
        var img = NewImage(parent, name, Spr(sprite));
        if (img.sprite == null) Debug.LogWarning("Thiếu sprite " + sprite);
        // Chỉ nhận chạm ở phần có hình (bỏ qua vùng trong suốt) để chạm ra ngoài khung là đóng popup
        else if (img.sprite.texture.isReadable) img.alphaHitTestMinimumThreshold = 0.1f;
        Place(img.rectTransform, x, y, w, h);
        return img;
    }

    /// <summary>Ảnh export @2x: kích thước = pixel/2, đặt tâm tại (cx, cy).</summary>
    static Image ImgCenter(Transform parent, string name, string sprite, float cx, float cy)
    {
        var img = NewImage(parent, name, Spr(sprite));
        var w = img.sprite != null ? img.sprite.rect.width / 2f : 10f;
        var h = img.sprite != null ? img.sprite.rect.height / 2f : 10f;
        Place(img.rectTransform, cx - w / 2f, cy - h / 2f, w, h);
        return img;
    }

    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        var parent = rt.parent as RectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2f, -(y + h / 2f));
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    /// <summary>Chữ căn giữa theo trục x = cx, mép trên = top (như Figma -translate-x-1/2).</summary>
    static Text TxtCenter(Transform parent, string name, string text, Font f, int size, Color c, float cx, float top)
    {
        float w = 600f, h = size * 1.6f;
        return TxtBox(parent, name, text, f, size, c, cx - w / 2f, top, w, h, TextAnchor.UpperCenter);
    }

    static Text TxtBox(Transform parent, string name, string text, Font f, int size, Color c, float x, float y, float w, float h, TextAnchor a)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.text = text; t.font = f; t.fontSize = size; t.color = c; t.alignment = a;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        Place(t.rectTransform, x, y, w, h);
        return t;
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var c);
        return c;
    }
}
