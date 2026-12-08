using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Toàn bộ một màn chơi dạng dữ liệu: vật trong cảnh (lấy từ Figma), đồ trong túi, công thức trộn,
/// luật chơi (chạm / kéo đồ / tự chạy) và các bước để gợi ý + booster.
/// Tạo: chuột phải trong Project → Create → Mystery → Level Data. Dựng scene: Tools → Mystery → Figma Level Importer.
/// </summary>
[CreateAssetMenu(menuName = "Mystery/Level Data", fileName = "LevelData")]
public class LevelData : ScriptableObject
{
    [Header("Màn chơi")]
    public string levelId = "level_1";
    public string levelLabel = "LEVEL 1";
    public string sceneName = "Level1";
    public float timeLimit = 300f;
    public int rewardCoins = 35;
    public string petId = "";
    [Tooltip("Nhân vật mở khoá khi qua màn (id giống trong Collection, vd mushroom). Để trống = không có.")]
    public string characterId = "";
    public AudioClip music;

    [Header("Figma")]
    [Tooltip("Key của file Figma (đoạn sau figma.com/design/)")]
    public string figmaFileKey;
    [Tooltip("Mỗi cảnh một frame 1850x850, theo thứ tự cảnh 0, 1, 2... (vd 2385:2603)")]
    public string[] figmaFrameIds;

    [Header("Mở đầu")]
    [TextArea] public string introLine;
    [Tooltip("Id vật để bàn tay chỉ vào lúc đầu (để trống = không chỉ)")]
    public string introPointAt;

    [Tooltip("Vật trong cảnh – tool import tự điền từ Figma. Các ô thiết lập (ẩn lúc đầu, khoá...) được giữ khi import lại.")]
    public List<LevelObjectDef> objects = new List<LevelObjectDef>();
    public List<LevelItemDef> items = new List<LevelItemDef>();
    public List<LevelRecipeDef> recipes = new List<LevelRecipeDef>();
    public List<LevelRuleDef> rules = new List<LevelRuleDef>();
    public List<LevelStepDef> steps = new List<LevelStepDef>();

    public LevelItemDef Item(string id) => items.Find(i => i.id == id);
}

public enum LevelObjKind
{
    Background,   // bg_
    Object,       // obj_   vật bấm được (nhặt, đổi trạng thái...)
    Door,         // door_  cánh cửa có bản lề, mở bằng hiệu ứng xoay
    Zone,         // zone_  vùng bấm / thả đồ, không có hình
    Npc,          // npc_   nhân vật (bấm vào để nghe gợi ý)
    Deco,         // deco_  hình trang trí, không bấm
    Point         // point_ điểm đánh dấu (vd chỗ đồ rơi xuống)
}

[Serializable]
public class LevelObjectDef
{
    [Tooltip("Tên layer trong Figma, vd obj_egg_basket")]
    public string layer;
    [Tooltip("Id dùng trong luật chơi = tên bỏ tiền tố, vd egg_basket")]
    public string id;
    public LevelObjKind kind;
    public int scene;
    [Tooltip("Vị trí trong frame Figma (px, gốc trên-trái)")]
    public Rect rect;
    public int order;
    public Sprite sprite;

    [Header("Thiết lập (giữ nguyên khi import lại)")]
    public bool startHidden;
    [Tooltip("Hiện nhưng chưa bấm được")]
    public bool startLocked;
    [Tooltip("Cửa: bản lề bên phải thay vì bên trái")]
    public bool hingeRight;
}

[Serializable]
public class LevelItemDef
{
    public string id;
    [Tooltip("Tên tiếng Việt (dùng trong lời thoại {missing:...})")]
    public string displayName;
    public Sprite icon;
    [Tooltip("Câu nhắc khi dùng sai chỗ / chạm vào ô")]
    [TextArea] public string hint;
}

