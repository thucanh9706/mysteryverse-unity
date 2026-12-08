using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Chạy một màn chơi theo dữ liệu (LevelData): không cần viết code riêng cho từng màn.
/// Vật trong cảnh tìm theo LevelObjectRef.id; luật chơi, công thức trộn, gợi ý và booster lấy từ LevelData.
/// Cờ tự bật: got_&lt;đồ&gt; khi nhận đồ, scene_&lt;số&gt; khi vào cảnh, rule_&lt;id&gt; khi luật đã chạy.
/// </summary>
public class DataLevelController : LevelController
{
    public LevelData data;
    public Button backButton;
    public Button settingsButton;

    readonly Dictionary<string, List<LevelObjectRef>> _objs = new Dictionary<string, List<LevelObjectRef>>();
    readonly HashSet<string> _flags = new HashSet<string>();
    readonly HashSet<LevelRuleDef> _fired = new HashSet<LevelRuleDef>();
    readonly Dictionary<LevelRecipeDef, HashSet<string>> _mix = new Dictionary<LevelRecipeDef, HashSet<string>>();
    int _running;
    bool _abort;

    protected override void Awake()
    {
        if (data != null)
        {
            timeLimit = data.timeLimit;
            rewardCoins = data.rewardCoins;
            levelId = data.levelId;
            levelLabel = data.levelLabel;
            petId = data.petId;
            characterId = data.characterId;
            if (data.music != null) levelMusic = data.music;
        }
        base.Awake();
        foreach (var o in FindObjectsByType<LevelObjectRef>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!_objs.TryGetValue(o.id, out var list)) _objs[o.id] = list = new List<LevelObjectRef>();
            list.Add(o);
        }
        if (backButton) backButton.onClick.AddListener(() => ShowScene(0));
        if (settingsButton) settingsButton.onClick.AddListener(() => Pause(true));
    }

    protected override void Start()
    {
        // trạng thái đầu từ thiết lập của từng vật
        if (data != null)
            foreach (var d in data.objects)
                foreach (var o in Objs(d.id))
                {
                    if (o.scene != d.scene) continue;
                    if (d.startHidden) o.gameObject.SetActive(false);
                    if (d.startLocked && o.click) o.click.interactable = false;
                }
        base.Start();
        if (data != null && !string.IsNullOrEmpty(data.introLine)) Say(Format(data.introLine, null), 4f);
        if (data != null && !string.IsNullOrEmpty(data.introPointAt)) { var o = Obj(data.introPointAt); if (o) PointAt(o.transform.position); }
    }

    protected override void OnSceneShown(int index)
    {
        if (backButton) backButton.gameObject.SetActive(index > 0);
        _flags.Add("scene_" + index);
        RunAutos();
    }

    // ================= Tìm vật =================
    List<LevelObjectRef> Objs(string id) => id != null && _objs.TryGetValue(id, out var l) ? l : new List<LevelObjectRef>();

    /// <summary>Vật theo id, ưu tiên vật ở cảnh đang mở.</summary>
    LevelObjectRef Obj(string id)
    {
        LevelObjectRef any = null;
        foreach (var o in Objs(id)) { if (o.scene == currentScene) return o; any = o; }
        return any;
    }

    // ================= Cờ & điều kiện =================
    bool Has(string flag) => _flags.Contains(flag);

    bool Pass(LevelRuleDef r)
    {
        if (r.once && _fired.Contains(r)) return false;
        if (r.requireFlags != null) foreach (var f in r.requireFlags) if (!string.IsNullOrEmpty(f) && !Has(f)) return false;
        if (r.forbidFlags != null) foreach (var f in r.forbidFlags) if (!string.IsNullOrEmpty(f) && Has(f)) return false;
        return true;
    }

    // ================= Chạm / dùng đồ / trộn =================
    protected override void OnTap(string id, LevelClickable c)
    {
        foreach (var r in data.rules)
            if (r.trigger == LevelTrigger.Tap && r.target == id && Pass(r)) { Fire(r); return; }
        // Nhân vật chỉ nói câu mở màn (và thoại dạy booster): chạm nhân vật không có thoại gợi ý.
    }

    protected override bool OnUse(string item, string target, LevelClickable c)
    {
        foreach (var r in data.rules)
            if (r.trigger == LevelTrigger.Use && r.item == item && r.target == target && Pass(r))
            {
                if (r.consumeItem) inventory.Remove(item);
                Fire(r);
                return true;
            }
        return false;
    }

    protected override void WrongUse(string item, string target)
    {
        // Dùng sai đồ: chỉ có tiếng sai (LevelController đã phát), không thoại.
    }

    public override void OnSlotTapped(string item) { }

    protected override string ItemHint(string item)
    {
        var d = data.Item(item);
        return d != null ? Format(d.hint, null) : "";
    }

    protected override bool OnCombine(string a, string b)
    {
        foreach (var rc in data.recipes)
        {
            bool okA = System.Array.IndexOf(rc.ingredients, a) >= 0 || a == rc.partialItem;
            bool okB = System.Array.IndexOf(rc.ingredients, b) >= 0 || b == rc.partialItem;
            if (!okA || !okB || string.IsNullOrEmpty(a) || a == b) continue;
            if (!_mix.TryGetValue(rc, out var set)) _mix[rc] = set = new HashSet<string>();
            if (a != rc.partialItem) set.Add(a);
            if (b != rc.partialItem) set.Add(b);
            StopHand();
            PickupSound();
            if (set.Count >= rc.ingredients.Length) FinishRecipe(rc, new[] { a, b, rc.partialItem });
            else
            {
                if (string.IsNullOrEmpty(rc.partialItem)) return false;
                inventory.Replace(new[] { a, b }, rc.partialItem);
                Say(rc.partialLine.Replace("{missing}", MissingFrom(rc)));
            }
            return true;
        }
        return false;
    }

    void FinishRecipe(LevelRecipeDef rc, string[] remove)
    {
        var all = new List<string>(remove);
        all.AddRange(rc.ingredients);
        if (!string.IsNullOrEmpty(rc.partialItem)) all.Add(rc.partialItem);
        _mix[rc] = new HashSet<string>(rc.ingredients);
        inventory.Replace(all.ToArray(), rc.resultItem);
        _flags.Add("got_" + rc.resultItem);
        if (!string.IsNullOrEmpty(rc.doneFlag)) _flags.Add(rc.doneFlag);
        if (!string.IsNullOrEmpty(rc.doneLine)) Say(Format(rc.doneLine, null));
        RunAutos();
    }

    string MissingFrom(LevelRecipeDef rc)
    {
        _mix.TryGetValue(rc, out var set);
        var miss = new List<string>();
        foreach (var i in rc.ingredients) if (set == null || !set.Contains(i)) miss.Add(Name(i));
        return string.Join(", ", miss);
    }

    string Name(string item) { var d = data.Item(item); return d != null && !string.IsNullOrEmpty(d.displayName) ? d.displayName : item; }

    /// <summary>{missing:a,b,c} → tên các món chưa nhận được.</summary>
    string Format(string s, LevelRecipeDef rc)
    {
        if (string.IsNullOrEmpty(s)) return s;
        int i = s.IndexOf("{missing:");
        while (i >= 0)
        {
            int e = s.IndexOf('}', i);
            if (e < 0) break;
            var ids = s.Substring(i + 9, e - i - 9).Split(',');
            var miss = new List<string>();
            foreach (var id in ids) { var t = id.Trim(); if (!Has("got_" + t)) miss.Add(Name(t)); }
            s = s.Substring(0, i) + string.Join(", ", miss) + s.Substring(e + 1);
            i = s.IndexOf("{missing:");
        }
        return s;
    }

    // ================= Bước & booster =================
    LevelStepDef CurrentStep()
    {
        foreach (var st in data.steps) if (string.IsNullOrEmpty(st.doneFlag) || !Has(st.doneFlag)) return st;
        return null;
    }

    string StepHint() { var st = CurrentStep(); return st != null ? Format(st.hint, null) : ""; }

    protected override bool AutoSolveStep()
    {
        var st = CurrentStep();
        if (st == null || st.autoRules == null) return false;
        foreach (var rid in st.autoRules)
        {
            if (rid.StartsWith("recipe:") && int.TryParse(rid.Substring(7), out int ri) && ri < data.recipes.Count)
            {
                var rc = data.recipes[ri];
                if (!string.IsNullOrEmpty(rc.doneFlag) && Has(rc.doneFlag)) continue;
                StopHand(); PickupSound();
                FinishRecipe(rc, new string[0]);
                return true;
            }
            var r = data.rules.Find(x => x.id == rid);
            if (r == null || !Pass(r)) continue;
            if (r.trigger == LevelTrigger.Use && r.consumeItem && inventory.Has(r.item)) inventory.Remove(r.item);
            StopHand();
            Fire(r);
            return true;
        }
        return false;
    }

    // ================= Chạy luật =================
    void Fire(LevelRuleDef r)
    {
        _fired.Add(r);
        if (!string.IsNullOrEmpty(r.id)) _flags.Add("rule_" + r.id);
        StartCoroutine(Run(r.actions));
    }

    void RunAutos()
    {
        foreach (var r in data.rules)
            if (r.trigger == LevelTrigger.Auto && Pass(r)) Fire(r);
    }

    IEnumerator Run(List<LevelActionDef> actions)
    {
        _running++;
        foreach (var a in actions)
        {
            yield return Do(a);
            if (_abort) { _abort = false; break; }
        }
        _running--;
        RunAutos();
    }

    static Vector2 ParseXY(string v)
    {
        var p = (v ?? "").Split(',');
        float x = 0, y = 0;
        if (p.Length > 0) float.TryParse(p[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x);
        if (p.Length > 1) float.TryParse(p[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out y);
        return new Vector2(x, y);
    }

    static float ParseF(string v) { float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var f); return f; }

    IEnumerator Do(LevelActionDef a)
    {
        var o = Obj(a.target);
        switch (a.type)
        {
            case LevelActionType.Say: Say(Format(a.value, null), a.number > 0 ? a.number : 3.2f); break;
            case LevelActionType.Collect:
                _flags.Add("got_" + a.value);
                Collect(a.value, o ? o.gameObject : null);
                foreach (var other in Objs(a.target)) other.gameObject.SetActive(false);
                break;
            case LevelActionType.GiveItem: _flags.Add("got_" + a.value); inventory.Add(a.value); break;
            case LevelActionType.RemoveItem: inventory.Remove(a.value); break;
            case LevelActionType.SetFlag: _flags.Add(a.value); break;
            case LevelActionType.ClearFlag: _flags.Remove(a.value); break;
            case LevelActionType.Show: foreach (var x in Objs(a.target)) x.gameObject.SetActive(true); break;
            case LevelActionType.Hide: foreach (var x in Objs(a.target)) x.gameObject.SetActive(false); break;
            case LevelActionType.PopIn: if (o) yield return PopAppear(o.transform, 0.4f); break;
            case LevelActionType.Lock: foreach (var x in Objs(a.target)) if (x.click) x.click.interactable = false; break;
            case LevelActionType.Unlock: foreach (var x in Objs(a.target)) if (x.click) x.click.interactable = true; break;
            case LevelActionType.OpenDoor:
                if (o && o.hinge) { PickupSound(); yield return Swing(o.hinge, 0.13f, 0.45f); }
                break;
            case LevelActionType.CloseDoor:
                if (o && o.hinge)
                {
                    Vector3 s = o.hinge.localScale;
                    for (float k = 0; k < 1; k += Time.deltaTime / 0.3f) { o.hinge.localScale = new Vector3(Mathf.Lerp(s.x, 1f, k), s.y, s.z); yield return null; }
                    o.hinge.localScale = new Vector3(1, s.y, s.z);
                }
                break;
            case LevelActionType.Tip:
                if (o)
                {
                    PickupSound();
                    float dx = ParseF(a.value) / 100f;
                    StartCoroutine(Move(o.transform, o.transform.position + new Vector3(dx, 0, 0), 0.35f, 0.15f));
                    yield return Rotate(o.transform, a.number, 0.35f);
                }
                break;
            case LevelActionType.MoveBy:
                if (o) { var d = ParseXY(a.value) / 100f; yield return Move(o.transform, o.transform.position + new Vector3(d.x, -d.y, 0), a.number > 0 ? a.number : 0.25f, 0.2f); }
                break;
            case LevelActionType.MoveTo:
                var p = Obj(a.value);
                if (o && p) yield return Move(o.transform, p.transform.position, a.number > 0 ? a.number : 0.45f, 0.4f);
                break;
            case LevelActionType.Shake: if (o) yield return Shake(o.hinge ? o.hinge : o.transform, 0.25f, 0.08f); break;
            case LevelActionType.Glow:
                if (o && o.sprite)
                {
                    Color baseCol = o.sprite.color;
                    for (float k = 0; k < (a.number > 0 ? a.number : 1.5f); k += Time.deltaTime)
                    {
                        float f = 0.5f + 0.5f * Mathf.Sin(k * 14f);
                        o.sprite.color = Color.Lerp(baseCol, new Color(1f, 0.65f, 0.3f), 0.35f + 0.25f * f);
                        yield return null;
                    }
                    o.sprite.color = baseCol;
                }
                break;
            case LevelActionType.Wait: yield return new WaitForSeconds(a.number); break;
            case LevelActionType.PointAt: if (o) PointAt(o.transform.position); break;
            case LevelActionType.PointDragItem:
                if (o)
                {
                    string item = a.value;
                    PointDrag(() => { var s = inventory.SlotOf(item); return UIToWorld(s ? s.IconRect : inventory.slots[0].IconRect); }, o.transform.position);
                }
                break;
            case LevelActionType.PointDragItems:
                {
                    var ab = (a.value ?? "").Split(',');
                    if (ab.Length >= 2)
                    {
                        yield return new WaitForSeconds(0.6f);   // chờ icon bay vào túi
                        var s1 = inventory.SlotOf(ab[0].Trim()); var s2 = inventory.SlotOf(ab[1].Trim());
                        if (s1 && s2) PointDragUI(s1.IconRect, s2.IconRect);
                    }
                }
                break;
            case LevelActionType.StopHand: StopHand(); break;
            case LevelActionType.GoScene: ShowScene((int)a.number); break;
            case LevelActionType.Sound:
                if (a.value == "reward") Sfx("reward_claim");
                else if (a.value == "wrong") Sfx("wrong_tap");
                else PickupSound();
                break;
            case LevelActionType.Celebrate:
                int i = 0;
                foreach (var list in _objs.Values)
                    foreach (var n in list)
                        if (n.kind == LevelObjKind.Npc && n.scene == currentScene) StartCoroutine(Celebrate(n.transform, 0.12f * i++));
                break;
            case LevelActionType.Win: Win(); break;
            case LevelActionType.Popup:
                {
                    bool ok = false;
                    yield return LevelPopups.Run(a.value, r => ok = r);
                    if (!ok) _abort = true;
                }
                break;
            case LevelActionType.CodeLock:
                {
                    bool ok = false;
                    yield return CodeLockPopup.Open(a.value, r => ok = r);
                    if (!ok) _abort = true;
                }
                break;
        }
    }

    /// <summary>Nhảy lên 3 lần, có nén/giãn người.</summary>
    IEnumerator Celebrate(Transform t, float delay)
    {
        if (t == null) yield break;
        yield return new WaitForSeconds(delay);
        Vector3 p0 = t.position, s0 = t.localScale;
        foreach (var h in new[] { 0.75f, 0.55f, 0.75f })
        {
            for (float k = 0; k < 1; k += Time.deltaTime / 0.08f) { t.localScale = Vector3.Scale(s0, new Vector3(1.08f, 0.9f, 1)); yield return null; }
            for (float k = 0; k < 1; k += Time.deltaTime / 0.42f)
            {
                t.position = p0 + Vector3.up * (4f * k * (1 - k) * h);
                float st = 1f + 0.08f * Mathf.Cos(k * Mathf.PI);
                t.localScale = Vector3.Scale(s0, new Vector3(2f - st, st, 1));
                yield return null;
            }
            t.position = p0;
            for (float k = 0; k < 1; k += Time.deltaTime / 0.1f) { t.localScale = Vector3.Scale(s0, new Vector3(Mathf.Lerp(1.1f, 1f, k), Mathf.Lerp(0.88f, 1f, k), 1)); yield return null; }
            t.localScale = s0;
        }
    }

    // ---- Tiện cho test / debug ----
    public bool HasFlag(string f) => Has(f);
    public string Flags => string.Join(",", _flags);
    public string StepName { get { var st = CurrentStep(); return st != null ? st.name : "(xong)"; } }
    public string CodeHint
    {
        get
        {
            var l = new List<string>();
            if (data != null) foreach (var r in data.rules) foreach (var a in r.actions) if (a.type == LevelActionType.CodeLock) l.Add(a.value);
                    else if (a.type == LevelActionType.Popup && a.value != null && a.value.StartsWith("symlock:") && !l.Contains(a.value.Substring(8))) l.Add(a.value.Substring(8));
            return string.Join(", ", l);
        }
    }
}
