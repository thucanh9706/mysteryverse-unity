using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using C = Level1Builder.Corner;

/// <summary>
/// Dựng màn NEW CHARACTER / NEW PET (frame Figma "new char") và ô nhân vật trong màn Thắng
/// (frame Figma "win" có nhân vật). Level1Builder gọi khi dựng level mới;
/// menu Tools > Win Lose > Cập nhật... để thêm vào các scene level có sẵn.
/// </summary>
public static class RewardScreenBuilder
{
    const string Art = "Assets/Art/Popups/NewReward/";
    const string Col = "Assets/Art/Popups/Collection/Art/";
    static readonly string[] LevelScenes = { "Assets/Scenes/Level1.unity", "Assets/Scenes/Level3.unity" };

    // id giống trong Collection
    static readonly string[][] CharArt =
    {
        new[] { "mushroom", Art + "char_mushroom_full.png" },
        new[] { "detective", Col + "detective.png" },
        new[] { "pirate", Col + "pirate.png" },
        new[] { "witch", Col + "witch.png" },
        new[] { "cat_girl", Col + "cat_girl.png" },
        new[] { "char_5", Col + "char_5.png" },
        new[] { "alien_boy", Col + "alien_boy.png" },
        new[] { "char_10", Col + "char_10_single.png" },
    };
    static readonly string[][] PetArt =
    {
        new[] { "witch_cat", Col + "pet_witch_cat.png" },
        new[] { "pet_2", Col + "pet_2.png" },
        new[] { "pet_3", Col + "pet_3.png" },
        new[] { "pet_4", Col + "pet_4.png" },
        new[] { "pet_5", Col + "pet_5.png" },
    };

    /// <summary>Màn NEW CHARACTER / NEW PET, toạ độ theo frame Figma 1850x850.</summary>
    public static NewRewardScreen BuildNewReward(RectTransform hudRoot, LevelController ctrl, int siblingIndex = -1)
    {
        if (Level1Builder._display == null) Level1Builder.InitFonts();

        var root = new GameObject("NewRewardScreen", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Button));
        var rt = (RectTransform)root.transform;
        rt.SetParent(hudRoot, false);
        if (siblingIndex >= 0) rt.SetSiblingIndex(siblingIndex);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        float dim = 0.69f;   // giống màn Thắng
        if (PlayerSettings.colorSpace == ColorSpace.Linear) dim = 1f - Mathf.Pow(1f - dim, 2.2f);
        root.GetComponent<Image>().color = new Color(0, 0, 0, dim);
        var tap = root.GetComponent<Button>();
        tap.transition = Selectable.Transition.None;

        var contentGo = new GameObject("Content", typeof(RectTransform));
        var c = (RectTransform)contentGo.transform;
        c.SetParent(rt, false);
        c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
        c.sizeDelta = new Vector2(Level1Builder.W, Level1Builder.H);

        var rays = Level1Builder.Img(c, "Rays", Art + "new_rays.png", 164 - 7.426f, -336 - 7.426f, 1523 + 2 * 7.426f, 1523 + 2 * 7.426f, C.Center, false);   // gồm cả viền mờ

        var ch = Level1Builder.Img(c, "Character", Art + "char_mushroom_full.png", 730, 229, 390, 477, C.Center, false);
        ch.pivot = new Vector2(0.5f, 0f);                                  // đứng trên chân để nhún tự nhiên
        ch.anchoredPosition += new Vector2(0, -477f / 2f);
        var idle = ch.gameObject.AddComponent<UIIdleCharacter>();
        idle.randomActions = true;

        var title = Level1Builder.HudLabel(c, "Title", "NEW CHARACTER", 50, Level1Builder._display,
            new Color32(0x7A, 0x3E, 0x12, 255), 652, 145, 545, 84, C.Center);
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        Level1Builder.Stroke(title, new Color32(0xFF, 0xF4, 0xD6, 255), 3f);

        var nr = root.AddComponent<NewRewardScreen>();
        nr.group = root.GetComponent<CanvasGroup>();
        nr.rays = rays;
        nr.character = ch.GetComponent<Image>();
        nr.title = title;
        nr.tapArea = tap;
        nr.characters = Arts(CharArt);
        nr.pets = Arts(PetArt);

        root.SetActive(false);
        if (ctrl != null) { ctrl.newRewardScreen = nr; EditorUtility.SetDirty(ctrl); }
        return nr;
    }

    static NewRewardScreen.Art[] Arts(string[][] list)
    {
        var a = new NewRewardScreen.Art[list.Length];
        for (int i = 0; i < list.Length; i++)
            a[i] = new NewRewardScreen.Art { id = list[i][0], sprite = AssetDatabase.LoadAssetAtPath<Sprite>(list[i][1]) };
        return a;
    }

    /// <summary>Ô nhân vật / pet mới bên phải tem trong màn Thắng (ẩn khi không có).</summary>
    public static void AddRewardToWin(WinScreen ws)
    {
        if (ws == null || ws.content == null) return;
        var r = Level1Builder.Img(ws.content, "Reward", Art + "char_mushroom_full.png", 932, 404, 136, 166, C.Center, false);
        if (ws.stamp) r.SetSiblingIndex(ws.stamp.GetSiblingIndex() + 1);
        r.gameObject.SetActive(false);
        ws.rewardImage = r.GetComponent<Image>();
        // tem nhỏ lại + lệch trái khi có nhân vật (Figma: 767,394 187x187)
        ws.stampPosWithReward = new Vector2(767 + 187 / 2f - Level1Builder.W / 2f, -(394 + 187 / 2f - Level1Builder.H / 2f));
        ws.stampSizeWithReward = new Vector2(187, 187);
        EditorUtility.SetDirty(ws);
    }

    /// <summary>Thêm màn New + ô nhân vật vào scene đang mở (nếu chưa có).</summary>
    public static string PatchOpenScene()
    {
        var ctrl = Object.FindAnyObjectByType<LevelController>(FindObjectsInactive.Include);
        if (ctrl == null || ctrl.winScreen == null) return "bỏ qua (không có LevelController / WinScreen)";
        string log = "";
        var ws = ctrl.winScreen;
        if (ws.rewardImage == null) { AddRewardToWin(ws); log += " +ô nhân vật Win"; }
        if (ctrl.newRewardScreen == null)
        {
            BuildNewReward((RectTransform)ws.transform.parent, ctrl, ws.transform.GetSiblingIndex() + 1);
            log += " +màn New";
        }
        EditorSceneManager.MarkSceneDirty(ctrl.gameObject.scene);
        return log == "" ? "đã có sẵn" : log.Trim();
    }

    [MenuItem("Tools/Win Lose/Cập nhật màn New Char cho các level", false, 40)]
    public static void PatchAllLevels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var current = SceneManager.GetActiveScene().path;
        foreach (var path in LevelScenes)
        {
            if (!File.Exists(path)) continue;
            var sc = EditorSceneManager.OpenScene(path);
            var log = PatchOpenScene();
            EditorSceneManager.SaveScene(sc);
            Debug.Log("[RewardScreenBuilder] " + path + ": " + log);
        }
        if (!string.IsNullOrEmpty(current) && File.Exists(current)) EditorSceneManager.OpenScene(current);
    }
}