[Serializable]
public class LevelRecipeDef
{
    [Tooltip("Các món kéo chồng lên nhau trong túi để trộn, vd egg, flour, butter")]
    public string[] ingredients;
    [Tooltip("Món tạm khi mới gộp một phần (vd mix). Để trống = phải đủ cùng lúc")]
    public string partialItem;
    public string resultItem;
    [Tooltip("Câu khi còn thiếu. {missing} = các món còn thiếu")]
    public string partialLine = "Thêm {missing} vào nữa là xong!";
    public string doneLine;
    [Tooltip("Cờ bật lên khi trộn xong")]
    public string doneFlag;
}

public enum LevelTrigger
{
    Tap,    // chạm vào vật
    Use,    // kéo đồ trong túi thả lên vật
    Auto    // tự chạy khi đủ điều kiện cờ
}

[Serializable]
public class LevelRuleDef
{
    [Tooltip("Tên luật (để bước gợi ý / booster gọi tới)")]
    public string id;
    public LevelTrigger trigger;
    [Tooltip("Id vật (Tap/Use)")]
    public string target;
    [Tooltip("Id đồ trong túi (Use)")]
    public string item;
    [Tooltip("Use: bỏ đồ khỏi túi sau khi dùng")]
    public bool consumeItem = true;
    [Tooltip("Chỉ chạy khi có đủ các cờ này")]
    public string[] requireFlags;
    [Tooltip("Không chạy khi có một trong các cờ này")]
    public string[] forbidFlags;
    [Tooltip("Chỉ chạy một lần")]
    public bool once = true;
    public List<LevelActionDef> actions = new List<LevelActionDef>();
}

public enum LevelActionType
{
    Say,            // value: câu thoại ({missing:a,b,c} được thay bằng các món chưa có)
    Collect,        // target: vật bay vào túi, value: id đồ nhận được
    GiveItem,       // value: id đồ (hiện ngay trong túi)
    RemoveItem,     // value: id đồ
    SetFlag,        // value: cờ
    ClearFlag,      // value: cờ
    Show,           // target
    Hide,           // target
    PopIn,          // target: hiện ra có nảy
    Lock,           // target: không bấm được
    Unlock,         // target
    OpenDoor,       // target: cửa (door_)
    CloseDoor,      // target
    Tip,            // target: nghiêng (number = độ), value: dịch ngang px (vd -55)
    MoveBy,         // target, value: "dx,dy" px, number: thời gian
    MoveTo,         // target, value: id point_ đích, number: thời gian
    Shake,          // target
    Glow,           // target: nhấp nháy cam (number = giây)
    Wait,           // number: giây
    PointAt,        // target: bàn tay chỉ vào vật
    PointDragItem,  // value: id đồ, target: vật đích – bàn tay kéo từ túi tới vật
    PointDragItems, // value: "a,b" – bàn tay kéo giữa 2 ô túi đồ
    StopHand,
    GoScene,        // number: cảnh
    Sound,          // value: pickup | reward | wrong
    Celebrate,      // nhân vật nhảy mừng
    Win,
    CodeLock,       // value: mã số – mở bảng khóa mật mã; nhập sai rồi đóng thì dừng các bước sau của luật
    Popup           // value: bảng giải đố, vd "symlock:star,bell,candy" hoặc "giftwrap"; đóng chưa xong thì dừng các bước sau
}

[Serializable]
public class LevelActionDef
{
    public LevelActionType type;
    public string target;
    [TextArea] public string value;
    public float number;
}

[Serializable]
public class LevelStepDef
{
    public string name;
    [Tooltip("Bước xong khi có cờ này")]
    public string doneFlag;
    [Tooltip("Câu gợi ý khi chạm nhân vật. {missing:a,b} được hỗ trợ")]
    [TextArea] public string hint;
    [Tooltip("Booster Thêm 1 bước: chạy luật đầu tiên trong danh sách còn chạy được")]
    public string[] autoRules;
}
