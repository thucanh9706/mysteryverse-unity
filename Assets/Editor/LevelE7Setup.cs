using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dựng Event 7 "Yêu tinh khóa kho quà" (Khó) từ ảnh xuất Figma (Assets/Art/Levels/event_7).
/// Tools → Mystery → Dựng lại Event 7: tạo/ghi đè Assets/Data/Levels/Event7.asset + Assets/Scenes/LevelE7.unity.
/// Cảnh 0 = xưởng gói quà, cảnh 1 = sân tuyết (chạm cửa sổ xưởng để ra sân, nút quay lại để vào xưởng).
/// </summary>
public static class LevelE7Setup
{
    const string Art = "Assets/Art/Levels/event_7/";
    const string DataPath = "Assets/Data/Levels/Event7.asset";
    const string ScenePath = "Assets/Scenes/LevelE7.unity";
    public const string LockCode = "star,bell,candy";

    // cảnh | tên layer | file ảnh (trống = vùng bấm) | x | y | w | h   (frame Figma 1850x850, thứ tự vẽ)
    static readonly string[] Layers =
    {
        // --- Cảnh 0: xưởng gói quà
        "0|bg_workshop|bg_workshop|0|0|1850|850",
        "0|zone_window||953|100|385|285",
        "0|zone_wrap_table||790|430|560|80",
        "0|zone_drawer||1000|545|330|80",
        "0|deco_drawer_open|deco_drawer_open|1050|540|230|184",
        "0|obj_scissors|obj_scissors|1128|566|74|70",
        "0|obj_toolbox|obj_toolbox|1300|392|100|70",
        "0|obj_bulb|obj_bulb|1336|330|30|42",
        "0|deco_table_paper|deco_table_paper|862|452|136|34",
        "0|deco_table_bow|obj_bow|995|440|58|52",
        "0|deco_table_gift|deco_gift_wrapped|905|352|135|135",
        "0|deco_store_shelf|deco_store_shelf|1645|392|160|18",
        "0|deco_store_hook|deco_store_hook|1668|288|16|26",
        "0|obj_wrap_paper|obj_wrap_paper|1664|466|88|70",
        "0|obj_bow|obj_bow|1722|344|58|50",
        "0|obj_tape_measure|obj_tape_measure|1648|306|61|44",
        "0|door_store|door_store|1520|18|437|602",
        "0|obj_lock_store|obj_lock_store|1675|310|106|70",
        "0|npc_detective|npc_detective|66|255|318|480",
        // --- Cảnh 1: sân tuyết
        "1|bg_yard|bg_yard|0|0|1850|850",
        "1|zone_socket||940|305|80|90",
        "1|deco_socket_bulb|obj_bulb|971|331|24|34",
        "1|npc_reindeer|npc_reindeer|1228|485|144|170",
        "1|obj_sleigh|obj_sleigh|432|580|176|120",
        "1|deco_sleigh_gift|deco_gift_wrapped|478|520|92|92",
        "1|deco_sleigh_harness|deco_sleigh_harness|487|620|66|60",
        "1|deco_sleigh_bell|obj_silver_bell|588|596|22|40",
        "1|obj_shovel|obj_shovel|366|570|100|122",
        "1|obj_silver_bell|obj_silver_bell|1459|640|22|40",
        "1|obj_snow_packed|obj_snow_packed|1348|597|184|85",
        "1|obj_elf_eyes|obj_elf_eyes|1450|610|42|22",
        "1|obj_carrot|obj_carrot|1691|578|59|62",
        "1|npc_detective|npc_detective|66|255|318|480",
    };

    static readonly string[] StartHidden =
    {
        "drawer_open", "scissors", "bulb", "table_paper", "table_bow", "table_gift",
        "socket_bulb", "sleigh_gift", "sleigh_harness", "sleigh_bell", "silver_bell"
    };

    // dây đèn mái chuồng (cảnh 1) và trong khung cửa sổ xưởng (cảnh 0): tâm, cỡ, màu (0 vàng 1 trắng 2 đỏ 3 xanh)
    static readonly float[,] RoofLights =
    {
        { 995, 330 }, { 1080, 300 }, { 1163, 262 }, { 1243, 226 }, { 1346, 222 }, { 1428, 258 }, { 1511, 291 }, { 1595, 322 }
    };
    static readonly float[,] WindowLights = { { 1227, 217 }, { 1249, 199 }, { 1272, 181 }, { 1295, 199 }, { 1316, 217 } };

