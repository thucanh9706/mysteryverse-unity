using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Dựng Level 3 "Phòng ngủ – Hộp nhạc có ma" từ ảnh đã xuất Figma (Assets/Art/Levels/level_3).
/// Tools → Mystery → Dựng lại Level 3: tạo/ghi đè LevelData + scene Assets/Scenes/Level3.unity.
/// Muốn chỉnh luật: sửa trực tiếp asset Assets/Data/Levels/Level3.asset (chạy lại menu sẽ ghi đè luật).
/// </summary>
public static class Level3Setup
{
    const string Art = "Assets/Art/Levels/level_3/";
    const string DataPath = "Assets/Data/Levels/Level3.asset";
    public const string Code = "426";

    // tên layer | file ảnh | x | y | w | h  (toạ độ trong frame Figma 1850x850, theo thứ tự vẽ)
    static readonly string[] Layers =
    {
        "bg_bedroom|bg_bedroom|0|0|1850|850",
        "deco_ghost_painting|deco_ghost_painting|319|150|330|258",
        "obj_music_box|obj_music_box|1522|168|119|82",
        "obj_music_open_mouse|obj_music_open_mouse|1543|138|78|112",
        "deco_desk_lamp|deco_desk_lamp|1031|375|112|135",
        "obj_scissors|obj_scissors|783|392|87|87",
        "deco_pencil_cup|obj_pencil_cup|792|417|62|88",
        "obj_lunch_box|obj_lunch_box|970|448|82|57",
        "deco_rubber_band_cut|deco_rubber_band_cut|939|483|42|22",
        "obj_lunch_open_cheese|obj_lunch_open_cheese|971|405|80|100",
        "obj_lunch_open_empty|obj_lunch_open_empty|967|407|88|98",
        "obj_cheese|obj_cheese|986|428|51|44",
        "deco_drawer_hole|deco_drawer_hole|966|532|180|70",
        "deco_drawer_open|obj_drawer_open|948|499|219|172",
        "obj_wind_key|obj_wind_key|1037|541|40|38",
        "obj_paper_stack|obj_paper_stack|1022|530|71|60",
        "obj_drawer_closed|obj_drawer_closed|962|525|190|86",
        "deco_bed_socks|deco_bed_socks|1671|533|51|40",
        "deco_bed_teddy|deco_bed_teddy|1381|450|86|103",
        "obj_net|obj_net|1570|451|96|96",
        "obj_blanket|obj_blanket|1570|454|128|105",
        "deco_bed_clothes|deco_bed_clothes|1456|502|106|74",
        "deco_bed_comics|deco_bed_comics|1709|502|75|52",
        "deco_bed_robot|deco_bed_robot|1541|497|68|76",
        "npc_mouse|npc_mouse|603|440|55|58",
        "npc_detective|npc_detective|32|312|318|480",
    };

    static readonly string[] StartHidden =
    {
        "music_open_mouse", "cheese", "rubber_band_cut", "lunch_open_cheese", "lunch_open_empty",
        "drawer_hole", "drawer_open", "wind_key", "paper_stack", "mouse"
    };

    // hộp nhạc rơi từ kệ xuống mặt bàn trống bên trái (đáy-giữa 920,505, giữa ống bút và hộp cơm)
    const string BoxDown = "-662,255";

