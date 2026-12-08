using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Tools → Mystery → Figma Level Importer.
/// 1) Tải từ Figma: đọc các frame cảnh (1850x850) trong LevelData, lấy mọi layer có tiền tố
///    bg_ obj_ door_ zone_ npc_ deco_ point_, xuất PNG nền trong suốt về Assets/Art/Levels/&lt;levelId&gt;/
///    và điền vị trí/thứ tự vào LevelData.objects (các ô thiết lập như "ẩn lúc đầu" được giữ nguyên).
///    Layer không có tiền tố (vd HUD mẫu) bị bỏ qua.
/// 2) Dựng scene: tạo Assets/Scenes/&lt;sceneName&gt;.unity với đủ cảnh, HUD, túi đồ, popup, luật chơi.
/// Cần Figma Personal Access Token (Figma → Settings → Security → Personal access tokens).
/// </summary>
public class FigmaLevelImporter : EditorWindow
{
    const string TokenKey = "mystery_figma_token";
    const float W = 1850, H = 850, PPU = 100;

    LevelData _data;
    string _token;
    Vector2 _scroll;
    string _log = "";

    [MenuItem("Tools/Mystery/Figma Level Importer")]
    static void Open() => GetWindow<FigmaLevelImporter>("Figma Level Importer");

    void OnEnable() => _token = EditorPrefs.GetString(TokenKey, "");

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Đặt tên layer trong Figma theo tiền tố:\n" +
            "bg_ ảnh nền · obj_ vật bấm được · door_ cánh cửa (mở xoay) · zone_ vùng bấm/thả đồ (không hình)\n" +
            "npc_ nhân vật · deco_ trang trí · point_ điểm đánh dấu. Layer khác bị bỏ qua.", MessageType.Info);
        _data = (LevelData)EditorGUILayout.ObjectField("Level Data", _data, typeof(LevelData), false);
        EditorGUI.BeginChangeCheck();
        _token = EditorGUILayout.PasswordField("Figma token", _token);
        if (EditorGUI.EndChangeCheck()) EditorPrefs.SetString(TokenKey, _token);

        using (new EditorGUI.DisabledScope(_data == null))
        {
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(_token)))
                if (GUILayout.Button("1. Tải từ Figma", GUILayout.Height(30))) Safe(() => FetchFromFigma(_data, _token));
            if (GUILayout.Button("1b. Nhập từ file manifest (.json)")) Safe(() =>
            {
                var p = EditorUtility.OpenFilePanel("Manifest", Application.dataPath, "json");
                if (!string.IsNullOrEmpty(p)) ImportManifest(_data, System.IO.File.ReadAllText(p));
            });
            if (GUILayout.Button("2. Dựng scene", GUILayout.Height(30))) Safe(() => BuildScene(_data));
        }
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUILayout.HelpBox(_log, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    void Safe(Action a)
    {
        try { a(); _log = "Xong."; }
        catch (Exception e) { _log = e.Message; Debug.LogException(e); }
        finally { EditorUtility.ClearProgressBar(); }
    }

    // ===================================================================== Figma REST
    public static void FetchFromFigma(LevelData data, string token)
    {
        if (string.IsNullOrEmpty(data.figmaFileKey) || data.figmaFrameIds == null || data.figmaFrameIds.Length == 0)
            throw new Exception("LevelData chưa có figmaFileKey / figmaFrameIds.");
        var ids = string.Join(",", data.figmaFrameIds);
        var json = Get($"https://api.figma.com/v1/files/{data.figmaFileKey}/nodes?ids={Uri.EscapeDataString(ids)}", token);
        var root = MiniJson.Parse(json) as Dictionary<string, object>;
        var nodes = root?["nodes"] as Dictionary<string, object>;
        if (nodes == null) throw new Exception("Figma trả về không đúng: " + json.Substring(0, Math.Min(300, json.Length)));

        var manifest = new Manifest();
        for (int s = 0; s < data.figmaFrameIds.Length; s++)
        {
            var doc = (nodes[data.figmaFrameIds[s]] as Dictionary<string, object>)?["document"] as Dictionary<string, object>;
            if (doc == null) throw new Exception("Không thấy frame " + data.figmaFrameIds[s]);
            var fb = Box(doc);
            var kids = doc["children"] as List<object>;
            for (int i = 0; i < kids.Count; i++)
            {
                var k = kids[i] as Dictionary<string, object>;
                string name = (string)k["name"];
                if (!KindOf(name, out var kind, out _)) continue;
                var b = Box(k);
                manifest.layers.Add(new ManifestLayer
                {
                    scene = s, name = name, nodeId = (string)k["id"], order = i,
                    x = b.x - fb.x, y = b.y - fb.y, w = b.width, h = b.height
                });
            }
        }

        // xuất PNG (bỏ zone_/point_ vì không có hình)
        var needImg = manifest.layers.Where(l => KindOf(l.name, out var kd, out _) && kd != LevelObjKind.Zone && kd != LevelObjKind.Point).ToList();
        if (needImg.Count > 0)
        {
            var imgJson = Get($"https://api.figma.com/v1/images/{data.figmaFileKey}?ids={Uri.EscapeDataString(string.Join(",", needImg.Select(l => l.nodeId).Distinct()))}&format=png&scale=1", token);
            var urls = (MiniJson.Parse(imgJson) as Dictionary<string, object>)?["images"] as Dictionary<string, object>;
            foreach (var l in needImg) if (urls != null && urls.TryGetValue(l.nodeId, out var u)) l.url = u as string;
        }
        ApplyManifest(data, manifest);
    }

    static Rect Box(Dictionary<string, object> n)
    {
        var b = n["absoluteBoundingBox"] as Dictionary<string, object>;
        return new Rect(F(b["x"]), F(b["y"]), F(b["width"]), F(b["height"]));
    }

    static float F(object o) => Convert.ToSingle(o, CultureInfo.InvariantCulture);

    static string Get(string url, string token)
    {
        using (var req = UnityWebRequest.Get(url))
        {
            if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("X-Figma-Token", token);
            var op = req.SendWebRequest();
            var t0 = DateTime.Now;
            while (!op.isDone)
            {
                if ((DateTime.Now - t0).TotalSeconds > 60) throw new Exception("Hết thời gian chờ: " + url);
                System.Threading.Thread.Sleep(30);
            }
            if (req.result != UnityWebRequest.Result.Success) throw new Exception(req.error + " " + url + "\n" + req.downloadHandler.text);
            return req.downloadHandler.text;
        }
    }

    static byte[] GetBytes(string url)
    {
        using (var req = UnityWebRequest.Get(url))
        {
            var op = req.SendWebRequest();
            var t0 = DateTime.Now;
            while (!op.isDone)
            {
                if ((DateTime.Now - t0).TotalSeconds > 60) throw new Exception("Hết thời gian tải ảnh");
                System.Threading.Thread.Sleep(30);
            }
            if (req.result != UnityWebRequest.Result.Success) throw new Exception(req.error + " " + url);
            return req.downloadHandler.data;
        }
    }

    // ===================================================================== Manifest
    [Serializable] public class ManifestLayer
    {
        public int scene; public string name; public string nodeId; public int order;
        public float x, y, w, h;
        public string url;   // ảnh tải về
        public string path;  // hoặc ảnh có sẵn trong project
    }
    [Serializable] public class Manifest { public List<ManifestLayer> layers = new List<ManifestLayer>(); }

    public static void ImportManifest(LevelData data, string json) => ApplyManifest(data, JsonUtility.FromJson<Manifest>(json));

    public static bool KindOf(string layer, out LevelObjKind kind, out string id)
    {
        kind = LevelObjKind.Deco; id = layer;
        var map = new (string, LevelObjKind)[]
        {
            ("bg_", LevelObjKind.Background), ("obj_", LevelObjKind.Object), ("door_", LevelObjKind.Door), ("zone_", LevelObjKind.Zone),
            ("npc_", LevelObjKind.Npc), ("deco_", LevelObjKind.Deco), ("point_", LevelObjKind.Point)
        };
        foreach (var (p, k) in map)
            if (layer.StartsWith(p)) { kind = k; id = layer.Substring(p.Length); return true; }
        return false;
    }

    static void ApplyManifest(LevelData data, Manifest m)
    {
        string dir = "Assets/Art/Levels/" + data.levelId + "/";
        System.IO.Directory.CreateDirectory(dir);
        System.IO.File.WriteAllText(dir + "figma_manifest.json", JsonUtility.ToJson(m, true));

        var seen = new HashSet<LevelObjectDef>();
        for (int i = 0; i < m.layers.Count; i++)
        {
            var l = m.layers[i];
            EditorUtility.DisplayProgressBar("Figma", l.name, (float)i / m.layers.Count);
            KindOf(l.name, out var kind, out var id);
            string spritePath = null;
            if (!string.IsNullOrEmpty(l.url))
            {
                spritePath = dir + l.scene + "_" + l.name + ".png";
                System.IO.File.WriteAllBytes(spritePath, GetBytes(l.url));
            }
            else if (!string.IsNullOrEmpty(l.path)) spritePath = l.path;
            if (spritePath != null) MakeSprite(spritePath);

            var d = data.objects.Find(o => o.layer == l.name && o.scene == l.scene);
            if (d == null) { d = new LevelObjectDef { layer = l.name, scene = l.scene }; data.objects.Add(d); }
            d.id = id; d.kind = kind; d.order = l.order;
            d.rect = new Rect(l.x, l.y, l.w, l.h);
            if (spritePath != null) d.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            seen.Add(d);
        }
        data.objects.RemoveAll(o => !seen.Contains(o));
        data.objects.Sort((a, b) => a.scene != b.scene ? a.scene.CompareTo(b.scene) : a.order.CompareTo(b.order));
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Figma] {data.name}: {m.layers.Count} layer");
    }

    static void MakeSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        if (imp.textureType == TextureImporterType.Sprite && imp.spriteImportMode == SpriteImportMode.Single) return;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = 2048;
        imp.SaveAndReimport();
    }

    // ===================================================================== Dựng scene
    public static void BuildScene(LevelData data)
    {
        string scenePath = "Assets/Scenes/" + data.sceneName + ".unity";
        var prev = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var existing = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scenePath);
        if (existing.IsValid() && existing.isLoaded) EditorSceneManager.CloseScene(existing, true);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
        try
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = H / PPU / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.96f, 0.85f, 0.65f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            var fit = camGo.AddComponent<CameraFitBackground>();
            fit.fitWholeImage = true;

            var ctrl = new GameObject(data.sceneName).AddComponent<DataLevelController>();
            ctrl.data = data;
            ctrl.cam = cam;
            ctrl.pickupSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/item_pickup.mp3");
            ctrl.voiceSfx = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/voice_babble.mp3");
            ctrl.levelMusic = data.music;

            int sceneCount = data.objects.Count == 0 ? 0 : data.objects.Max(o => o.scene) + 1;
            var roots = new GameObject[sceneCount];
            for (int s = 0; s < sceneCount; s++)
            {
                roots[s] = new GameObject("Scene_" + s);
                foreach (var d in data.objects.Where(o => o.scene == s).OrderBy(o => o.order))
                {
                    var r = Place(roots[s].transform, d);
                    if (d.kind == LevelObjKind.Background && r != null)
                    {
                        if (s == 0 && fit.background == null) fit.background = r.sprite;
                        Mirrors(roots[s].transform, d.sprite);
                    }
                }
            }
            ctrl.sceneRoots = roots;

            var shared = new GameObject("Shared").transform;
            var hand = new GameObject("hand_pointer").AddComponent<SpriteRenderer>();
            hand.transform.SetParent(shared, false);
            hand.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Level1Builder.Art + "hand_pointer.png");
            hand.sortingOrder = 400;
            if (hand.sprite) hand.transform.localScale = Vector3.one * (124f / PPU / hand.sprite.bounds.size.x);
            hand.gameObject.SetActive(false);
            ctrl.hand = hand;

            var items = data.items.Select(i => new LevelInventory.ItemDef { id = i.id, icon = i.icon }).ToArray();
            Level1Builder.BuildUI(ctrl, shared, items, out var setBtn, out var backBtn);
            ctrl.settingsButton = setBtn;
            ctrl.backButton = backBtn;

            EditorSceneManager.SaveScene(scene, scenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(x => x.path == scenePath)) { list.Add(new EditorBuildSettingsScene(scenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
            Debug.Log("[Figma] Dựng xong " + scenePath);
        }
        finally
        {
            if (prev.IsValid() && prev != scene)
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(prev);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    static Vector3 World(float x, float y) => new Vector3((x - W / 2f) / PPU, (H / 2f - y) / PPU, 0);

    /// <summary>Đặt một vật theo rect Figma. Ảnh giữ tỉ lệ, canh đáy-giữa (cửa: canh theo bản lề).</summary>
    static LevelObjectRef Place(Transform parent, LevelObjectDef d)
    {
        var r = d.rect;
        GameObject go;
        SpriteRenderer sr = null;
        Transform hinge = null;
        Vector2 size = new Vector2(r.width, r.height);
        if (d.sprite != null && d.kind != LevelObjKind.Background)
        {
            var b = d.sprite.rect.size;
            float k = Mathf.Min(r.width / b.x, r.height / b.y);
            size = b * k;
        }

        switch (d.kind)
        {
            case LevelObjKind.Zone:
            case LevelObjKind.Point:
                go = new GameObject(d.layer);
                go.transform.SetParent(parent, false);
                go.transform.position = World(r.center.x, r.center.y);
                break;
            case LevelObjKind.Door:
                {
                    // bản lề ở mép trái (hoặc phải), cánh cửa canh theo mép đó
                    float hx = d.hingeRight ? r.xMax : r.x;
                    hinge = new GameObject(d.layer + "_hinge").transform;
                    hinge.SetParent(parent, false);
                    hinge.position = World(hx, r.center.y);
                    go = new GameObject(d.layer);
                    go.transform.SetParent(hinge, false);
                    float cx = d.hingeRight ? r.xMax - size.x / 2f : r.x + size.x / 2f;
                    go.transform.position = World(cx, r.yMax - size.y / 2f);
                    break;
                }
            case LevelObjKind.Npc:
                {
                    // gốc ở chân để nhảy / nén người tự nhiên
                    go = new GameObject(d.layer);
                    go.transform.SetParent(parent, false);
                    go.transform.position = World(r.center.x, r.yMax);
                    var body = new GameObject("body");
                    body.transform.SetParent(go.transform, false);
                    body.transform.position = World(r.center.x, r.yMax - size.y / 2f);
                    sr = body.AddComponent<SpriteRenderer>();
                    // Figma lật ngang thám tử (nhìn sang phải); ảnh xuất ra không giữ phép lật
                    if (d.layer == "npc_detective") sr.flipX = true;
                    break;
                }
            default:
                go = new GameObject(d.layer);
                go.transform.SetParent(parent, false);
                go.transform.position = d.kind == LevelObjKind.Background ? World(r.center.x, r.center.y) : World(r.center.x, r.yMax - size.y / 2f);
                break;
        }

        if (d.kind != LevelObjKind.Zone && d.kind != LevelObjKind.Point)
        {
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = d.sprite;
            sr.sortingOrder = d.kind == LevelObjKind.Background ? 0 : d.order + 1;
            if (d.sprite != null)
            {
                var bs = d.sprite.bounds.size;
                sr.transform.localScale = new Vector3(size.x / PPU / bs.x, size.y / PPU / bs.y, 1);
            }
        }

        var re = go.AddComponent<LevelObjectRef>();
        re.id = d.id; re.kind = d.kind; re.scene = d.scene; re.hinge = hinge; re.sprite = sr;

        bool clickable = d.kind == LevelObjKind.Object || d.kind == LevelObjKind.Door || d.kind == LevelObjKind.Zone || d.kind == LevelObjKind.Npc;
        if (clickable)
        {
            var host = sr != null ? sr.gameObject : go;
            var col = host.AddComponent<BoxCollider2D>();
            if (sr != null && sr.sprite != null) col.size = sr.sprite.bounds.size;
            else col.size = new Vector2(r.width / PPU, r.height / PPU);
            var c = host.AddComponent<LevelClickable>();
            c.id = d.id;
            re.click = c;
        }
        return re;
    }

    /// <summary>Lấp viền khi màn hình khác tỉ lệ: soi gương ảnh nền ra 4 phía.</summary>
    static void Mirrors(Transform parent, Sprite bg)
    {
        if (bg == null) return;
        var bs = bg.bounds.size;
        void M(string n, Vector3 pos, bool fx, bool fy)
        {
            var sr = new GameObject("bg_mirror_" + n).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent, false);
            sr.sprite = bg; sr.flipX = fx; sr.flipY = fy; sr.sortingOrder = -2;
            sr.transform.localScale = new Vector3(W / PPU / bs.x, H / PPU / bs.y, 1);
            sr.transform.position = pos;
        }
        M("top", new Vector3(0, H / PPU, 0), false, true);
        M("bottom", new Vector3(0, -H / PPU, 0), false, true);
        M("left", new Vector3(-W / PPU, 0, 0), true, false);
        M("right", new Vector3(W / PPU, 0, 0), true, false);
    }
}

/// <summary>Bộ đọc JSON nhỏ (Dictionary / List / string / double / bool / null).</summary>
public static class MiniJson
{
    public static object Parse(string s) { int i = 0; return Val(s, ref i); }

    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

    static object Val(string s, ref int i)
    {
        Ws(s, ref i);
        char c = s[i];
        if (c == '{') return Obj(s, ref i);
        if (c == '[') return Arr(s, ref i);
        if (c == '"') return Str(s, ref i);
        if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
        if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
        if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
        int st = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
    }

    static Dictionary<string, object> Obj(string s, ref int i)
    {
        var d = new Dictionary<string, object>();
        i++; Ws(s, ref i);
        if (s[i] == '}') { i++; return d; }
        while (true)
        {
            Ws(s, ref i);
            string k = Str(s, ref i);
            Ws(s, ref i); i++; // :
            d[k] = Val(s, ref i);
            Ws(s, ref i);
            if (s[i] == ',') { i++; continue; }
            i++; return d; // }
        }
    }

    static List<object> Arr(string s, ref int i)
    {
        var l = new List<object>();
        i++; Ws(s, ref i);
        if (s[i] == ']') { i++; return l; }
        while (true)
        {
            l.Add(Val(s, ref i));
            Ws(s, ref i);
            if (s[i] == ',') { i++; continue; }
            i++; return l;
        }
    }

    static string Str(string s, ref int i)
    {
        var sb = new System.Text.StringBuilder();
        i++; // "
        while (s[i] != '"')
        {
            if (s[i] == '\\')
            {
                i++;
                char e = s[i];
                if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
            }
            else sb.Append(s[i]);
            i++;
        }
        i++;
        return sb.ToString();
    }
}