    [MenuItem("Tools/Mystery/Dựng lại Event 7")]
    public static void Build()
    {
        var data = AssetDatabase.LoadAssetAtPath<LevelData>(DataPath);
        if (data == null)
        {
            System.IO.Directory.CreateDirectory("Assets/Data/Levels");
            data = ScriptableObject.CreateInstance<LevelData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        data.levelId = "event_7";
        data.levelLabel = "EVENT 7";
        data.sceneName = "LevelE7";
        data.timeLimit = 405f;   // ~6,8 phút (bảng chia độ khó)
        data.rewardCoins = 70;
        data.petId = "";         // pet tuần lộc con chưa có trong Collection
        data.figmaFileKey = "5upArCXJAzTdmHb7Nu0BSt";
        data.figmaFrameIds = new[] { "2428:3207", "2428:3242" };
        data.introLine = "The snow elves locked the gift storeroom and ran off, and the sleigh is about to leave!";
        data.introPointAt = "";

        // 1. Ảnh + vật trong cảnh
        var m = new FigmaLevelImporter.Manifest();
        for (int i = 0; i < Layers.Length; i++)
        {
            var p = Layers[i].Split('|');
            m.layers.Add(new FigmaLevelImporter.ManifestLayer
            {
                scene = int.Parse(p[0]), name = p[1], order = i,
                path = string.IsNullOrEmpty(p[2]) ? null : Art + p[2] + ".png",
                x = float.Parse(p[3]), y = float.Parse(p[4]), w = float.Parse(p[5]), h = float.Parse(p[6])
            });
        }
        FigmaLevelImporter.ImportManifest(data, JsonUtility.ToJson(m));
        foreach (var o in data.objects)
        {
            o.startHidden = System.Array.IndexOf(StartHidden, o.id) >= 0;
            o.hingeRight = o.id == "store";   // bản lề cửa kho bên phải (mép tường đá), mở sang phải
        }

        // 2. Đồ
        data.items = new List<LevelItemDef>
        {
            Item("bulb", "light bulb", "obj_bulb"),
            Item("scissors", "scissors", "obj_scissors"),
            Item("wrap_paper", "wrapping paper", "obj_wrap_paper"),
            Item("tape_measure", "tape measure", "obj_tape_measure"),
            Item("paper_cut", "cut wrapping paper", "icon_paper_cut"),
            Item("bow", "red bow", "obj_bow"),
            Item("shovel", "shovel", "obj_shovel"),
            Item("silver_bell", "silver bell", "obj_silver_bell"),
            Item("carrot", "carrot", "obj_carrot"),
        };

        // 3. Ghép 3 món: giấy + thước dây + kéo → giấy cắt đúng cỡ (thiếu món thì chỉ có tiếng sai)
        data.recipes = new List<LevelRecipeDef>
        {
            new LevelRecipeDef
            {
                ingredients = new[] { "wrap_paper", "tape_measure", "scissors" },
                partialItem = "", resultItem = "paper_cut", partialLine = "", doneLine = "", doneFlag = "paper_cut"
            }
        };

        var openStore = new[]
        {
            A(LevelActionType.SetFlag, null, "store_open"), A(LevelActionType.Hide, "lock_store"),
            A(LevelActionType.OpenDoor, "store"), A(LevelActionType.Lock, "store"),
        };
        var wrapDone = new[]
        {
            A(LevelActionType.SetFlag, null, "gift_done"), A(LevelActionType.Hide, "table_paper"), A(LevelActionType.Hide, "table_bow"),
            A(LevelActionType.Show, "table_gift"), A(LevelActionType.PopIn, "table_gift"), A(LevelActionType.Sound, null, "reward"),
        };

        data.rules = new List<LevelRuleDef>
        {
            // --- Xưởng
            Rule("window", LevelTrigger.Tap, "window", null, null, null, false, A(LevelActionType.GoScene, null, null, 1)),
            Rule("toolbox", LevelTrigger.Tap, "toolbox", null, null, null, true,
                A(LevelActionType.Sound, null, "pickup"), A(LevelActionType.Show, "bulb"), A(LevelActionType.PopIn, "bulb"), A(LevelActionType.Lock, "toolbox")),
            Rule("bulb", LevelTrigger.Tap, "bulb", null, null, null, true, A(LevelActionType.Collect, "bulb", "bulb")),
            Rule("drawer", LevelTrigger.Tap, "drawer", null, null, null, true,
                A(LevelActionType.Sound, null, "pickup"), A(LevelActionType.Show, "drawer_open"), A(LevelActionType.Show, "scissors"),
                A(LevelActionType.PopIn, "drawer_open"), A(LevelActionType.Lock, "drawer")),
            Rule("scissors", LevelTrigger.Tap, "scissors", null, null, null, true, A(LevelActionType.Collect, "scissors", "scissors")),
            Rule("store_tap", LevelTrigger.Tap, "store", null, null, new[] { "store_open" }, false, A(LevelActionType.Shake, "store")),
            Rule("lock", LevelTrigger.Tap, "lock_store", null, null, new[] { "store_open" }, false,
                Join(new[] { A(LevelActionType.Popup, null, "symlock:" + LockCode) }, openStore)),
            Rule("lock_auto", LevelTrigger.Tap, "__booster", null, null, new[] { "store_open" }, true, openStore),
            Rule("wrap_paper", LevelTrigger.Tap, "wrap_paper", null, null, null, true, A(LevelActionType.Collect, "wrap_paper", "wrap_paper")),
            Rule("tape", LevelTrigger.Tap, "tape_measure", null, null, null, true, A(LevelActionType.Collect, "tape_measure", "tape_measure")),
            Rule("bow", LevelTrigger.Tap, "bow", null, null, null, true, A(LevelActionType.Collect, "bow", "bow")),
            Rule("place_paper", LevelTrigger.Use, "wrap_table", "paper_cut", null, null, true,
                A(LevelActionType.Show, "table_paper"), A(LevelActionType.PopIn, "table_paper"), A(LevelActionType.SetFlag, null, "paper_on")),
            Rule("place_bow", LevelTrigger.Use, "wrap_table", "bow", null, null, true,
                A(LevelActionType.Show, "table_bow"), A(LevelActionType.PopIn, "table_bow"), A(LevelActionType.SetFlag, null, "bow_on")),
            Rule("gift_open", LevelTrigger.Auto, null, null, new[] { "paper_on", "bow_on" }, new[] { "gift_done" }, true,
                Join(new[] { A(LevelActionType.Popup, null, "giftwrap") }, wrapDone)),
            Rule("gift_tap", LevelTrigger.Tap, "wrap_table", null, new[] { "paper_on", "bow_on" }, new[] { "gift_done" }, false,
                Join(new[] { A(LevelActionType.Popup, null, "giftwrap") }, wrapDone)),
            Rule("gift_auto", LevelTrigger.Tap, "__booster", null, new[] { "paper_on", "bow_on" }, new[] { "gift_done" }, true, wrapDone),

            // --- Sân tuyết
            Rule("socket", LevelTrigger.Use, "socket", "bulb", null, null, true,
                A(LevelActionType.Show, "socket_bulb"), A(LevelActionType.PopIn, "socket_bulb"),
                A(LevelActionType.Show, "roof_lights"), A(LevelActionType.Show, "window_lights"), A(LevelActionType.SetFlag, null, "lights_on")),
            Rule("shovel", LevelTrigger.Tap, "shovel", null, null, null, true, A(LevelActionType.Collect, "shovel", "shovel")),
            Rule("elf", LevelTrigger.Tap, "elf_eyes", null, null, null, true, A(LevelActionType.Hide, "elf_eyes")),
            Rule("snow_tap", LevelTrigger.Tap, "snow_packed", null, null, null, false, A(LevelActionType.Shake, "snow_packed")),
            Rule("dig", LevelTrigger.Use, "snow_packed", "shovel", null, null, true,
                A(LevelActionType.Sound, null, "pickup"), A(LevelActionType.Hide, "elf_eyes"), A(LevelActionType.Hide, "snow_packed"),
                A(LevelActionType.Show, "silver_bell"), A(LevelActionType.PopIn, "silver_bell"), A(LevelActionType.SetFlag, null, "dug")),
            Rule("bell", LevelTrigger.Tap, "silver_bell", null, null, null, true, A(LevelActionType.Collect, "silver_bell", "silver_bell")),
            Rule("bell_on", LevelTrigger.Use, "sleigh", "silver_bell", null, null, true,
                A(LevelActionType.Show, "sleigh_bell"), A(LevelActionType.PopIn, "sleigh_bell"), A(LevelActionType.SetFlag, null, "bell_on")),
            Rule("sleigh_tap", LevelTrigger.Tap, "sleigh", null, null, null, false, A(LevelActionType.Shake, "sleigh")),
            Rule("carrot", LevelTrigger.Tap, "carrot", null, null, null, true, A(LevelActionType.Collect, "carrot", "carrot")),
            Rule("feed", LevelTrigger.Use, "reindeer", "carrot", null, null, true,
                A(LevelActionType.Show, "sleigh_harness"), A(LevelActionType.PopIn, "sleigh_harness"), A(LevelActionType.SetFlag, null, "fed")),
            Rule("win", LevelTrigger.Auto, null, null, new[] { "gift_done", "bell_on", "fed" }, null, true,
                A(LevelActionType.GoScene, null, null, 1), A(LevelActionType.Show, "sleigh_gift"), A(LevelActionType.PopIn, "sleigh_gift"),
                A(LevelActionType.Celebrate, null), A(LevelActionType.Wait, null, null, 1.2f), A(LevelActionType.Win, null)),
        };

        // 4. Bước (booster Thêm 1 bước + bảng test)
        data.steps = new List<LevelStepDef>
        {
            Step("Take the light bulb", "got_bulb", "toolbox", "bulb"),
            Step("Fit the bulb (fairy lights)", "lights_on", "socket"),
            Step("Open the gift storeroom", "store_open", "lock_auto"),
            Step("Take the scissors", "got_scissors", "drawer", "scissors"),
            Step("Take the wrapping paper", "got_wrap_paper", "wrap_paper"),
            Step("Take the tape measure", "got_tape_measure", "tape"),
            Step("Make the cut paper", "paper_cut", "recipe:0"),
            Step("Take the bow", "got_bow", "bow"),
            Step("Put the paper on the table", "paper_on", "place_paper"),
            Step("Put the bow on the table", "bow_on", "place_bow"),
            Step("Wrap the gift (mini-game)", "gift_done", "gift_auto"),
            Step("Take the shovel", "got_shovel", "shovel"),
            Step("Shovel the snow", "dug", "dig"),
            Step("Take the silver bell", "got_silver_bell", "bell"),
            Step("Hang the bell on the sleigh", "bell_on", "bell_on"),
            Step("Pull up the carrot", "got_carrot", "carrot"),
            Step("Feed the reindeer", "fed", "feed"),
            Step("Set off", "", "win"),
        };

        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        FigmaLevelImporter.BuildScene(data);
        AddLights();
        Debug.Log("[Event7] Xong: " + DataPath + " + " + ScenePath);
    }

    /// <summary>Thêm 2 dây đèn nháy (ẩn lúc đầu, hiện khi lắp bóng đèn).</summary>
    static void AddLights()
    {
        var prev = EditorSceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        var lp = Art + "fx_light.png";
        AssetDatabase.ImportAsset(lp, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(lp) as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.SaveAndReimport();
        }
        var spr = AssetDatabase.LoadAssetAtPath<Sprite>(lp);
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Scene_1") MakeLights(root.transform, "roof_lights", RoofLights, 1, 44f, spr);
            if (root.name == "Scene_0") MakeLights(root.transform, "window_lights", WindowLights, 0, 20f, spr);
        }
        EditorSceneManager.SaveScene(scene);
        if (prev.IsValid() && prev != scene) EditorSceneManager.CloseScene(scene, true);
    }

