using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Dựng scene Level1 từ sprite trong Assets/Art/Level1, theo toạ độ frame Figma 1850x850
/// ("Level 1 - Outside/Inside (layers)"). Menu: Tools → Level 1 → Build Scene.
/// Chạy lại sẽ dựng lại toàn bộ scene (sửa tay trong scene sẽ mất).
/// </summary>
public static class Level1Builder
{
    public const string Art = "Assets/Art/Level1/";
    const string ScenePath = "Assets/Scenes/Level1.unity";
    public const float W = 1850, H = 850, PPU = 100;

    public static Font _nunito, _rammetto, _display, _spray;

    [MenuItem("Tools/Level 1/Build Scene")]
    public static void Build()
    {
        // Dựng trong scene mở thêm (Additive) để không đụng scene đang mở
        var prev = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var existing = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
        if (existing.IsValid() && existing.isLoaded) EditorSceneManager.CloseScene(existing, true);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        _nunito = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Nunito-Black.ttf");
        _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PaytoneOne-Regular.ttf");
        _display = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        _spray = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RubikSprayPaint-Regular.ttf");

        // ---------- Camera ----------
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = H / PPU / 2f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.96f, 0.85f, 0.65f);
        camGo.transform.position = new Vector3(0, 0, -10);
        camGo.AddComponent<AudioListener>();
        var fit = camGo.AddComponent<CameraFitBackground>();
        fit.fitWholeImage = true;

        var ctrlGo = new GameObject("Level1");
        var ctrl = ctrlGo.AddComponent<Level1Controller>();
        ctrl.cam = cam;
        ctrl.pickupSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/item_pickup.mp3");
        ctrl.voiceSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/voice_babble.mp3");
        ctrl.levelMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/music_level_bakery.mp3");

        // ---------- Cảnh ngoài ----------
        var outside = new GameObject("Scene_Outside");
        var bgOut = Sprite(outside.transform, "bg_bakery_front", 0, 0, 1850, 850, 0);
        fit.background = bgOut;
        BgFill(outside.transform, "bg_bakery_front");
        ctrl.doorHinge = Hinge(outside.transform, "DoorHinge", "door_closed", 1366, 316, 274, 358, 5, "door", out var door);
        ctrl.door = door;
        ctrl.doorway = Zone(outside.transform, "doorway", 1380, 316, 250, 358);
        var key = Sprite(outside.transform, "icon_key", 1292, 612, 50, 72, 4);
        key.transform.rotation = Quaternion.Euler(0, 0, -70);
        ctrl.key = Click(key, "key").gameObject;
        ctrl.pot = Click(Sprite(outside.transform, "flower_pot", 1247, 495, 140, 210, 6), "pot").transform;
        ctrl.broom = Click(Sprite(outside.transform, "broom", 1619, 425, 113, 275, 5), "broom").gameObject;
        ctrl.eggBasket = Click(Sprite(outside.transform, "egg_basket", 1732, 504, 118, 170, 5), "egg_basket").gameObject;

        // ---------- Cảnh trong ----------
        var inside = new GameObject("Scene_Inside");
        Sprite(inside.transform, "bg_kitchen", 0, 0, 1850, 850, 0);
        BgFill(inside.transform, "bg_kitchen");
        Sprite(inside.transform, "icon_butter", 672, 430, 110, 84, 4).name = "butter";
        ctrl.butter = Click(inside.transform.Find("butter").GetComponent<SpriteRenderer>(), "butter").gameObject;
        ctrl.fridgeHinge = Hinge(inside.transform, "FridgeHinge", "fridge_door", 593, 272, 268, 330, 6, "fridge", out var fridge);
        ctrl.fridge = fridge;
        Sprite(inside.transform, "table_front", 778, 482, 110, 120, 7);
        ctrl.ovenHinge = Hinge(inside.transform, "OvenHinge", "oven_door", 1625, 231, 225, 291, 5, null, out _);
        ctrl.ovenDoor = ctrl.ovenHinge.GetComponentInChildren<SpriteRenderer>();
        Zone(inside.transform, "oven", 1560, 140, 290, 420);
        ctrl.flourSack = Click(Sprite(inside.transform, "flour_sack", 828, 34, 135, 160, 5), "flour_sack").gameObject;
        ctrl.cakeTin = Click(Sprite(inside.transform, "cake_tin", 1080, 20, 170, 80, 8), "cake_tin").transform;
        var fall = new GameObject("CakeTinFallTo");
        fall.transform.SetParent(inside.transform, false);
        fall.transform.position = ToWorld(830, 440, 170, 80);
        ctrl.cakeTinFallTo = fall.transform;
        ctrl.cakeResult = Sprite(inside.transform, "icon_cake", 1660, 330, 150, 155, 15).gameObject;

