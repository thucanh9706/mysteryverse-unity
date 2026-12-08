using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Phát nhạc nền và hiệu ứng cho cả game. Gọi AudioManager.Play("ui_click") ở bất cứ đâu.
/// Tôn trọng công tắc Music / Sound trong Setting. Tự gắn tiếng bấm cho mọi Button trong scene.
/// </summary>
public class AudioManager : MonoBehaviour
{
    [Serializable]
    public class Sfx
    {
        public string id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Cao độ gốc: nhỏ hơn 1 = trầm hơn")]
        [Range(0.5f, 1.5f)] public float pitch = 1f;
        [Tooltip("Lệch cao độ ngẫu nhiên +/- (để tiếng lặp lại không bị nhàm)")]
        [Range(0f, 0.2f)] public float pitchJitter = 0f;
    }

    public static AudioManager Instance { get; private set; }

    public AudioClip music;
    [Header("FMOD")]
    [Tooltip("Phát nhạc Home bằng FMOD (event bên dưới) thay cho AudioClip ở trên")]
    public bool useFmodMusic = true;
    public string fmodMusicEvent = "event:/Music/Home";
    FMOD.Studio.EventInstance _fmodMusic;
    bool _fmodPlaying;
    float _fmodVol;
    Coroutine _fmodFadeCo;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    [Tooltip("Bắt đầu phát lại từ đầu khi còn bấy nhiêu giây (đè lên đoạn kết nhỏ dần của bài)")]
    public float loopOverlap = 6f;
    [Tooltip("Thời gian lần phát mới to dần lên")]
    public float fadeInTime = 3f;
    public Sfx[] sounds;
    [Tooltip("Tự gắn tiếng ui_click cho mọi Button trong scene (trừ nền tối của popup)")]
    public bool autoButtonClicks = true;

