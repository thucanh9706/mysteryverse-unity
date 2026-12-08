using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Khung chung cho mọi màn chơi: chạm vật, thả đồ, đồng hồ, booster, lời thoại NPC,
/// chuyển cảnh, popup thắng/thua/tạm dừng. Mỗi màn kế thừa và viết luật riêng
/// (xem Level1Controller).
/// </summary>
public abstract class LevelController : MonoBehaviour
{
    public static LevelController Instance { get; private set; }

    [Header("Cảnh")]
    public Camera cam;
    [Tooltip("Mỗi phần tử là một cảnh (ngoài, trong...). Chỉ bật 1 cảnh một lúc.")]
    public GameObject[] sceneRoots;

    [Header("Túi đồ & HUD")]
    public LevelInventory inventory;
    public Text timerText;
    [Tooltip("Màu chữ đồng hồ bình thường (dưới 30 giây chuyển đỏ)")]
    public Color timerNormal = Color.white;
    public Text coinText;
    public float timeLimit = 300f;

    [Header("Booster")]
    public Button boosterTime;
    public Text boosterTimeCount;
    public Button boosterStep;
    public Text boosterStepCount;
    public Button boosterLocked;

    [Header("Lời thoại")]
    public GameObject bubble;
    public Text bubbleText;

    [Header("Popup")]
    public GameObject winPopup;
    public WinScreen winScreen;
    [Tooltip("Chữ hiện trên ruy băng màn thắng")]
    public string levelLabel = "LEVEL 1";
    public Text winCoinText;
    public GameObject losePopup;
    public LoseScreen loseScreen;
    [Tooltip("Màn NEW CHARACTER / NEW PET, hiện trước màn thắng")]
    public NewRewardScreen newRewardScreen;
    public GameObject pausePopup;
    public GameObject toast;
    public Text toastText;

    [Header("Nhạc")]
    [Tooltip("Nhạc nền riêng của màn chơi (khác nhạc Home)")]
    public AudioClip levelMusic;
    [Tooltip("Âm thanh khi nhặt đồ vào túi")]
    public AudioClip pickupSfx;
    [Tooltip("Tiếng nói bập bẹ đáng yêu khi nhân vật nói")]
    public AudioClip voiceSfx;
    [Tooltip("Cao độ giọng (bà Mơ trầm hơn một chút)")]
    public float voicePitch = 1.05f;
    [Tooltip("Số chữ hiện mỗi giây")]
    public float typeSpeed = 38f;
    AudioSource _voice;
    [Tooltip("Tiếng thoại phát bằng FMOD: âm tiết ngẫu nhiên, mỗi âm tiết cao thấp khác nhau")]
    public bool useFmodVoice = false;
    public string fmodVoiceEvent = "event:/SFX/Voice";
    FMOD.Studio.EventInstance _fmodVoice;

    [Header("Thưởng")]
    public int rewardCoins = 35;
    public string levelId = "level_1";
    public string petId = "";
    [Tooltip("Nhân vật mở khoá khi qua màn (id giống trong Collection). Để trống = không có.")]
    public string characterId = "";

    [Header("Hướng dẫn")]
    public SpriteRenderer hand;
    [Tooltip("Bàn tay trên lớp HUD, dùng khi chỉ kéo giữa các ô túi đồ")]
    public RectTransform uiHand;

    protected int currentScene;
    protected bool finished;
    protected bool paused;
    float _timeLeft;
    Coroutine _bubbleCo, _toastCo, _handCo;
    // Analytics
    float _levelStartTime;
    bool _skipped;
    int _boostersUsed, _continues;
    float LevelTime => Time.time - _levelStartTime;