        ctrl.sceneRoots = new[] { outside, inside };

        // ---------- Nhân vật (có ở cả 2 cảnh) ----------
        var chars = new GameObject("Characters");
        var detective = Sprite(chars.transform, "char_detective", 18, 262, 318, 480, 20);
        var grandma = Sprite(chars.transform, "npc_grandma", 246, 313, 440, 459, 21);
        // Gốc ở chân để nhảy/nén người trông tự nhiên
        ctrl.celebrators = new[] { FeetPivot(detective, 18, 262, 318, 480), FeetPivot(grandma, 246, 313, 440, 459) };
        Click(grandma, "grandma");
        var hand = Sprite(chars.transform, "hand_pointer", 0, 0, 124, 124, 40);
        hand.gameObject.SetActive(false);
        ctrl.hand = hand;

        var items1 = new[]
        {
            Def("key", "icon_key"), Def("broom", "broom"), Def("egg", "icon_egg"), Def("flour", "flour_sack"),
            Def("butter", "icon_butter"), Def("cake_tin", "cake_tin"),
            Def("mix", "icon_mix_partial"), Def("batter", "icon_batter")
        };
        BuildUI(ctrl, chars.transform, items1, out var setBtn, out var backBtn);
        ctrl.settingsButton = setBtn; ctrl.backButton = backBtn;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuild();
        if (prev.IsValid() && prev != scene)
        {
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(prev);
            EditorSceneManager.CloseScene(scene, true);
        }
        Debug.Log("Level1 built: " + ScenePath);
    }

    /// <summary>Dựng phần dùng chung cho mọi màn: bong bóng thoại, HUD, túi đồ, booster, popup Setting/Thua/Thắng, EventSystem.</summary>
    public static void BuildUI(LevelController ctrl, Transform chars, LevelInventory.ItemDef[] items, out Button settingsButton, out Button backButton)
    {
        InitFonts();
        // Bong bóng thoại (Canvas world-space trên đầu bà)
        var bubbleCanvasGo = new GameObject("BubbleCanvas", typeof(Canvas));
        bubbleCanvasGo.transform.SetParent(chars, false);
        var bc = bubbleCanvasGo.GetComponent<Canvas>();
        bc.renderMode = RenderMode.WorldSpace;
        bc.sortingOrder = 50;
        var bcRt = (RectTransform)bubbleCanvasGo.transform;
        bcRt.sizeDelta = new Vector2(W, H);
        bcRt.localScale = Vector3.one / PPU;
        bcRt.position = Vector3.zero;
        var bubble = Panel(bcRt, "Bubble", new Vector2(700, 255) - new Vector2(W / 2, H / 2), new Vector2(620, 140), new Color(1f, 0.98f, 0.9f));
        bubble.anchoredPosition = new Vector2(700 - W / 2, H / 2 - 230);
        var ol = bubble.gameObject.AddComponent<Outline>();
        ol.effectColor = new Color(0.45f, 0.27f, 0.15f);
        ol.effectDistance = new Vector2(4, -4);
        var bt = Label(bubble, "Text", "", 34, _nunito, new Color(0.38f, 0.22f, 0.12f), Vector2.zero, new Vector2(580, 120));
        bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 20; bt.resizeTextMaxSize = 34;
        ctrl.bubble = bubble.gameObject;
        ctrl.bubbleText = bt;

        // ---------- HUD ----------
        var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1825, 838);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = 1f;
        var hudRoot = (RectTransform)canvasGo.transform;
        // Khung 1850x850 đúng như frame Figma, luôn nằm giữa và khớp với ảnh nền (camera hiện đủ cả frame).
        // Mọi phần HUD đặt theo toạ độ Figma bên trong khung này.
        var frameGo = new GameObject("Frame", typeof(RectTransform));
        var hud = (RectTransform)frameGo.transform;
        hud.SetParent(hudRoot, false);
        hud.anchorMin = hud.anchorMax = new Vector2(0.5f, 0.5f);
        hud.sizeDelta = new Vector2(W, H);

        var brownStroke = new Color32(108, 44, 16, 255);

        // Đồng hồ (Figma: chữ trắng viền nâu, Rammetto One 24)
        Img(hud, "Timer", Art + "hud_timer.png", 788, 0, 274, 99, Corner.TC, false);
        ctrl.timerText = HudLabel(hud, "TimerText", "05:00", 24, _display, Color.white, 902, 27, 110, 41, Corner.TC);
        Stroke(ctrl.timerText, brownStroke, 2.2f);
        ctrl.timerNormal = Color.white;

        // Vàng (ảnh thanh xuất thẳng từ Figma, chữ trắng Rammetto One 27 căn phải)
        Img(hud, "CoinBar", Art + "hud_coin_bar.png", 1415, 26, 260, 87, Corner.TR, false);
        // Số xu: đặt giống hệt thanh vàng ở Home (cách mép thanh 84,27; 110x34; căn giữa; bóng chữ nâu)
        ctrl.coinText = HudLabel(hud, "CoinText", "9706", 27, _display, Color.white, 1415 + 84, 26 + 27, 110, 34, Corner.TR);
        ctrl.coinText.horizontalOverflow = HorizontalWrapMode.Overflow;
        var coinShadow = ctrl.coinText.gameObject.AddComponent<Shadow>();
        coinShadow.effectColor = new Color(0.2f, 0.12f, 0.05f, 0.6f);
        coinShadow.effectDistance = new Vector2(1.5f, -1.5f);

        // Setting & nút ra ngoài
        settingsButton = Img(hud, "BtnSettings", Art + "hud_settings.png", 1711, 29, 74, 74, Corner.TR, true).gameObject.AddComponent<Button>();
        backButton = Img(hud, "BtnOutside", "Assets/Art/Popups/Collection/btn_back.png", 26, 22, 124, 124, Corner.TL, true).gameObject.AddComponent<Button>();

        // Túi đồ
        Img(hud, "InventoryBar", Art + "inv_bar.png", 511, 620, 891, 230, Corner.BC, false);
        var inv = canvasGo.AddComponent<LevelInventory>();
        inv.slots = new LevelInventorySlot[6];
        for (int i = 0; i < 6; i++)
        {
            var slot = Img(hud, "Slot" + i, Art + "inv_slot.png", 587 + 128 * i, 712, 98, 97, Corner.BC, true);
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            var irt = (RectTransform)icon.transform;
            irt.SetParent(slot, false);
            irt.sizeDelta = new Vector2(70, 70);
            var img = icon.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            var s = slot.gameObject.AddComponent<LevelInventorySlot>();
            s.icon = img;
            inv.slots[i] = s;
        }
        inv.items = items;
        ctrl.inventory = inv;

        // Booster
        ctrl.boosterLocked = Img(hud, "BoosterLocked", Art + "booster_locked.png", 1406, 699, 142, 140, Corner.BR, true).gameObject.AddComponent<Button>();
        ctrl.boosterTime = Booster(hud, "BoosterTime", "booster_time", 1548, out ctrl.boosterTimeCount);
        ctrl.boosterStep = Booster(hud, "BoosterStep", "booster_step", 1691, out ctrl.boosterStepCount);

        // Bàn tay hướng dẫn trên HUD (kéo giữa các ô túi đồ)
        var uiHand = Img(hud, "UIHand", Art + "hand_pointer.png", 0, 0, 110, 110, Corner.Center, false);
        uiHand.gameObject.SetActive(false);
        ctrl.uiHand = uiHand;

        // Toast
        var toast = Panel(hudRoot, "Toast", Vector2.zero, new Vector2(520, 80), new Color(0.25f, 0.15f, 0.08f, 0.85f));
        toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1f);
        toast.anchoredPosition = new Vector2(0, -170);
        ctrl.toast = toast.gameObject;
        ctrl.toastText = Label(toast, "Text", "", 30, _nunito, Color.white, Vector2.zero, new Vector2(500, 70)); ctrl.toastText.resizeTextForBestFit = true; ctrl.toastText.resizeTextMinSize = 20; ctrl.toastText.resizeTextMaxSize = 30;

        // Popups
        ctrl.winPopup = WinScreenUI(hudRoot, ctrl);

        LoseScreenBuilder.Build(hudRoot, ctrl);   // màn Thua theo frame Figma "lose"

        ctrl.pausePopup = SettingsPopupUI(hudRoot, ctrl);

        // Lớp icon bay / kéo (trên cùng)
        var fly = new GameObject("FlyLayer", typeof(RectTransform));
        var frt = (RectTransform)fly.transform;
        frt.SetParent(hudRoot, false);
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
        inv.flyLayer = frt;

        // EventSystem
        var es = new GameObject("EventSystem", typeof(EventSystem));
        var mod = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (mod != null) es.AddComponent(mod); else es.AddComponent<StandaloneInputModule>();

    }

    public static void InitFonts()
    {
        _nunito = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Nunito-Black.ttf");
        _rammetto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/PaytoneOne-Regular.ttf");
        _display = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RammettoOne-Regular.ttf");
        _spray = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/RubikSprayPaint-Regular.ttf");
    }

    // ================= Helpers =================
    public enum Corner { TL, TC, TR, BL, BC, BR, Center }

    public static Vector3 ToWorld(float x, float y, float w, float h) =>
        new Vector3((x + w / 2f - W / 2f) / PPU, (H / 2f - (y + h / 2f)) / PPU, 0);

    public static Sprite Load(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(name.StartsWith("Assets/") ? name : Art + name + ".png");

    public static SpriteRenderer Sprite(Transform parent, string name, float x, float y, float w, float h, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Load(name);
        sr.sortingOrder = order;
        go.transform.position = ToWorld(x, y, w, h);
        if (sr.sprite != null)
        {
            var b = sr.sprite.bounds.size;
            go.transform.localScale = new Vector3(w / PPU / b.x, h / PPU / b.y, 1);
        }
        return sr;
    }

    /// <summary>
    /// Lấp phần thừa khi màn hình khác tỉ lệ ảnh nền: kéo dài 4 mép ảnh (hàng/cột pixel sát mép)
    /// ra ngoài, nên viền trông liền với ảnh (trời, tường, sàn) thay vì lặp lại nội dung.
    /// </summary>
    public static void BgFill(Transform parent, string name)
    {
        string src = Art + name + ".png";
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(System.IO.File.ReadAllBytes(src));
        int tw = tex.width, th = tex.height;
        const int band = 4;   // số hàng/cột pixel lấy ở mép
        string[] sides = { "top" };   // mép trên: kéo dài (trời / tường)
        foreach (var side in sides)
        {
            string outPath = Art + name + "_edge_" + side + ".png";
            bool horiz = side == "top" || side == "bottom";
            int w = horiz ? tw : 1, h = horiz ? 1 : th;
            var strip = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int i = 0; i < (horiz ? tw : th); i++)
            {
                Color sum = Color.clear;
                for (int k = 0; k < band; k++)
                {
                    int x = horiz ? i : (side == "left" ? k : tw - 1 - k);
                    int y = horiz ? (side == "bottom" ? k : th - 1 - k) : i;
                    sum += tex.GetPixel(x, y);
                }
                sum /= band; sum.a = 1;
                if (horiz) strip.SetPixel(i, 0, sum); else strip.SetPixel(0, i, sum);
            }
            strip.Apply();
            System.IO.File.WriteAllBytes(outPath, strip.EncodeToPNG());
            AssetDatabase.ImportAsset(outPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(outPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.spritePixelsPerUnit = 100;
            imp.filterMode = FilterMode.Bilinear;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();

            var go = new GameObject(name + "_edge_" + side);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(outPath);
            if (sr.sprite == null) { Debug.LogWarning("Không tạo được dải mép: " + outPath); Object.DestroyImmediate(go); continue; }
            sr.sortingOrder = -1;
            const float ext = 1200f;   // độ dài phần kéo ra (px)
            var bs = sr.sprite.bounds.size;
            if (horiz)
            {
                go.transform.localScale = new Vector3(W / PPU / bs.x, ext / PPU / bs.y, 1);
                float y = side == "top" ? (H / 2 + ext / 2) / PPU : -(H / 2 + ext / 2) / PPU;
                go.transform.position = new Vector3(0, y, 0);
            }
            else
            {
                go.transform.localScale = new Vector3(ext / PPU / bs.x, (H + 2 * ext) / PPU / bs.y, 1);
                float x = side == "left" ? -(W / 2 + ext / 2) / PPU : (W / 2 + ext / 2) / PPU;
                go.transform.position = new Vector3(x, 0, 0);
            }
        }
        Object.DestroyImmediate(tex);

        // Mép dưới, trái, phải: soi gương ảnh nền -> nối liền tự nhiên (bụi cây, sàn không bị kéo thành vệt)
        var bgSprite = Load(name);
        void Mirror(string n, Vector3 pos, bool fx, bool fy)
        {
            var go = new GameObject(name + "_mirror_" + n);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bgSprite; sr.flipX = fx; sr.flipY = fy; sr.sortingOrder = -2;
            var bs = bgSprite.bounds.size;
            go.transform.localScale = new Vector3(W / PPU / bs.x, H / PPU / bs.y, 1);
            go.transform.position = pos;
        }
        Mirror("bottom", new Vector3(0, -H / PPU, 0), false, true);
        Mirror("left", new Vector3(-W / PPU, 0, 0), true, false);
        Mirror("right", new Vector3(W / PPU, 0, 0), true, false);
    }

    public static Transform FeetPivot(SpriteRenderer sr, float x, float y, float w, float h)
    {
        var root = new GameObject(sr.name + "_root").transform;
        root.SetParent(sr.transform.parent, false);
        root.position = new Vector3((x + w / 2f - W / 2f) / PPU, (H / 2f - (y + h)) / PPU, 0);
        sr.transform.SetParent(root, true);
        return root;
    }

    public static LevelClickable Click(SpriteRenderer sr, string id)
    {
        var col = sr.gameObject.AddComponent<BoxCollider2D>();
        if (sr.sprite != null) col.size = sr.sprite.bounds.size;
        var c = sr.gameObject.AddComponent<LevelClickable>();
        c.id = id;
        return c;
    }

    public static LevelClickable Zone(Transform parent, string id, float x, float y, float w, float h)
    {
        var go = new GameObject("Zone_" + id);
        go.transform.SetParent(parent, false);
        go.transform.position = ToWorld(x, y, w, h);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(w / PPU, h / PPU);
        var c = go.AddComponent<LevelClickable>();
        c.id = id;
        return c;
    }

    /// <summary>Cánh cửa: đối tượng cha nằm ở mép trái (bản lề), sprite con lệch sang phải.</summary>
    public static Transform Hinge(Transform parent, string name, string sprite, float x, float y, float w, float h, int order, string clickId, out LevelClickable click)
    {
        var hinge = new GameObject(name);
        hinge.transform.SetParent(parent, false);
        hinge.transform.position = ToWorld(x, y, 0, h);
        var sr = Sprite(hinge.transform, sprite, x, y, w, h, order);
        click = clickId != null ? Click(sr, clickId) : null;
        return hinge.transform;
    }

    public static LevelInventory.ItemDef Def(string id, string sprite) => new LevelInventory.ItemDef { id = id, icon = Load(sprite) };

    public static RectTransform Img(RectTransform parent, string name, string path, float x, float y, float w, float h, Corner c, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        img.preserveAspect = true;
        img.raycastTarget = raycast;
        Place(rt, x, y, w, h, c);
        return rt;
    }

    public static void Place(RectTransform rt, float x, float y, float w, float h, Corner c)
    {
        Vector2 a; // điểm neo trong frame (px), gốc trên-trái
        switch (c)
        {
            case Corner.TL: a = new Vector2(0, 0); break;
            case Corner.TC: a = new Vector2(W / 2, 0); break;
            case Corner.TR: a = new Vector2(W, 0); break;
            case Corner.BL: a = new Vector2(0, H); break;
            case Corner.BC: a = new Vector2(W / 2, H); break;
            case Corner.BR: a = new Vector2(W, H); break;
            default: a = new Vector2(W / 2, H / 2); break;
        }
        rt.anchorMin = rt.anchorMax = new Vector2(a.x / W, 1 - a.y / H);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2 - a.x, -(y + h / 2 - a.y));
    }

    /// <summary>Viền chữ (giả lập stroke của Figma) bằng 2 lớp Outline.</summary>
    public static void Stroke(Text t, Color col, float w)
    {
        var o1 = t.gameObject.AddComponent<Outline>(); o1.effectColor = col; o1.effectDistance = new Vector2(w, w);
        var o2 = t.gameObject.AddComponent<Outline>(); o2.effectColor = col; o2.effectDistance = new Vector2(w, -w) * 0.7f;
    }

    public static Text HudLabel(RectTransform parent, string name, string text, int size, Font font, Color col, float x, float y, float w, float h, Corner c)
    {
        var t = Label(parent, name, text, size, font, col, Vector2.zero, new Vector2(w, h));
        Place((RectTransform)t.transform, x, y, w, h, c);
        return t;
    }

    public static Text Label(RectTransform parent, string name, string text, int size, Font font, Color col, Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = sizeDelta;
        rt.anchoredPosition = pos;
        var t = go.GetComponent<Text>();
        t.text = text;
        t.font = font;
        t.fontSize = size;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static RectTransform Panel(RectTransform parent, string name, Vector2 pos, Vector2 size, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        var img = go.GetComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        return rt;
    }

    public static Button Booster(RectTransform hud, string name, string icon, float x, out Text count)
    {
        var bg = Img(hud, name, Art + "booster_bg.png", x, 700, 142, 139, Corner.BR, true);
        var ic = Img(bg, "Icon", Art + icon + ".png", 0, 0, 108, 107, Corner.Center, false);
        ic.anchorMin = ic.anchorMax = new Vector2(0.5f, 0.5f);
        ic.anchoredPosition = new Vector2(0, -3);
        var badge = Img(bg, "Badge", Art + "booster_badge.png", 0, 0, 49, 49, Corner.Center, false);
        badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 0.5f);
        badge.anchoredPosition = new Vector2(46, 45);
        count = Label(badge, "Count", "1", 34, _display, new Color32(247, 74, 77, 255), new Vector2(0, 1), new Vector2(60, 60));
        return bg.gameObject.AddComponent<Button>();
    }

    public static GameObject Popup(RectTransform hud, string name, string title, out RectTransform body)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)root.transform;
        rt.SetParent(hud, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);   // chặn bấm xuyên
        var panel = Img(rt, "Panel", "Assets/Art/Popups/Settings/panel.png", 0, 0, 720, 560, Corner.Center, true);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().preserveAspect = false;
        var t = Label(panel, "Title", title, 44, _nunito, Color.white, new Vector2(0, 205), new Vector2(560, 80));
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0.45f, 0.2f, 0.1f);
        body = panel;
        return root;
    }

    public static void PopupButton(RectTransform parent, string name, string text, string sprite, Vector2 pos, UnityEngine.Events.UnityAction action)
    {
        var b = Img(parent, name, "Assets/Art/Popups/Settings/" + sprite + ".png", 0, 0, 250, 96, Corner.Center, true);
        b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
        b.anchoredPosition = pos;
        b.GetComponent<Image>().preserveAspect = false;
        var btn = b.gameObject.AddComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, action);
        var l = Label(b, "Text", text, 32, _nunito, Color.white, new Vector2(0, 3), new Vector2(240, 80));
        l.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.35f);
    }

    /// <summary>Popup Setting trong màn chơi, theo frame Figma "setting-2" (toạ độ 1850x850).</summary>
    public static GameObject SettingsPopupUI(RectTransform hud, LevelController ctrl)
    {
        var root = new GameObject("SettingsPopup", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)root.transform;
        rt.SetParent(hud, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        root.GetComponent<Image>().color = new Color(0, 0, 0, 0.55f);

        // Khung nội dung (con cuối cùng -> có hiệu ứng bật lên)
        var content = new GameObject("Content", typeof(RectTransform));
        var c = (RectTransform)content.transform;
        c.SetParent(rt, false);
        c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
        c.sizeDelta = new Vector2(W, H);

        Img(c, "Panel", Art + "set_panel.png", 451, 32, 932, 646, Corner.Center, true);
        var brown = new Color32(91, 46, 20, 255);
        string[] keys = { "music", "sound", "vibration" };
        string[] labels = { "Music", "Sound", "Vibration" };
        float[] iconY = { 164, 297, 424 }, iconH = { 134, 128, 127 };
        float[] togY = { 165, 301, 437 };
        float[] lblX = { 686, 686, 669 }, lblY = { 182, 313, 457 }, lblW = { 207, 236, 356 };
        var sp = root.AddComponent<SettingsPopup>();
        sp.toggleOn = Load("set_toggle_on");
        sp.toggleOff = Load("set_toggle_off");
        sp.toggles = new SettingsPopup.ToggleRow[3];
        for (int i = 0; i < 3; i++)
        {
            Img(c, "Icon_" + keys[i], Art + "set_ic_" + keys[i] + ".png", 551, iconY[i], 135, iconH[i], Corner.Center, false);
            var l = HudLabel(c, "Label_" + keys[i], labels[i], 48, _display, brown, lblX[i], lblY[i], lblW[i] + 40, 98, Corner.Center);
            l.alignment = TextAnchor.MiddleLeft;
            var tg = Img(c, "Toggle_" + keys[i], Art + "set_toggle_on.png", 1120, togY[i], 157, 101, Corner.Center, true);
            sp.toggles[i] = new SettingsPopup.ToggleRow { prefKey = keys[i], button = tg.gameObject.AddComponent<Button>(), image = tg.GetComponent<Image>() };
        }

        BtnImg(c, "BtnHome", "set_btn_home", 641, 560, 120, 118, ctrl.GoHome);
        BtnImg(c, "BtnRetry", "set_btn_retry", 788, 560, 120, 118, ctrl.Retry);
        BtnImg(c, "BtnContinue", "set_btn_continue", 936, 560, 268, 118, ctrl.Resume);
        BtnImg(c, "BtnClose", "set_btn_close", 1272, 15, 127, 133, ctrl.Resume);

        var skip = BtnImg(c, "BtnSkip", "set_btn_skip", 742, 678, 351, 138, ctrl.SkipLevel);
        var cost = HudLabel(c, "SkipCost", ctrl.skipCost.ToString(), 32, _display, Color.white, 838, 703, 70, 54, Corner.Center);
        cost.alignment = TextAnchor.MiddleRight;
        cost.transform.SetParent(skip, true);
        var gem = Img(c, "Gem", Art + "set_ic_gem.png", 909, 698, 59, 59, Corner.Center, false);
        gem.SetParent(skip, true);
        var sl = HudLabel(c, "SkipLabel", "Skip Level", 32, _display, Color.white, 800, 743, 234, 54, Corner.Center);
        sl.transform.SetParent(skip, true);
        foreach (var o in new[] { cost, sl }) { var ol = o.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.05f, 0.3f, 0.6f); ol.effectDistance = new Vector2(2, -2); }
        return root;
    }

    public static RectTransform BtnImg(RectTransform parent, string name, string sprite, float x, float y, float w, float h, UnityEngine.Events.UnityAction action)
    {
        var r = Img(parent, name, Art + sprite + ".png", x, y, w, h, Corner.Center, true);
        var btn = r.gameObject.AddComponent<Button>();
        UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, action);
        return r;
    }

    /// <summary>Màn thắng theo frame Figma "win" (toạ độ 1850x850), có pháo giấy.</summary>
    public static GameObject WinScreenUI(RectTransform hudRoot, LevelController ctrl)
    {
        var root = new GameObject("WinScreen", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)root.transform;
        rt.SetParent(hudRoot, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        // đen 69% như Figma; project Linear color space nên quy đổi để nhìn tối giống Figma
        float dim = 0.69f;
        if (PlayerSettings.colorSpace == ColorSpace.Linear) dim = 1f - Mathf.Pow(1f - dim, 2.2f);
        root.GetComponent<Image>().color = new Color(0, 0, 0, dim);

        var contentGo = new GameObject("Content", typeof(RectTransform));
        var c = (RectTransform)contentGo.transform;
        c.SetParent(rt, false);
        c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
        c.sizeDelta = new Vector2(W, H);

        Img(c, "Panel", Art + "win_panel.png", 634, 193, 582, 638, Corner.Center, true);
        var rays = Img(c, "Rays", Art + "win_rays.png", 924 - 236, 472 - 236, 472, 472, Corner.Center, false);
        var stamp = Img(c, "Stamp", Art + "win_stamp.png", 807, 364, 235, 235, Corner.Center, false);

        var coinGroup = new GameObject("Coins", typeof(RectTransform));
        var cg = (RectTransform)coinGroup.transform;
        cg.SetParent(c, false); cg.anchorMin = Vector2.zero; cg.anchorMax = Vector2.one; cg.offsetMin = cg.offsetMax = Vector2.zero;
        Img(cg, "Coin", Art + "win_coin.png", 816, 581, 83, 84, Corner.Center, false);
        var coinText = HudLabel(cg, "CoinText", "35", 24, _display, Color.white, 861, 630, 63, 41, Corner.Center);
        Stroke(coinText, new Color32(120, 61, 34, 255), 1.6f);
        var dbl = Img(cg, "BtnDouble", Art + "win_coin_ad.png", 935, 581, 83, 84, Corner.Center, true);
        var dblBtn = dbl.gameObject.AddComponent<Button>();
        Img(cg, "IconVideo", Art + "win_ic_video.png", 932, 629, 33, 29, Corner.Center, false);
        var x2 = HudLabel(cg, "X2", "x2", 24, _display, Color.white, 984, 629, 49, 41, Corner.Center);
        Stroke(x2, new Color32(120, 61, 34, 255), 1.6f);

        var header = Img(c, "Header", Art + "win_header.png", 617, 0, 616, 394, Corner.Center, false);
        var lvl = HudLabel(c, "LevelText", "LEVEL 1", 32, _spray, new Color32(179, 61, 7, 255), 845, 318, 150, 38, Corner.Center);
        lvl.transform.SetParent(header, true);

        var home = Img(c, "BtnHome", Art + "win_btn_home.png", 811, 665, 108, 106, Corner.Center, true).gameObject.AddComponent<Button>();
        var next = Img(c, "BtnNext", Art + "win_btn_next.png", 924, 658, 141, 128, Corner.Center, true).gameObject.AddComponent<Button>();

        // Lớp pháo giấy phủ toàn màn hình, trên cùng, không chặn bấm
        var confGo = new GameObject("Confetti", typeof(RectTransform));
        var cr = (RectTransform)confGo.transform;
        cr.SetParent(rt, false); cr.anchorMin = Vector2.zero; cr.anchorMax = Vector2.one; cr.offsetMin = cr.offsetMax = Vector2.zero;
        var conf = confGo.AddComponent<UIConfetti>();
        conf.sizeScale = 2.2f;
        conf.drag = 1.1f;
        conf.pieceSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Popups/Common/white.png");

        var ws = root.AddComponent<WinScreen>();
        ws.content = c; ws.rays = rays; ws.header = header; ws.stamp = stamp; ws.levelText = lvl;
        ws.coinGroup = coinGroup; ws.coinText = coinText; ws.doubleButton = dblBtn;
        ws.homeButton = home; ws.nextButton = next; ws.confetti = conf;
        ws.confettiSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/win_confetti.mp3");
        ws.winSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/win_jingle.mp3");
        ctrl.winScreen = ws;
        RewardScreenBuilder.AddRewardToWin(ws);   // ô nhân vật / pet mới trong màn Thắng
        RewardScreenBuilder.BuildNewReward(hudRoot, ctrl, root.transform.GetSiblingIndex() + 1);   // màn NEW CHARACTER / NEW PET
        return root;
    }

    public static void AddToBuild()
    {
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (list.Exists(s => s.path == ScenePath)) return;
        list.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