    [MenuItem("Tools/Level 3/Dựng lại Level 3", false, 1)]
    public static void Build()
    {
        var data = AssetDatabase.LoadAssetAtPath<LevelData>(DataPath);
        if (data == null)
        {
            System.IO.Directory.CreateDirectory("Assets/Data/Levels");
            data = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        data.levelId = "level_3";
        data.levelLabel = "LEVEL 3";
        data.sceneName = "Level3";
        data.timeLimit = 270f;
        data.rewardCoins = 35;
        data.figmaFileKey = "5upArCXJAzTdmHb7Nu0BSt";
        data.figmaFrameIds = new[] { "2428:2631" };
        data.introLine = "It's midnight, but the music box on the shelf keeps playing by itself… is this room haunted?";
        data.introPointAt = "";

        // 1. Ảnh → sprite + vật trong cảnh
        var m = new FigmaLevelImporter.Manifest();
        for (int i = 0; i < Layers.Length; i++)
        {
            var p = Layers[i].Split('|');
            m.layers.Add(new FigmaLevelImporter.ManifestLayer
            {
                scene = 0, name = p[0], order = i, path = Art + p[1] + ".png",
                x = float.Parse(p[2]), y = float.Parse(p[3]), w = float.Parse(p[4]), h = float.Parse(p[5])
            });
        }
        FigmaLevelImporter.ImportManifest(data, JsonUtility.ToJson(m));
        foreach (var o in data.objects) o.startHidden = System.Array.IndexOf(StartHidden, o.id) >= 0;

        // 2. Đồ trong túi
        data.items = new List<LevelItemDef>
        {
            Item("net", "net", "obj_net", "A long net that can reach high things."),
            Item("scissors", "scissors", "obj_scissors", "Scissors can cut string."),
            Item("cheese", "cheese", "obj_cheese", "I wonder who loves cheese?"),
            Item("wind_key", "winding key", "obj_wind_key", "This key winds up the music box."),
        };
        data.recipes = new List<LevelRecipeDef>();

        // 3. Luật
        data.rules = new List<LevelRuleDef>
        {
            // Hộp nhạc
            Rule("box_high", LevelTrigger.Tap, "music_box", null, null, new[] { "box_down" }, false,
                A(LevelActionType.Sound, null, "wrong"), A(LevelActionType.Shake, "music_box"), A(LevelActionType.Say, null, "It's too high to reach…")),
            Rule("code", LevelTrigger.Tap, "music_box", null, new[] { "box_down" }, new[] { "code_ok", "mouse_free" }, false,
                A(LevelActionType.CodeLock, null, Code),
                A(LevelActionType.SetFlag, null, "code_ok"), A(LevelActionType.Sound, null, "reward"),
                A(LevelActionType.Hide, "music_box"), A(LevelActionType.Show, "music_open_mouse"),
                A(LevelActionType.PopIn, "music_open_mouse"),
                A(LevelActionType.Say, null, "It's a little mouse with its tail stuck in the gears!")),
            Rule("code_auto", LevelTrigger.Tap, "__booster", null, new[] { "box_down" }, new[] { "code_ok" }, true,
                A(LevelActionType.SetFlag, null, "code_ok"), A(LevelActionType.Sound, null, "reward"),
                A(LevelActionType.Hide, "music_box"), A(LevelActionType.Show, "music_open_mouse"),
                A(LevelActionType.PopIn, "music_open_mouse"),
                A(LevelActionType.Say, null, "The code is " + Code + ". It's a mouse with its tail stuck!")),
            Rule("box_wind_hint", LevelTrigger.Tap, "music_box", null, new[] { "mouse_free" }, null, false,
                A(LevelActionType.Sound, null, "wrong"), A(LevelActionType.Shake, "music_box"), A(LevelActionType.Say, null, "The music box needs winding…")),
            Rule("mouse_stuck", LevelTrigger.Tap, "music_open_mouse", null, null, null, false,
                A(LevelActionType.Sound, null, "wrong"), A(LevelActionType.Shake, "music_open_mouse"), A(LevelActionType.Say, null, "Pulling would hurt the mouse. Maybe lure it out?")),

            // Chăn → vợt → khều hộp nhạc
            Rule("blanket", LevelTrigger.Tap, "blanket", null, null, null, true,
                A(LevelActionType.Sound, null, "pickup"),
                A(LevelActionType.MoveBy, "blanket", "125,14", 0.35f), A(LevelActionType.Lock, "blanket")),
            Rule("net", LevelTrigger.Tap, "net", null, new[] { "rule_blanket" }, null, true,
                A(LevelActionType.Collect, "net", "net")),
            Rule("use_net", LevelTrigger.Use, "music_box", "net", null, null, true,
                A(LevelActionType.Sound, null, "pickup"), A(LevelActionType.MoveBy, "music_open_mouse", BoxDown, 0.01f),
                A(LevelActionType.MoveBy, "music_box", BoxDown, 0.6f),
                A(LevelActionType.SetFlag, null, "box_down"),
                A(LevelActionType.Say, null, "Got it down! But the music box has a code lock…")),

            // Hộp cơm → kéo → phô mai
            Rule("lunch_tap", LevelTrigger.Tap, "lunch_box", null, null, null, false,
                A(LevelActionType.Sound, null, "wrong"), A(LevelActionType.Shake, "lunch_box"), A(LevelActionType.Say, null, "The rubber band is wrapped too tight.")),
            Rule("scissors", LevelTrigger.Tap, "scissors", null, null, null, true,
                A(LevelActionType.Collect, "scissors", "scissors")),
            Rule("cut", LevelTrigger.Use, "lunch_box", "scissors", null, null, true,
                A(LevelActionType.Sound, null, "pickup"),
                A(LevelActionType.Hide, "lunch_box"), A(LevelActionType.Show, "rubber_band_cut"),
                A(LevelActionType.Show, "lunch_open_cheese"), A(LevelActionType.PopIn, "lunch_open_cheese")),
            Rule("take_cheese", LevelTrigger.Tap, "lunch_open_cheese", null, null, null, true,
                A(LevelActionType.Hide, "lunch_open_cheese"), A(LevelActionType.Show, "lunch_open_empty"),
                A(LevelActionType.Show, "cheese"), A(LevelActionType.Collect, "cheese", "cheese")),
            Rule("feed", LevelTrigger.Use, "music_open_mouse", "cheese", null, null, true,
                A(LevelActionType.Sound, null, "reward"), A(LevelActionType.Hide, "music_open_mouse"), A(LevelActionType.Show, "music_box"),
                A(LevelActionType.Show, "mouse"), A(LevelActionType.PopIn, "mouse"),
                A(LevelActionType.SetFlag, null, "mouse_free"),
                A(LevelActionType.Say, null, "The mouse came out! So it was the ghost.")),

            // Ngăn kéo → giấy → chìa cót
            Rule("drawer", LevelTrigger.Tap, "drawer_closed", null, null, null, true,
                A(LevelActionType.Sound, null, "pickup"),
                A(LevelActionType.Hide, "drawer_closed"), A(LevelActionType.Show, "drawer_hole"),
                A(LevelActionType.Show, "drawer_open"), A(LevelActionType.Show, "wind_key"),
                A(LevelActionType.Show, "paper_stack")),
            Rule("paper", LevelTrigger.Tap, "paper_stack", null, null, null, true,
                A(LevelActionType.Sound, null, "pickup"), A(LevelActionType.MoveBy, "paper_stack", "75,0", 0.3f), A(LevelActionType.Lock, "paper_stack")),
            Rule("key", LevelTrigger.Tap, "wind_key", null, new[] { "rule_paper" }, null, true,
                A(LevelActionType.Collect, "wind_key", "wind_key")),
            Rule("wind", LevelTrigger.Use, "music_box", "wind_key", new[] { "mouse_free" }, null, true,
                A(LevelActionType.Say, null, "All wound up, the music box plays smoothly. No more ghost!"),
                A(LevelActionType.Celebrate, null), A(LevelActionType.Wait, null, null, 1.2f),
                A(LevelActionType.Win, null)),
        };

        // Nhân vật chỉ nói câu mở màn: bỏ mọi thoại trong luật
        foreach (var r in data.rules) r.actions.RemoveAll(a => a.type == LevelActionType.Say);

        // 4. Bước (gợi ý khi chạm thám tử + booster "thêm 1 bước")
        data.steps = new List<LevelStepDef>
        {
            Step("Lift the blanket", "rule_blanket", "The bed is so messy. Anything under the blanket?", "blanket"),
            Step("Take the net", "got_net", "That net could be useful.", "net"),
            Step("Knock down the music box", "box_down", "Use the net to knock the music box off the shelf.", "use_net"),
            Step("Unlock the code", "code_ok", "The ghost painting on the wall hints at the code.", "code_auto"),
            Step("Take the scissors", "got_scissors", "There are scissors in the pencil cup on the desk.", "scissors"),
            Step("Cut the rubber band", "rule_cut", "Cut the rubber band off the lunch box.", "cut"),
            Step("Take the cheese", "got_cheese", "There's food in the lunch box.", "take_cheese"),
            Step("Lure the mouse", "mouse_free", "Mice love cheese.", "feed"),
            Step("Open the drawer", "rule_drawer", "The desk drawer hasn't been opened yet.", "drawer"),
            Step("Move the papers", "rule_paper", "Something is under the stack of papers.", "paper"),
            Step("Take the winding key", "got_wind_key", "A small key in the drawer.", "key"),
            Step("Wind it up", "", "Wind up the music box.", "wind"),
        };

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        FigmaLevelImporter.BuildScene(data);
        SetWinStamp();
        Debug.Log("[Level3] Xong: " + DataPath + " + Assets/Scenes/Level3.unity");
    }

    static LevelItemDef Item(string id, string name, string file, string hint) => new LevelItemDef
    {
        id = id, displayName = name, hint = hint,
        icon = AssetDatabase.LoadAssetAtPath<Sprite>(Art + file + ".png")
    };

    static LevelActionDef A(LevelActionType t, string target, string value = null, float number = 0) =>
        new LevelActionDef { type = t, target = target, value = value, number = number };

    static LevelRuleDef Rule(string id, LevelTrigger tr, string target, string item, string[] req, string[] forbid, bool once, params LevelActionDef[] acts) =>
        new LevelRuleDef
        {
            id = id, trigger = tr, target = target, item = item, consumeItem = true,
            requireFlags = req ?? new string[0], forbidFlags = forbid ?? new string[0], once = once,
            actions = new List<LevelActionDef>(acts)
        };

    static LevelStepDef Step(string name, string flag, string hint, params string[] rules) =>
        new LevelStepDef { name = name, doneFlag = flag, hint = hint, autoRules = rules };

    // màn thắng Level 3: tem con chuột trong hộp nhạc (giống tem LV3 trong Collection), không thưởng nhân vật
    static void SetWinStamp()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Level3.unity");
        var ws = UnityEngine.Object.FindAnyObjectByType<WinScreen>(FindObjectsInactive.Include);
        var st = ws ? ws.transform.Find("Content/Stamp") : null;
        if (st != null)
        {
            var img = st.GetComponent<UnityEngine.UI.Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Popups/Collection/Stamps2/stamp_lv3.png");
            img.preserveAspect = true;
            EditorUtility.SetDirty(img);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
    }
}