    public const string CoinsKey = "coins";
    public static int Coins
    {
        get => PlayerPrefs.GetInt(CoinsKey, 9706);
        set { PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public const string GemsKey = "gems";
    public static int Gems
    {
        get => PlayerPrefs.GetInt(GemsKey, 9726);
        set { PlayerPrefs.SetInt(GemsKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }
    [Tooltip("Giá qua màn ngay (kim cương)")]
    public int skipCost = 10;

    protected virtual void Awake()
    {
        Instance = this;
        if (cam == null) cam = Camera.main;
        _timeLeft = timeLimit;
        foreach (var p in new[] { winPopup, losePopup, pausePopup, toast, bubble }) if (p) p.SetActive(false);
        if (boosterTime) boosterTime.onClick.AddListener(UseTimeBooster);
        if (boosterStep) boosterStep.onClick.AddListener(UseStepBooster);
        if (boosterLocked) boosterLocked.onClick.AddListener(() => Toast("Hint unlocks at Level 3"));
        PlayerInventory.Changed += RefreshBoosters;
    }

    protected virtual void OnDestroy()
    {
        PlayerInventory.Changed -= RefreshBoosters;
        if (Instance == this) Instance = null;
        StopFmodVoice(true);
    }

    protected virtual void Start()
    {
        AudioManager.StopMusic();   // màn chơi không có nhạc nền (về Home tự phát lại)
        ShowScene(0);
        RefreshBoosters();
        RefreshCoins();
        UpdateTimer();
        _levelStartTime = Time.time;
        GameAnalytics.LevelStart(levelId);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        LevelDebugTester.Ensure();   // bảng test Thắng/Thua (W / L / R)
#endif
    }

    protected virtual void Update()
    {
        if (finished || paused) return;
        _timeLeft -= Time.deltaTime;
        UpdateTimer();
        if (_timeLeft <= 0) { _timeLeft = 0; Lose(); return; }
        HandleTap();
    }

    // ---------- Input ----------
    void HandleTap()
    {
        var pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasReleasedThisFrame || cam == null) return;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && es.IsPointerOverGameObject()) return;
        var c = PickAt(pointer.position.ReadValue());
        if (c != null) OnTap(c.id, c);
    }

    protected LevelClickable PickAt(Vector2 screen)
    {
        Vector2 world = cam.ScreenToWorldPoint(screen);
        LevelClickable best = null;
        foreach (var h in Physics2D.OverlapPointAll(world))
        {
            var c = h.GetComponent<LevelClickable>();
            if (c == null || !c.CanUse) continue;
            if (best == null || c.SortingOrder > best.SortingOrder) best = c;
        }
        return best;
    }

    public void OnItemDropped(string item, Vector2 screen)
    {
        if (finished || paused) return;
        var c = PickAt(screen);
        if (c == null) return;
        if (!OnUse(item, c.id, c)) { Sfx("wrong_tap"); WrongUse(item, c.id); }
    }

    /// <summary>Kéo món a thả lên ô chứa món b trong túi. Trả về true nếu ghép được.</summary>
    public void OnItemCombined(string a, string b)
    {
        if (finished || paused || a == b) return;
        if (!OnCombine(a, b)) Sfx("wrong_tap");   // ghép sai/thiếu món: chỉ có tiếng sai, không thoại
    }

    protected virtual bool OnCombine(string a, string b) => false;

    public virtual void OnDragStarted(string item) { }
    public virtual void OnSlotTapped(string item) => Say(ItemHint(item));

    // ---------- Luật của từng màn ----------
    protected abstract void OnTap(string id, LevelClickable c);
    /// <summary>Trả về true nếu dùng đồ đúng chỗ.</summary>
    protected abstract bool OnUse(string item, string target, LevelClickable c);
    protected abstract void WrongUse(string item, string target);
    protected virtual string ItemHint(string item) => "";
    /// <summary>Booster Thêm 1 bước: tự làm xong bước hiện tại. Trả về false nếu không làm được.</summary>
    protected abstract bool AutoSolveStep();

    // ---------- Cảnh ----------
    public void ShowScene(int index)
    {
        currentScene = Mathf.Clamp(index, 0, sceneRoots.Length - 1);
        for (int i = 0; i < sceneRoots.Length; i++) sceneRoots[i].SetActive(i == currentScene);
        StopHand();   // tay hướng dẫn thuộc cảnh cũ
        OnSceneShown(currentScene);
    }

    protected virtual void OnSceneShown(int index) { }

    // ---------- Đồng hồ & booster ----------
    void UpdateTimer()
    {
        if (timerText == null) return;
        int s = Mathf.CeilToInt(Mathf.Max(0, _timeLeft));
        timerText.text = $"{s / 60:00}:{s % 60:00}";
        timerText.color = s <= 30 ? new Color(1f, 0.45f, 0.4f) : timerNormal;
    }

    public void AddTime(float seconds) { _timeLeft += seconds; UpdateTimer(); }

    void RefreshBoosters()
    {
        if (boosterTimeCount) boosterTimeCount.text = Count(PlayerInventory.Time);
        if (boosterStepCount) boosterStepCount.text = Count(PlayerInventory.Step);
    }

    static string Count(string id) { int n = PlayerInventory.GetItem(id); return n > 0 ? n.ToString() : "+"; }

    void UseTimeBooster()
    {
        if (finished || paused) return;
        if (!PlayerInventory.UseItem(PlayerInventory.Time)) { Toast("No +30 seconds boosters left"); return; }
        AddTime(30);
        PickupSound();
        Toast("+30 seconds");
        _boostersUsed++;
        GameAnalytics.BoosterUsed(levelId, PlayerInventory.Time);
    }

    void UseStepBooster()
    {
        if (finished || paused) return;
        if (PlayerInventory.GetItem(PlayerInventory.Step) <= 0) { Toast("No +1 step boosters left"); return; }
        if (AutoSolveStep())
        {
            PlayerInventory.UseItem(PlayerInventory.Step);
            _boostersUsed++;
            GameAnalytics.BoosterUsed(levelId, PlayerInventory.Step);
        }
    }

    public void RefreshCoinsPublic() => RefreshCoins();

    protected void RefreshCoins() { if (coinText) coinText.text = Coins.ToString(); }

    // ---------- Lời thoại / thông báo ----------
    public void Say(string line, float seconds = 3.2f)
    {
        if (bubble == null || string.IsNullOrEmpty(line)) return;
        if (_bubbleCo != null) StopCoroutine(_bubbleCo);
        _bubbleCo = StartCoroutine(BubbleRoutine(line, seconds));
    }

    IEnumerator BubbleRoutine(string line, float seconds)
    {
        bubbleText.text = "";
        bubble.SetActive(true);
        var t = bubble.transform;
        Vector3 baseScale = Vector3.one;
        for (float k = 0; k < 1; k += Time.deltaTime / 0.15f) { t.localScale = baseScale * Mathf.Lerp(0.6f, 1f, Back(k)); yield return null; }
        t.localScale = baseScale;

        // Chữ hiện dần + tiếng nói bập bẹ, hết chữ thì dừng tiếng
        StartVoice(line.Length / Mathf.Max(1f, typeSpeed));
        float shown = 0;
        while (shown < line.Length)
        {
            shown += typeSpeed * Time.deltaTime;
            bubbleText.text = line.Substring(0, Mathf.Min(line.Length, Mathf.CeilToInt(shown)));
            yield return null;
        }
        bubbleText.text = line;
        StopVoice();
        yield return new WaitForSeconds(seconds);
        bubble.SetActive(false);
    }

    void StartVoice(float duration)
    {
        if (!SettingsPopup.Get("sound")) return;
        if (useFmodVoice)
        {
            StopFmodVoice(true);
            _fmodVoice = FMODUnity.RuntimeManager.CreateInstance(fmodVoiceEvent);
            _fmodVoice.setPitch(voicePitch);   // giọng riêng từng nhân vật (bà Mơ trầm hơn)
            _fmodVoice.setVolume(0.75f);
            _fmodVoice.start();
            if (_voiceStop != null) StopCoroutine(_voiceStop);
            _voiceStop = StartCoroutine(FadeVoice(duration));
            return;
        }
        if (voiceSfx == null) return;
        if (_voice == null) { _voice = gameObject.AddComponent<AudioSource>(); _voice.playOnAwake = false; _voice.loop = true; }
        if (_voiceEnd != null) { StopCoroutine(_voiceEnd); _voiceEnd = null; }   // câu mới chen vào lúc câu cũ đang nói nốt
        _voice.clip = voiceSfx;
        _voice.pitch = voicePitch + Random.Range(-0.04f, 0.04f);
        _voice.volume = 0.75f;
        // bắt đầu ở đầu một âm tiết ngẫu nhiên (không bắt đầu giữa âm tiết) để mỗi câu nghe khác nhau
        var br = VoiceBreaks();
        int nStart = 0; while (nStart < br.Length && br[nStart] < _voiceSoundEnd - 0.15f) nStart++;
        _voice.time = nStart > 0 ? br[Random.Range(0, nStart)] : 0f;
        _voice.Play();
        if (_voiceStop != null) StopCoroutine(_voiceStop);
        _voiceStop = StartCoroutine(FadeVoice(duration));
    }

    Coroutine _voiceStop;

    IEnumerator FadeVoice(float after)
    {
        yield return new WaitForSeconds(Mathf.Max(0.15f, after));
        StopVoice();
    }

    void StopVoice()
    {
        if (useFmodVoice) { StopFmodVoice(false); return; }
        if (_voice == null || !_voice.isPlaying || _voiceEnd != null) return;
        _voiceEnd = StartCoroutine(EndVoiceOnBreak());
    }

    // ---------- Ngắt tiếng nói đúng nhịp ----------
    Coroutine _voiceEnd;
    float[] _voiceBreaks;
    float _voiceSoundEnd;
    AudioClip _breaksFor;

    // Nói nốt âm tiết đang dở: đợi tới khoảng lặng kế tiếp trong file rồi mới tắt, không cắt giữa chừng
    IEnumerator EndVoiceOnBreak()
    {
        var br = VoiceBreaks();
        float now = _voice.time, target = -1f;
        foreach (var b in br) if (b >= now + 0.02f) { target = b; break; }
        float wait = target >= 0f ? target - now : (_voice.clip.length - now) + br[0];   // hết file thì vòng về chỗ ngắt đầu
        wait /= Mathf.Max(0.05f, Mathf.Abs(_voice.pitch));   // giọng cao/trầm làm file chạy nhanh/chậm hơn
        yield return new WaitForSeconds(Mathf.Min(wait, 0.45f));
        yield return FadeOutVoice();   // fade rất ngắn ngay tại chỗ lặng
        _voiceEnd = null;
    }

    // Các chỗ ngắt (khoảng lặng giữa các âm tiết), tự dò từ âm lượng của file tiếng nói
    float[] VoiceBreaks()
    {
        if (_voiceBreaks != null && _breaksFor == voiceSfx) return _voiceBreaks;
        _breaksFor = voiceSfx;
        _voiceBreaks = FindBreaks(voiceSfx, out _voiceSoundEnd);
        if (_voiceBreaks == null || _voiceBreaks.Length < 2) { _voiceBreaks = new[] { 0f }; _voiceSoundEnd = voiceSfx.length; }
        return _voiceBreaks;
    }

    static float[] FindBreaks(AudioClip c, out float soundEnd)
    {
        soundEnd = c.length;
        try
        {
            int ch = c.channels, n = c.samples, win = Mathf.Max(1, c.frequency / 100);   // cửa sổ 10 ms
            var d = new float[n * ch];
            if (!c.GetData(d, 0)) return null;
            int w = n / win;
            var rms = new float[w];
            float peak = 0f;
            for (int i = 0; i < w; i++)
            {
                double sum = 0;
                for (int j = i * win; j < (i + 1) * win; j++) { float v = d[j * ch]; sum += v * v; }
                rms[i] = (float)System.Math.Sqrt(sum / win);
                peak = Mathf.Max(peak, rms[i]);
            }
            float th = peak * 0.35f;
            for (int i = w - 1; i >= 0; i--) if (rms[i] > th) { soundEnd = i * 0.01f; break; }
            var list = new System.Collections.Generic.List<float>();
            int last = -100;
            for (int i = 1; i < w - 1; i++)
                if (rms[i] <= rms[i - 1] && rms[i] <= rms[i + 1] && rms[i] < th && i - last >= 6) { list.Add(i * 0.01f); last = i; }
            return list.ToArray();
        }
        catch { return null; }
    }

    // Dừng tiếng thoại FMOD: ALLOWFADEOUT cho âm tiết đang phát nói nốt rồi mới tắt
    void StopFmodVoice(bool immediate)
    {
        if (!_fmodVoice.isValid()) return;
        _fmodVoice.stop(immediate ? FMOD.Studio.STOP_MODE.IMMEDIATE : FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        _fmodVoice.release();
        _fmodVoice.clearHandle();
    }

    IEnumerator FadeOutVoice()
    {
        float v = _voice.volume;
        for (float k = 0; k < 1; k += Time.deltaTime / 0.03f) { _voice.volume = v * (1 - k); yield return null; }
        _voice.Stop();
        _voice.volume = v;
    }

    public void Toast(string line)
    {
        if (toast == null) return;
        if (_toastCo != null) StopCoroutine(_toastCo);
        _toastCo = StartCoroutine(ToastRoutine(line));
    }

    IEnumerator ToastRoutine(string line)
    {
        toastText.text = line;
        toast.SetActive(true);
        toast.transform.SetAsLastSibling();   // hiện trên cả popup (vd màn Thua)
        yield return new WaitForSeconds(1.6f);
        toast.SetActive(false);
    }

    // ---------- Bàn tay hướng dẫn ----------
    protected void PointAt(Vector3 world)
    {
        StopHand();
        if (hand == null) return;
        hand.gameObject.SetActive(true);
        _handCo = StartCoroutine(HandBob(world));
    }

    protected void PointDrag(System.Func<Vector3> from, Vector3 to)
    {
        StopHand();
        if (hand == null) return;
        hand.gameObject.SetActive(true);
        _handCo = StartCoroutine(HandDrag(from, to));
    }

    protected void StopHand()
    {
        if (_handCo != null) StopCoroutine(_handCo);
        _handCo = null;
        if (hand) hand.gameObject.SetActive(false);
        if (uiHand) uiHand.gameObject.SetActive(false);
    }

    /// <summary>Tay hướng dẫn kéo giữa 2 phần tử UI (vd: 2 ô túi đồ), vẽ trên HUD.</summary>
    protected void PointDragUI(RectTransform from, RectTransform to)
    {
        StopHand();
        if (uiHand == null || from == null || to == null) return;
        uiHand.gameObject.SetActive(true);
        uiHand.SetAsLastSibling();
        _handCo = StartCoroutine(HandDragUI(from, to));
    }

    IEnumerator HandDragUI(RectTransform from, RectTransform to)
    {
        var off = new Vector3(30f, -40f, 0) * uiHand.lossyScale.x;
        while (true)
        {
            for (float k = 0; k < 1; k += Time.deltaTime / 1.1f)
            {
                uiHand.position = Vector3.Lerp(from.position, to.position, Mathf.SmoothStep(0, 1, k)) + off;
                yield return null;
            }
            yield return new WaitForSeconds(0.45f);
        }
    }

    IEnumerator HandBob(Vector3 p)
    {
        while (true)
        {
            float s = Mathf.Abs(Mathf.Sin(Time.time * 4f));
            hand.transform.position = p + new Vector3(0.25f, -0.35f - s * 0.18f, 0);
            hand.transform.localScale = Vector3.one * (1f - s * 0.06f);
            yield return null;
        }
    }

    IEnumerator HandDrag(System.Func<Vector3> from, Vector3 to)
    {
        while (true)
        {
            Vector3 a = from();
            for (float k = 0; k < 1; k += Time.deltaTime / 1.2f)
            {
                float e = Mathf.SmoothStep(0, 1, k);
                hand.transform.position = Vector3.Lerp(a, to, e) + new Vector3(0.25f, -0.35f, 0);
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
        }
    }

    protected Vector3 UIToWorld(RectTransform rt)
    {
        Vector3 s = RectTransformUtility.WorldToScreenPoint(null, rt.position);
        var w = cam.ScreenToWorldPoint(s);
        w.z = 0;
        return w;
    }

    protected Vector2 WorldToScreen(Vector3 w) => cam.WorldToScreenPoint(w);

    // ---------- Nhặt đồ ----------
    protected void Collect(string item, GameObject worldObj)
    {
        Vector2 from = worldObj ? WorldToScreen(worldObj.transform.position) : new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (worldObj) worldObj.SetActive(false);
        inventory.Add(item, from);
        PickupSound();
    }

    /// <summary>Âm thu thập đồ — dùng chung cho nhặt đồ và mở cửa.</summary>
    protected void PickupSound()
    {
        if (pickupSfx != null) AudioManager.PlayClip(pickupSfx, 0.9f, 0.06f); else Sfx("item_found");
    }

    // ---------- Kết thúc ----------
    protected void Win()
    {
        if (finished) return;
        finished = true;
        StopHand();
        StartCoroutine(WinRoutine());
    }

    IEnumerator WinRoutine()
    {
        LevelLauncher.MarkCompleted(SceneManager.GetActiveScene().name);
        yield return new WaitForSeconds(rewardCoins > 0 ? 2.0f : 0.2f);
        Coins += rewardCoins;
        if (_skipped) GameAnalytics.LevelSkip(levelId);
        else GameAnalytics.LevelComplete(levelId, LevelTime, _boostersUsed, _continues);
        GameAnalytics.EarnCurrency("gold", rewardCoins, "level_reward");
        if (PlayerPrefs.GetInt("stamp_" + levelId, 0) == 0) GameAnalytics.StampEarned(levelId);
        PlayerPrefs.SetInt("cleared_" + levelId, 1);
        PlayerPrefs.SetInt("stamp_" + levelId, 1);
        PlayerPrefs.Save();
        // nhân vật / pet mới: chưa có trước khi qua màn (test: ép hiện, không lưu mở khoá)
        bool newChar = _testReward == 1 || (!string.IsNullOrEmpty(characterId) && !PlayerInventory.HasChar(characterId));
        bool newPet = _testReward == 2 || (!string.IsNullOrEmpty(petId) && !PlayerInventory.HasPet(petId));
        string charShown = _testReward == 1 ? TestCharId : characterId;
        string petShown = _testReward == 2 ? TestPetId : petId;
        if (_testReward == 0)
        {
            if (!string.IsNullOrEmpty(characterId)) PlayerInventory.UnlockChar(characterId);
            if (!string.IsNullOrEmpty(petId)) PlayerInventory.UnlockPet(petId);
        }
        _testReward = 0;
        RefreshCoins();
        if (bubble) bubble.SetActive(false);   // NPC nói xong câu cuối rồi mới hiện màn thắng
        Sprite reward = null; bool rewardIsPet = false;
        if (newRewardScreen != null)
        {
            if (newChar) reward = newRewardScreen.CharacterSprite(charShown);
            if (reward == null && newPet) { reward = newRewardScreen.PetSprite(petShown); rewardIsPet = reward != null; }
        }
        if (reward != null)
        {
            bool closed = false;
            newRewardScreen.Show(reward, rewardIsPet, () => closed = true);
            while (!closed) yield return null;   // tắt màn New rồi mới tới màn thắng
        }
        if (winScreen != null)
        {
            winPopup.SetActive(true);
            winScreen.Play(rewardCoins, levelLabel, reward);
        }
        else
        {
            if (winCoinText) winCoinText.text = "+" + rewardCoins;
            ShowPopup(winPopup);
            Sfx("reward_claim");
        }
    }

    /// <summary>Tiến độ màn (đã làm, tổng) – hiện trên màn Thua. (0,0) = không hiện số.</summary>
    public virtual Vector2Int Progress => Vector2Int.zero;

    void Lose()
    {
        if (finished) return;
        finished = true;
        StopHand();
        GameAnalytics.LevelFail(levelId, LevelTime, currentScene, Progress.x, Progress.y);
        if (bubble) bubble.SetActive(false);
        if (loseScreen != null) loseScreen.Play(this);
        else { ShowPopup(losePopup); Sfx("wrong_tap"); }
    }

    public void Pause(bool on)
    {
        if (finished) return;
        paused = on;
        if (on) ShowPopup(pausePopup); else pausePopup.SetActive(false);
    }

    public void Resume() => Pause(false);

    /// <summary>Chơi tiếp sau khi thua: cộng thêm giây (đã trả bằng kim cương hoặc xem QC).</summary>
    public void ContinueWithTime(float seconds)
    {
        _continues++;
        if (losePopup) losePopup.SetActive(false);
        finished = false;
        AddTime(seconds);
        Toast("+" + Mathf.RoundToInt(seconds) + " seconds");
    }

    // ---------- Test thắng / thua (LevelDebugTester, menu Tools > Test) ----------
    public bool DebugSolveStep() { if (finished) return false; if (paused) Pause(false); return AutoSolveStep(); }
    public void ForceWin() { if (paused) Pause(false); Win(); }

    // Test (Tools > Win Lose): ép hiện màn nhân vật / pet mới, không lưu mở khoá
    public const string TestCharId = "mushroom", TestPetId = "witch_cat";
    int _testReward;
    public void ForceWinWithNew(bool pet) { _testReward = pet ? 2 : 1; ForceWin(); }
    public void ForceLose() { if (paused) Pause(false); _timeLeft = 0; UpdateTimer(); Lose(); }

    public void ContinueAfterLose()
    {
        // Thêm 30 giây để chơi tiếp (dùng booster nếu có)
        if (!PlayerInventory.UseItem(PlayerInventory.Time)) { Toast("No +30 seconds boosters left"); return; }
        _continues++;
        GameAnalytics.LevelContinue(levelId, "booster");
        losePopup.SetActive(false);
        finished = false;
        AddTime(30);
    }

    /// <summary>Qua màn ngay bằng kim cương: vẫn nhận tem (và pet nếu có), không nhận vàng.</summary>
    public void SkipLevel()
    {
        if (finished) return;
        if (Gems < skipCost) { Toast("Not enough gems"); return; }
        Gems -= skipCost;
        _skipped = true;
        GameAnalytics.SpendCurrency("gem", skipCost, "skip_level");
        if (pausePopup) pausePopup.SetActive(false);
        paused = false;
        rewardCoins = 0;
        finished = true;
        StopHand();
        StartCoroutine(WinRoutine());
    }

    public void Retry() { LogQuit(); SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
    public void GoHome() { LogQuit(); SceneManager.LoadScene("Home"); }

    // Thoát khi màn chưa kết thúc (chưa thắng/thua) = bỏ ngang
    void LogQuit() { if (!finished) GameAnalytics.LevelQuit(levelId, LevelTime, currentScene); }

    protected void ShowPopup(GameObject p)
    {
        if (p == null) return;
        p.SetActive(true);
        Sfx("popup_open");
        StartCoroutine(PopIn(p.transform.GetChild(p.transform.childCount - 1)));
    }

    IEnumerator PopIn(Transform t)
    {
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.25f) { t.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, Back(k)); yield return null; }
        t.localScale = Vector3.one;
    }

    // ---------- Tiện ích ----------
    protected static void Sfx(string id) { if (AudioManager.Instance != null) AudioManager.Play(id); }

    protected static float Back(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
    }

    /// <summary>Mở cánh cửa quay quanh bản lề (đối tượng cha đặt ở mép bản lề).</summary>
    protected IEnumerator Swing(Transform hinge, float openScaleX = 0.12f, float time = 0.45f)
    {
        Vector3 s = hinge.localScale;
        for (float k = 0; k < 1; k += Time.deltaTime / time)
        {
            float e = Back(k);
            hinge.localScale = new Vector3(Mathf.LerpUnclamped(s.x, openScaleX, e), s.y, s.z);
            yield return null;
        }
        hinge.localScale = new Vector3(openScaleX, s.y, s.z);
    }

    protected IEnumerator Move(Transform t, Vector3 to, float time, float arc = 0f)
    {
        Vector3 a = t.position;
        for (float k = 0; k < 1; k += Time.deltaTime / time)
        {
            float e = Mathf.SmoothStep(0, 1, k);
            t.position = Vector3.Lerp(a, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * arc;
            yield return null;
        }
        t.position = to;
    }

    protected IEnumerator Rotate(Transform t, float toZ, float time)
    {
        float a = t.eulerAngles.z; if (a > 180) a -= 360;
        for (float k = 0; k < 1; k += Time.deltaTime / time)
        {
            t.rotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(a, toZ, Back(k)));
            yield return null;
        }
        t.rotation = Quaternion.Euler(0, 0, toZ);
    }

    protected IEnumerator PopAppear(Transform t, float time = 0.35f)
    {
        Vector3 s = t.localScale;
        t.gameObject.SetActive(true);
        for (float k = 0; k < 1; k += Time.deltaTime / time) { t.localScale = s * Back(k); yield return null; }
        t.localScale = s;
    }

    protected IEnumerator Shake(Transform t, float time = 0.3f, float amount = 0.08f)
    {
        Vector3 p = t.localPosition;
        for (float k = 0; k < time; k += Time.deltaTime) { t.localPosition = p + Vector3.right * Mathf.Sin(k * 60f) * amount; yield return null; }
        t.localPosition = p;
    }
}