    AudioSource _music, _music2, _sfx;
    float _fadeT = -1f;
    int _popupFrame = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject); // phát liên tục từ Loading sang Home
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        _music = gameObject.AddComponent<AudioSource>();
        _music.loop = false; _music.playOnAwake = false; _music.volume = musicVolume;
        _music2 = gameObject.AddComponent<AudioSource>();
        _music2.loop = false; _music2.playOnAwake = false; _music2.volume = 0f;
        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.playOnAwake = false;
        SettingsPopup.OnSettingChanged += OnSetting;
    }

    void OnDestroy()
    {
        SettingsPopup.OnSettingChanged -= OnSetting;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
        if (_fmodMusic.isValid()) { _fmodMusic.stop(FMOD.Studio.STOP_MODE.IMMEDIATE); _fmodMusic.release(); }
    }

    // ---------- Nhạc nền FMOD ----------
    // Vòng lặp và chỗ nối (đè nhạc + tiếng harp) làm sẵn trong FMOD Studio, ở đây chỉ bật/tắt và to/nhỏ dần.
    void PlayFmodMusic()
    {
        if (_fmodPlaying) return;
        if (!_fmodMusic.isValid()) _fmodMusic = FMODUnity.RuntimeManager.CreateInstance(fmodMusicEvent);
        if (_fmodFadeCo != null) StopCoroutine(_fmodFadeCo);
        _fmodPlaying = true;
        _fmodVol = 0f; ApplyFmodVolume();
        _fmodMusic.start();
        _fmodFadeCo = StartCoroutine(FmodFade(1f, switchFadeIn, false));
    }

    void StopFmodMusic()
    {
        if (!_fmodPlaying) return;
        _fmodPlaying = false;
        if (_fmodFadeCo != null) StopCoroutine(_fmodFadeCo);
        _fmodFadeCo = StartCoroutine(FmodFade(0f, switchFadeOut, true));
    }

    System.Collections.IEnumerator FmodFade(float to, float time, bool stopAtEnd)
    {
        float from = _fmodVol;
        for (float t = 0; t < time; t += Time.unscaledDeltaTime)
        {
            float k = t / time;
            _fmodVol = Mathf.Lerp(from, to, to > from ? k * k : 1f - (1f - k) * (1f - k));
            ApplyFmodVolume();
            yield return null;
        }
        _fmodVol = to; ApplyFmodVolume();
        if (stopAtEnd && _fmodMusic.isValid()) _fmodMusic.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        _fmodFadeCo = null;
    }

    void ApplyFmodVolume()
    {
        if (_fmodMusic.isValid()) _fmodMusic.setVolume(SettingsPopup.Get("music") ? musicVolume * _fmodVol : 0f);
    }

    void Start()
    {
        if (useFmodMusic) PlayFmodMusic();
        else if (music != null) { _music.clip = music; _music.Play(); }
        _music.mute = _music2.mute = !SettingsPopup.Get("music");
        if (autoButtonClicks) HookButtons();
    }

    // scene mới (vd Home sau Loading): gắn tiếng bấm cho các nút của nó
    AudioClip _homeMusic;

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (autoButtonClicks) HookButtons();
        if (_homeMusic == null) _homeMusic = music;
        if (scene.name == "Home")
        {
            if (useFmodMusic) PlayFmodMusic();
            else if (_homeMusic != null) SetMusic(_homeMusic);
        }
    }

    // Lặp nhạc: gần hết bài thì phát lại từ đầu ở nguồn thứ 2 (to dần), đè lên đoạn kết nhỏ dần -> không có khoảng lặng
    void Update()
    {
        if (useFmodMusic || _switching || music == null || _music.clip == null) return;
        if (_fadeT < 0f)
        {
            if (_music.isPlaying && _music.time >= music.length - loopOverlap)
            {
                (_music, _music2) = (_music2, _music);   // _music = lần phát mới, _music2 = lần cũ đang tan dần
                _music.clip = music; _music.volume = 0f; _music.time = 0f; _music.Play();
                _fadeT = 0f;
            }
            else if (!_music.isPlaying && !_music2.isPlaying) { _music.volume = musicVolume; _music.Play(); }
        }
        else
        {
            _fadeT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_fadeT / Mathf.Max(0.01f, fadeInTime));
            _music.volume = musicVolume * k;
            _music2.volume = musicVolume * (1f - k);
            if (k >= 1f) { _music2.Stop(); _fadeT = -1f; }
        }
    }

    void OnSetting(string key, bool on)
    {
        if (key == "music") { _music.mute = _music2.mute = !on; ApplyFmodVolume(); }
    }

    readonly System.Collections.Generic.HashSet<Button> _hooked = new System.Collections.Generic.HashSet<Button>();

    void HookButtons()
    {
        foreach (var b in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (!b.gameObject.scene.IsValid() || b.name == "Dim" || !_hooked.Add(b)) continue;
            b.onClick.AddListener(() => Play("ui_click"));
        }
    }

    /// <summary>Phát hiệu ứng theo id (tắt khi công tắc Sound tắt).</summary>
    [Tooltip("Đổi bài: thời gian bài cũ nhỏ dần")]
    public float switchFadeOut = 0.6f;
    [Tooltip("Đổi bài: khoảng lặng giữa 2 bài")]
    public float switchGap = 0.25f;
    [Tooltip("Đổi bài: thời gian bài mới to dần")]
    public float switchFadeIn = 1.5f;
    bool _switching;
    Coroutine _switchCo;

    /// <summary>Đổi nhạc nền (vd: nhạc màn chơi): bài cũ nhỏ dần, nghỉ một nhịp ngắn, bài mới to dần.</summary>
    public static void SetMusic(AudioClip clip)
    {
        var m = Instance;
        if (m == null || clip == null || m.music == clip) return;
        m.music = clip;
        if (m._switchCo != null) m.StopCoroutine(m._switchCo);
        m._switchCo = m.StartCoroutine(m.SwitchRoutine(clip));
    }

    /// <summary>Tắt nhạc nền (vd: vào màn chơi): bài đang phát nhỏ dần rồi dừng. Về Home sẽ tự phát lại nhạc Home.</summary>
    public static void StopMusic()
    {
        var m = Instance;
        if (m != null && m.useFmodMusic) { m.StopFmodMusic(); return; }
        if (m == null || m.music == null) return;
        m.music = null;
        if (m._switchCo != null) m.StopCoroutine(m._switchCo);
        m._switchCo = m.StartCoroutine(m.SwitchRoutine(null));
    }

    System.Collections.IEnumerator SwitchRoutine(AudioClip clip)
    {
        _switching = true;
        _fadeT = -1f;
        float v1 = _music.volume, v2 = _music2.volume;
        for (float t = 0; t < switchFadeOut; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / switchFadeOut;
            k *= k;   // nhỏ dần theo tai nghe (không tụt đột ngột ở cuối)
            _music.volume = v1 * k; _music2.volume = v2 * k;
            yield return null;
        }
        _music.Stop(); _music2.Stop();
        if (clip == null) { _switching = false; _switchCo = null; yield break; }   // chỉ tắt nhạc
        yield return new WaitForSecondsRealtime(switchGap);
        _music.clip = clip; _music.time = 0f; _music.volume = 0f; _music.Play();
        for (float t = 0; t < switchFadeIn; t += Time.unscaledDeltaTime)
        {
            float k = t / switchFadeIn;
            _music.volume = musicVolume * k * k;
            yield return null;
        }
        _music.volume = musicVolume;
        _switching = false;
        _switchCo = null;
    }

    /// <summary>Phát một âm thanh không có trong danh sách sounds (vd: âm riêng của màn chơi).</summary>
    public static void PlayClip(AudioClip clip, float volume = 1f, float pitchJitter = 0f)
    {
        var m = Instance;
        if (m == null || clip == null || !SettingsPopup.Get("sound")) return;
        m._sfx.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
        m._sfx.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// Phát nhạc ngắn (thắng / thua). Nếu chưa có AudioManager (vd vào thẳng màn chơi để test)
    /// thì tự tạo loa tạm để vẫn nghe được.
    /// </summary>
    public static void PlayJingle(AudioClip clip, float volume = 1f)
    {
        if (clip == null || !SettingsPopup.Get("sound")) return;
        if (Instance != null) { PlayClip(clip, volume); return; }
        var go = new GameObject("Jingle");
        var src = go.AddComponent<AudioSource>();
        src.spatialBlend = 0f;
        src.PlayOneShot(clip, volume);
        Destroy(go, clip.length + 0.2f);
    }

    public static void Play(string id)
    {
        var m = Instance;
        if (m == null || !SettingsPopup.Get("sound")) return;
        // nút mở popup đã có tiếng mở popup: bỏ tiếng bấm để không chồng 2 tiếng
        if (id == "ui_click" && m._popupFrame == Time.frameCount) return;
        if (id == "popup_open") m._popupFrame = Time.frameCount;
        foreach (var s in m.sounds)
        {
            if (s.id != id || s.clip == null) continue;
            m._sfx.pitch = s.pitch + UnityEngine.Random.Range(-s.pitchJitter, s.pitchJitter);
            m._sfx.PlayOneShot(s.clip, s.volume);
            return;
        }
    }
}