    static void MakeLights(Transform parent, string id, float[,] pts, int sceneIndex, float size, Sprite spr)
    {
        var old = parent.Find("fx_" + id);
        if (old) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("fx_" + id);
        go.transform.SetParent(parent, false);
        var re = go.AddComponent<LevelObjectRef>();
        re.id = id; re.kind = LevelObjKind.Deco; re.scene = sceneIndex;
        int n = pts.GetLength(0);
        var bl = go.AddComponent<BlinkLights>();
        bl.lights = new SpriteRenderer[n];
        bl.colorIndex = new int[n];
        for (int i = 0; i < n; i++)
        {
            var l = new GameObject("light_" + i).AddComponent<SpriteRenderer>();
            l.transform.SetParent(go.transform, false);
            l.transform.position = new Vector3((pts[i, 0] - 925f) / 100f, (425f - pts[i, 1]) / 100f, 0);
            l.sprite = spr;
            l.sortingOrder = 60;
            if (spr) l.transform.localScale = Vector3.one * (size / 100f / spr.bounds.size.x);
            bl.lights[i] = l;
            bl.colorIndex[i] = i % 4;
        }
        go.SetActive(false);
    }

    static LevelItemDef Item(string id, string name, string file) => new LevelItemDef
    {
        id = id, displayName = name, hint = "", icon = AssetDatabase.LoadAssetAtPath<Sprite>(Art + file + ".png")
    };

    static LevelActionDef A(LevelActionType t, string target, string value = null, float number = 0) =>
        new LevelActionDef { type = t, target = target, value = value, number = number };

    static LevelActionDef[] Join(LevelActionDef[] a, LevelActionDef[] b)
    {
        var l = new List<LevelActionDef>(a);
        foreach (var x in b) l.Add(new LevelActionDef { type = x.type, target = x.target, value = x.value, number = x.number });
        return l.ToArray();
    }

    static LevelRuleDef Rule(string id, LevelTrigger tr, string target, string item, string[] req, string[] forbid, bool once, params LevelActionDef[] acts) =>
        new LevelRuleDef
        {
            id = id, trigger = tr, target = target, item = item, consumeItem = true,
            requireFlags = req ?? new string[0], forbidFlags = forbid ?? new string[0], once = once,
            actions = new List<LevelActionDef>(acts)
        };

    static LevelStepDef Step(string name, string flag, params string[] rules) =>
        new LevelStepDef { name = name, doneFlag = flag, hint = "", autoRules = rules };
}
