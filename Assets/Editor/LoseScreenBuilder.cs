using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dựng màn Thua theo frame Figma "lose" (trang Cuối kỳ, file "thục anh", toạ độ 1850x850).
/// Ảnh lấy từ Figma vào Assets/Art/Popups/Lose. Chữ "LEVEL 1" là Text (đổi theo levelLabel của màn).
/// Menu: Tools > Level 1 > Rebuild Lose Screen (chỉ thay màn Thua trong Level1, không đụng phần khác).
/// Level1Builder cũng gọi Build() khi dựng lại cả scene.
/// </summary>
public static class LoseScreenBuilder
{
    const string Dir = "Assets/Art/Popups/Lose/";
    const float W = 1850, H = 850;

    [MenuItem("Tools/Level 1/Rebuild Lose Screen")]
    static void RebuildInLevel1()
    {
        const string scenePath = "Assets/Scenes/Level1.unity";
        var scene = EditorSceneManager.GetSceneByPath(scenePath);
        bool opened = false;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            opened = true;
        }

        LevelController ctrl = null;
        foreach (var root in scene.GetRootGameObjects())
            if ((ctrl = root.GetComponentInChildren<LevelController>(true)) != null) break;
        if (ctrl == null) { Debug.LogError("Không tìm thấy LevelController trong Level1"); return; }

        RectTransform hud = null;
        int index = -1;
        if (ctrl.losePopup != null)
        {
            hud = ctrl.losePopup.transform.parent as RectTransform;
            index = ctrl.losePopup.transform.GetSiblingIndex();
            Object.DestroyImmediate(ctrl.losePopup);
        }
        if (hud == null)
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "HUD") hud = (RectTransform)root.transform;

        var lose = Build(hud, ctrl);
        if (index >= 0) lose.transform.SetSiblingIndex(index);
        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (opened) EditorSceneManager.CloseScene(scene, true);
        Debug.Log("Đã dựng lại màn Thua trong Level1");
    }

    /// <summary>Dựng màn Thua vào canvas HUD (tham chiếu 1850x850) và gán vào controller.</summary>
    public static GameObject Build(RectTransform hud, LevelController ctrl)
    {
        MakeSprites();

        var root = new GameObject("LosePopup", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)root.transform;
        rt.SetParent(hud, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        // lớp tối "home 2" (đen 69% trong Figma). Project dùng Linear color space nên UI hoà màu khác Figma:
        // quy đổi để độ tối nhìn giống Figma.
        float dim = 0.69f;
        if (PlayerSettings.colorSpace == ColorSpace.Linear) dim = 1f - Mathf.Pow(1f - dim, 2.2f);
        root.GetComponent<Image>().color = new Color(0, 0, 0, dim);

        var c = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
        c.SetParent(rt, false);
        c.anchorMin = c.anchorMax = new Vector2(0.5f, 0.5f);
        c.sizeDelta = new Vector2(W, H);

        Img(c, "Panel", "lose_panel", 634, 193, 582, 638, true);                 // image 683

        // Nhân vật khóc (image 691) – pivot ở chân để xụ người trông tự nhiên
        var ch = Img(c, "Character", "lose_char_cry", 774, 362, 303, 303, false);
        ch.pivot = new Vector2(0.5f, 0f);
        ch.anchoredPosition -= new Vector2(0, 303 / 2f);
        var sad = ch.gameObject.AddComponent<UISadCharacter>();
        sad.tearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "lose_tear.png");
        sad.eyes = new[] { new Vector2(-80, 125), new Vector2(98, 125) };   // 2 dòng nước mắt bên má
        sad.tearSize = new Vector2(22, 30);

        // Bảng "Level Failed!" (image 690) + chữ LEVEL 1 đi theo bảng
        var header = Img(c, "Header", "lose_header", 635, 7, 582, 372, false);
        var lvl = Label(c, "LevelText", ctrl.levelLabel, 32, "Assets/Fonts/RubikSprayPaint-Regular.ttf",
                        new Color32(179, 61, 7, 255), 849, 305, 150, 40);
        lvl.transform.SetParent(header, true);

        var home = Img(c, "BtnHome", "lose_btn_home", 811, 665, 108, 106, true).gameObject.AddComponent<Button>();
        var retry = Img(c, "BtnRetry", "lose_btn_retry", 931, 662, 111, 109, true).gameObject.AddComponent<Button>();

        var ls = root.AddComponent<LoseScreen>();
        ls.content = c; ls.header = header; ls.levelText = lvl; ls.character = sad;
        ls.homeButton = home; ls.retryButton = retry;
        ls.loseSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/lose_jingle.mp3");

        ctrl.losePopup = root;
        ctrl.loseScreen = ls;
        root.SetActive(false);
        return root;
    }

    // ================= Helpers =================
    static RectTransform Img(RectTransform parent, string name, string file, float x, float y, float w, float h, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + file + ".png");
        img.preserveAspect = true;
        img.raycastTarget = raycast;
        Place(rt, x, y, w, h);
        return rt;
    }

    static Text Label(RectTransform parent, string name, string text, int size, string font, Color col, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, x, y, w, h);
        var t = go.GetComponent<Text>();
        t.text = text; t.font = AssetDatabase.LoadAssetAtPath<Font>(font); t.fontSize = size; t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    /// <summary>Đặt theo toạ độ Figma (gốc trên-trái của frame 1850x850), neo giữa màn.</summary>
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2 - W / 2, -(y + h / 2 - H / 2));
    }

    // ================= Sprite =================
    [MenuItem("Tools/Level 1/Reimport Lose Sprites")]
    public static void MakeSprites()
    {
        if (!System.IO.File.Exists(Dir + "lose_tear.png")) TearDrop(Dir + "lose_tear.png", 22, 30);
        FigmaImport.MakeSprites(Dir.TrimEnd('/'));
    }

    /// <summary>Giọt nước mắt xanh nhạt có viền và đốm sáng (vẽ bằng code, cùng tông với nước mắt trong ảnh nhân vật).</summary>
    static void TearDrop(string path, int w, int h)
    {
        int TW = w * 4, TH = h * 4;
        var tex = new Texture2D(TW, TH, TextureFormat.RGBA32, false);
        var px = new Color[TW * TH];
        float rad = TW * 0.5f - 2, cy = rad + 2, top = TH - 2;
        Color fill = new Color(0.62f, 0.86f, 1f), edge = new Color(0.22f, 0.55f, 0.92f);
        for (int j = 0; j < TH; j++)
            for (int i = 0; i < TW; i++)
            {
                float x = i + 0.5f - TW * 0.5f, y = j + 0.5f;
                float d;
                if (y <= cy) d = Mathf.Sqrt(x * x + (y - cy) * (y - cy)) - rad;
                else d = y > top ? 99 : Mathf.Abs(x) - rad * Mathf.Pow(Mathf.Clamp01((top - y) / (top - cy)), 1.3f);
                float cover = Mathf.Clamp01(0.5f - d);
                if (cover <= 0) { px[j * TW + i] = Color.clear; continue; }
                Color col = Color.Lerp(edge, fill, Mathf.Clamp01(-d - 2.5f));
                float hx = x + rad * 0.35f, hy = y - cy - rad * 0.25f;
                if (hx * hx + hy * hy < rad * rad * 0.09f) col = Color.Lerp(col, Color.white, 0.85f);
                col.a = cover;
                px[j * TW + i] = col;
            }
        tex.SetPixels(px); tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
