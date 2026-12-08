using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Level 1 "Tiệm bánh không mở được cửa".
/// Bước: 1 tìm chìa (dưới chậu hoa) → 2 mở cửa → 3 gom trứng, bột, bơ
/// → 4 trộn trứng, bột, bơ thành hỗn hợp (kéo chồng lên nhau trong túi đồ)
/// → 5 khều khuôn bánh bằng chổi → 6 mở lò, cho hỗn hợp và khuôn vào → thắng.
/// </summary>
public class Level1Controller : LevelController
{
    [Header("Cảnh ngoài")]
    public Transform pot;
    public GameObject key;
    public Transform doorHinge;
    public LevelClickable door;
    public LevelClickable doorway;
    public GameObject broom;
    public GameObject eggBasket;

    [Header("Cảnh trong")]
    public Transform fridgeHinge;
    public LevelClickable fridge;
    public GameObject butter;
    public GameObject flourSack;
    public Transform cakeTin;
    public Transform cakeTinFallTo;
    public Transform ovenHinge;
    public SpriteRenderer ovenDoor;
    public GameObject cakeResult;
    [Tooltip("Nhân vật nhảy lên vui mừng khi bánh chín")]
    public Transform[] celebrators;
    public Button backButton;
    public Button settingsButton;

    static readonly string[] Ingredients = { "egg", "flour", "butter" };
    static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        { "egg", "egg" }, { "flour", "flour" }, { "butter", "butter" }, { "cake_tin", "cake tin" },
        { "key", "key" }, { "broom", "broom" }, { "mix", "half-mixed bowl" }, { "batter", "cake batter" }
    };

    bool _potTipped, _doorOpen, _fridgeOpen, _ovenOpen, _tinDown, _baking, _visitedInside;
    readonly HashSet<string> _inOven = new HashSet<string>();
    readonly HashSet<string> _got = new HashSet<string>();
    readonly HashSet<string> _mix = new HashSet<string>();   // nguyên liệu đã cho vào bát
    bool _mixed;   // đã có hỗn hợp hoàn chỉnh
    bool _mixHintShown;
    static readonly string[] OvenItems = { "batter", "cake_tin" };

    protected override void Awake()
    {
        base.Awake();
        if (backButton) backButton.onClick.AddListener(() => ShowScene(0));
        if (settingsButton) settingsButton.onClick.AddListener(() => Pause(true));
    }

    protected override void Start()
    {
        base.Start();
        key.SetActive(true);
        key.GetComponent<LevelClickable>().interactable = false;
        doorway.interactable = false;
        butter.GetComponent<LevelClickable>().interactable = false;
        cakeResult.SetActive(false);
        Say("Oh no, I lost the shop key! Can you help me find it, dear?", 4f);
        PointAt(pot.position);
    }

    protected override void OnSceneShown(int index)
    {
        if (backButton) backButton.gameObject.SetActive(index == 1);
        if (index == 1 && !_visitedInside)
        {
            _visitedInside = true;
            Say(Step == 3 ? GoalHint() + (_got.Contains("egg") ? "" : " I left the eggs outside the door.") : GoalHint());
        }
    }

    int Step
    {
        get
        {
            if (!_doorOpen) return Has("key") ? 2 : 1;
            foreach (var i in Ingredients) if (!_got.Contains(i)) return 3;
            if (!_mixed) return 4;
            if (!_got.Contains("cake_tin")) return 5;
            return 6;
        }
    }

    /// <summary>Màn Thua hiện "đã làm được X/6 bước".</summary>
    public override Vector2Int Progress => new Vector2Int(Step - 1, 6);

    bool Has(string id) => inventory.Has(id);

    void Got(string id, GameObject obj)
    {
        _got.Add(id);
        Collect(id, obj);
        if (System.Array.IndexOf(Ingredients, id) >= 0 && Step == 4 && !_mixHintShown) StartCoroutine(MixHint());
    }

    // ---------- Chạm ----------
    protected override void OnTap(string id, LevelClickable c)
    {
        switch (id)
        {
            case "pot":
                if (!_potTipped) StartCoroutine(TipPot());
                break;
            case "key":
                Got("key", key);
                Say("Drag the key onto the lock!");
                PointDrag(() => UIToWorld(inventory.SlotOf("key") ? inventory.SlotOf("key").IconRect : inventory.slots[0].IconRect),
                          door.transform.position + new Vector3(0, -0.2f, 0));
                break;
            case "door":
                if (!_doorOpen) { Sfx("wrong_tap"); StartCoroutine(Shake(door.transform)); Say(Has("key") ? "Drag the key onto the lock!" : "The door is locked, dear. We need the key."); }
                break;
            case "doorway":
                ShowScene(1);
                break;
            case "broom": Got("broom", broom); break;
            case "egg_basket": Got("egg", eggBasket); break;
            case "flour_sack": Got("flour", flourSack); break;
            case "butter": Got("butter", butter); break;
            case "fridge":
                if (!_fridgeOpen) StartCoroutine(OpenFridge());
                break;
            case "cake_tin":
                if (!_tinDown) { StartCoroutine(Shake(cakeTin)); Say("I can't reach it… maybe something long could knock it down?"); }
                else Got("cake_tin", cakeTin.gameObject);
                break;
            case "oven":
                if (_baking) break;
                if (!_ovenOpen) StartCoroutine(OpenOven());
                else Say(MissingForOven());
                break;
            case "grandma":
                Say(GoalHint());
                break;
        }
    }

    // ---------- Dùng đồ ----------
    protected override bool OnUse(string item, string target, LevelClickable c)
    {
        if (item == "key" && target == "door" && !_doorOpen)
        {
            inventory.Remove("key");
            StartCoroutine(OpenDoor());
            return true;
        }
        if (item == "broom" && target == "cake_tin" && !_tinDown)
        {
            inventory.Remove("broom");
            StartCoroutine(KnockTin());
            return true;
        }
        if (target == "oven" && (item == "mix" || System.Array.IndexOf(Ingredients, item) >= 0))
        {
            Say(item == "mix" ? "The bowl still needs " + MissingMix() + ". Mix everything before baking!" : "Mix the flour, eggs and butter into batter first!");
            StartCoroutine(Shake(ovenHinge));
            return true;
        }
        if (target == "oven" && System.Array.IndexOf(OvenItems, item) >= 0)
        {
            if (!_ovenOpen) { StartCoroutine(Shake(ovenHinge)); Say("Open the oven door first!"); return true; }
            inventory.Remove(item);
            StartCoroutine(PutInOven(item));
            return true;
        }
        return false;
    }

    // ---------- Trộn trong túi đồ ----------
    static bool IsIngredient(string id) => System.Array.IndexOf(Ingredients, id) >= 0;

    protected override bool OnCombine(string a, string b)
    {
        bool aOk = IsIngredient(a) || a == "mix", bOk = IsIngredient(b) || b == "mix";
        if (!aOk || !bOk) return false;
        StopHand();
        if (a != "mix") _mix.Add(a);
        if (b != "mix") _mix.Add(b);
        PickupSound();
        if (_mix.Count >= Ingredients.Length)
        {
            _mixed = true;
            inventory.Replace(new[] { a, b, "mix" }, "batter");
            Say(_got.Contains("cake_tin") ? (_ovenOpen ? "All mixed! Now put the batter in the oven." : "All mixed! Open the oven and put the batter in.") : "All mixed! Now we need the cake tin on top of the cupboard.");
        }
        else
        {
            inventory.Replace(new[] { a, b }, "mix");
            Say("Add " + MissingMix() + " to the bowl and it's done!");
        }
        return true;
    }

    string MissingMix()
    {
        var miss = new List<string>();
        foreach (var i in Ingredients) if (!_mix.Contains(i)) miss.Add(Names[i]);
        return string.Join(", ", miss);
    }

    IEnumerator MixHint()
    {
        _mixHintShown = true;
        yield return new WaitForSeconds(0.6f);   // chờ icon bay vào túi
        Say("Got everything! Drag the flour, eggs and butter onto one slot to mix them.", 4f);
        var from = inventory.SlotOf("egg"); var to = inventory.SlotOf("flour");
        if (from != null && to != null) PointDragUI(from.IconRect, to.IconRect);
    }

    protected override void WrongUse(string item, string target)
    {
        if (target == "grandma") { Say("I don't need that yet, dear."); return; }
        Say(ItemHint(item));
    }

    protected override string ItemHint(string item)
    {
        switch (item)
        {
            case "key": return "This key opens the shop door.";
            case "broom": return "The broom is long enough to reach high things!";
            case "cake_tin": return "Put the cake tin in the oven.";
            case "batter": return "Put the batter in the oven.";
            case "mix": return "Drag " + MissingMix() + " into this bowl to keep mixing.";
            default: return "Drag the flour, eggs and butter onto one slot to mix them.";
        }
    }

    string GoalHint()
    {
        switch (Step)
        {
            case 1: return "I usually hide the key under something near the door…";
            case 2: return "Drag the key onto the lock!";
            case 3: return "Please help me find the " + MissingList(Ingredients) + ".";
            case 4: return _mix.Count > 0 ? "Add " + MissingMix() + " to the bowl and it's done!" : "Drag the flour, eggs and butter onto one slot to mix them.";
            case 5: return "The cake tin is on top of the cupboard. I can't reach it.";
            default: return _ovenOpen ? MissingForOven() : "Tap the oven to open its door.";
        }
    }

    string MissingList(IEnumerable<string> ids)
    {
        var miss = new List<string>();
        foreach (var i in ids) if (!_got.Contains(i)) miss.Add(Names[i]);
        return string.Join(", ", miss);
    }

    string MissingForOven()
    {
        var miss = new List<string>();
        foreach (var i in OvenItems) if (!_inOven.Contains(i)) miss.Add(Names[i]);
        return miss.Count == 0 ? "The cake is almost ready!" : "The oven still needs: " + string.Join(", ", miss) + ".";
    }

    // ---------- Diễn hoạt ----------
    IEnumerator TipPot()
    {
        _potTipped = true;
        StopHand();
        PickupSound();
        StartCoroutine(Move(pot, pot.position + new Vector3(-0.55f, 0, 0), 0.35f, 0.15f));
        yield return Rotate(pot, 22f, 0.35f);
        pot.GetComponent<LevelClickable>().interactable = false;
        key.GetComponent<LevelClickable>().interactable = true;
        yield return Move(key.transform, key.transform.position + new Vector3(0.2f, 0.15f, 0), 0.2f, 0.25f);
        Say("Oh, there's the key!");
        PointAt(key.transform.position);
    }

    IEnumerator OpenDoor()
    {
        StopHand();
        PickupSound();
        door.interactable = false;
        yield return Swing(doorHinge, 0.14f, 0.5f);
        _doorOpen = true;
        doorway.interactable = true;
        Say("It's open! Go into the kitchen and get the eggs, flour and butter for me.");
        yield return new WaitForSeconds(0.6f);
        if (currentScene == 0) PointAt(doorway.transform.position);
        yield return new WaitForSeconds(2.5f);
        if (currentScene == 0) StopHand();
    }

    IEnumerator OpenFridge()
    {
        _fridgeOpen = true;
        fridge.interactable = false;
        PickupSound();
        yield return Swing(fridgeHinge, 0.12f, 0.45f);
        butter.GetComponent<LevelClickable>().interactable = true;
    }

    IEnumerator KnockTin()
    {
        _tinDown = true;
        PickupSound();
        yield return Shake(cakeTin, 0.25f, 0.1f);
        yield return Move(cakeTin, cakeTinFallTo.position, 0.45f, 0.4f);
        yield return Shake(cakeTin, 0.15f, 0.05f);
        Say(_mixed ? "Well done! Now open the oven and put in the batter and the tin." : "Well done! Remember to mix the flour, eggs and butter into batter.");
        yield return new WaitForSeconds(0.3f);
        Got("cake_tin", cakeTin.gameObject);
    }

    IEnumerator OpenOven()
    {
        _ovenOpen = true;
        StopHand();
        PickupSound();
        yield return Swing(ovenHinge, 0.12f, 0.4f);
        Say("The oven is open! Drag in the batter and the cake tin.");
    }

    IEnumerator PutInOven(string item)
    {
        yield return null;
        _inOven.Add(item);
        PickupSound();
        if (_inOven.Count >= OvenItems.Length) StartCoroutine(Bake());
        else Say(MissingForOven(), 2.2f);
    }

    IEnumerator Bake()
    {
        _baking = true;
        yield return new WaitForSeconds(0.3f);
        // đóng cửa lò
        Vector3 s = ovenHinge.localScale;
        for (float k = 0; k < 1; k += Time.deltaTime / 0.3f) { ovenHinge.localScale = new Vector3(Mathf.Lerp(0.12f, 1f, k), s.y, s.z); yield return null; }
        ovenHinge.localScale = new Vector3(1, s.y, s.z);
        Say("Time to bake…", 2f);
        // lửa sáng
        Color baseCol = ovenDoor.color;
        for (float k = 0; k < 1.6f; k += Time.deltaTime)
        {
            float f = 0.5f + 0.5f * Mathf.Sin(k * 14f);
            ovenDoor.color = Color.Lerp(baseCol, new Color(1f, 0.65f, 0.3f), 0.35f + 0.25f * f);
            yield return null;
        }
        ovenDoor.color = baseCol;
        yield return Swing(ovenHinge, 0.12f, 0.4f);
        yield return PopAppear(cakeResult.transform, 0.4f);
        Sfx("reward_claim");
        for (int i = 0; i < celebrators.Length; i++) StartCoroutine(Celebrate(celebrators[i], i * 0.12f));
        Say("Smells wonderful! Thank you so much, dear!", 4f);
        Win();
    }

    /// <summary>Nhảy lên 3 lần, có nén/giãn người cho vui mắt.</summary>
    IEnumerator Celebrate(Transform t, float delay)
    {
        if (t == null) yield break;
        yield return new WaitForSeconds(delay);
        Vector3 p0 = t.position, s0 = t.localScale;
        float[] heights = { 0.75f, 0.55f, 0.75f };
        foreach (var h in heights)
        {
            // nhún xuống lấy đà
            for (float k = 0; k < 1; k += Time.deltaTime / 0.08f) { t.localScale = Vector3.Scale(s0, new Vector3(1.08f, 0.9f, 1)); yield return null; }
            // bật lên rồi rơi xuống
            for (float k = 0; k < 1; k += Time.deltaTime / 0.42f)
            {
                float y = 4f * k * (1 - k) * h;
                t.position = p0 + Vector3.up * y;
                float stretch = 1f + 0.08f * Mathf.Cos(k * Mathf.PI);
                t.localScale = Vector3.Scale(s0, new Vector3(2f - stretch, stretch, 1));
                yield return null;
            }
            t.position = p0;
            // tiếp đất
            for (float k = 0; k < 1; k += Time.deltaTime / 0.1f) { t.localScale = Vector3.Scale(s0, new Vector3(Mathf.Lerp(1.1f, 1f, k), Mathf.Lerp(0.88f, 1f, k), 1)); yield return null; }
            t.localScale = s0;
        }
    }

    // ---------- Booster Thêm 1 bước ----------
    protected override bool AutoSolveStep()
    {
        switch (Step)
        {
            case 1:
                if (!_potTipped) { pot.rotation = Quaternion.Euler(0, 0, 22f); pot.position += new Vector3(-0.55f, 0, 0); _potTipped = true; }
                StopHand();
                OnTap("key", null);
                StopHand();
                return true;
            case 2:
                inventory.Remove("key");
                StartCoroutine(OpenDoor());
                return true;
            case 3:
                foreach (var i in Ingredients)
                {
                    if (_got.Contains(i)) continue;
                    if (i == "butter" && !_fridgeOpen) { _fridgeOpen = true; fridge.interactable = false; fridgeHinge.localScale = new Vector3(0.12f, 1, 1); }
                    Got(i, i == "egg" ? eggBasket : i == "flour" ? flourSack : butter);
                    return true;
                }
                return false;
            case 4:
                {
                    var rm = new List<string> { "mix" }; rm.AddRange(Ingredients);
                    foreach (var i in Ingredients) _mix.Add(i);
                    _mixed = true; StopHand(); PickupSound();
                    inventory.Replace(rm.ToArray(), "batter");
                    return true;
                }
            case 5:
                if (!_tinDown) { if (inventory.Has("broom")) inventory.Remove("broom"); else if (broom) broom.SetActive(false); StartCoroutine(KnockTin()); }
                else Got("cake_tin", cakeTin.gameObject);
                return true;
            default:
                if (_baking) return false;
                if (!_ovenOpen) { StartCoroutine(OpenOven()); return true; }
                foreach (var i in OvenItems)
                    if (!_inOven.Contains(i) && inventory.Has(i)) { inventory.Remove(i); StartCoroutine(PutInOven(i)); return true; }
                return false;
        }
    }
}
