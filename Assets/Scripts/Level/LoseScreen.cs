using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn Thua (theo frame Figma "lose", trang Cuối kỳ): khung nảy ra, bảng "Level Failed!" rơi xuống
/// và lắc, nhân vật khóc (UISadCharacter), 2 nút Home / Chơi lại bật lần lượt.
/// Các nút thêm giờ (kim cương / quảng cáo) là tuỳ chọn: để trống thì không dùng.
/// </summary>
public class LoseScreen : MonoBehaviour
{
    public RectTransform content;
    [Tooltip("Bảng tiêu đề \"Level Failed!\" – rơi xuống khi mở")]
    public RectTransform header;
    public Text levelText;
    public UISadCharacter character;
    public Button homeButton;
    public Button retryButton;
    [Tooltip("Nhạc ngắn khi thua")]
    public AudioClip loseSfx;
    [Range(0, 1)] public float loseSfxVolume = 0.9f;

    [Header("Tuỳ chọn: chơi tiếp")]
    public Button gemButton;
    public Button adButton;
    public int gemCost = 20;
    public float gemSeconds = 60f;
    public float adSeconds = 30f;

    LevelController _ctrl;
    Vector2 _headerPos;
    bool _busy;

    void Awake()
    {
        if (header) _headerPos = header.anchoredPosition;   // vị trí gốc, để mở lại nhiều lần không bị lệch
        if (homeButton) homeButton.onClick.AddListener(() => { if (_ctrl) _ctrl.GoHome(); });
        if (retryButton) retryButton.onClick.AddListener(() => { if (_ctrl) _ctrl.Retry(); });
        if (gemButton) gemButton.onClick.AddListener(BuyTime);
        if (adButton) adButton.onClick.AddListener(WatchAd);
    }

    public void Play(LevelController ctrl)
    {
        _ctrl = ctrl;
        _busy = false;
        gameObject.SetActive(true);
        if (levelText && ctrl) levelText.text = ctrl.levelLabel;
        if (adButton) adButton.interactable = RewardedAd.IsAvailable;
        StopAllCoroutines();
        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        var buttons = new Transform[]
        {
            gemButton ? gemButton.transform : null, adButton ? adButton.transform : null,
            homeButton ? homeButton.transform : null, retryButton ? retryButton.transform : null
        };
        foreach (var b in buttons) if (b) b.localScale = Vector3.zero;

        Vector2 headerPos = _headerPos;
        if (header) header.localRotation = Quaternion.identity;
        if (header) header.anchoredPosition = headerPos + new Vector2(0, 450);

        if (character) character.PlaySad();
        if (loseSfx != null) AudioManager.PlayJingle(loseSfx, loseSfxVolume); else Sfx("popup_open");
        yield return Pop(content, 0.3f, 0.75f);

        // bảng "Level Failed!" rơi xuống, nảy, rồi lắc nhẹ, sau đó đứng yên
        if (header)
        {
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.5f)
            {
                header.anchoredPosition = headerPos + new Vector2(0, 450f * (1f - Bounce(k)));
                yield return null;
            }
            header.anchoredPosition = headerPos;
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.7f)
            {
                header.localRotation = Quaternion.Euler(0, 0, 5f * Mathf.Sin(k * Mathf.PI * 5f) * (1f - k));
                yield return null;
            }
            header.localRotation = Quaternion.identity;
        }

        foreach (var b in buttons)
        {
            if (!b) continue;
            StartCoroutine(Pop(b, 0.28f, 0f));
            yield return new WaitForSecondsRealtime(0.1f);
        }

    }

    // ---------- Chơi tiếp (tuỳ chọn) ----------
    void BuyTime()
    {
        if (_busy || _ctrl == null) return;
        if (LevelController.Gems < gemCost) { _ctrl.Toast("Not enough gems"); return; }
        LevelController.Gems -= gemCost;
        GameAnalytics.SpendCurrency("gem", gemCost, "continue_time");
        GameAnalytics.LevelContinue(_ctrl.levelId, "gem");
        _busy = true;
        _ctrl.ContinueWithTime(gemSeconds);
    }

    void WatchAd()
    {
        if (_busy || _ctrl == null) return;
        _busy = true;
        RewardedAd.Show("lose_continue", ok =>
        {
            _busy = false;
            if (this == null) return;
            if (ok) { GameAnalytics.LevelContinue(_ctrl.levelId, "ad"); _ctrl.ContinueWithTime(adSeconds); }
            else _ctrl.Toast("No ad available, please try again later");
        });
    }

    // ---------- Tiện ích ----------
    static void Sfx(string id) { if (AudioManager.Instance != null) AudioManager.Play(id); }

    static float Back(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
    }

    static float Bounce(float x)
    {
        x = Mathf.Clamp01(x);
        const float n1 = 7.5625f, d1 = 2.75f;
        if (x < 1 / d1) return n1 * x * x;
        if (x < 2 / d1) return n1 * (x -= 1.5f / d1) * x + 0.75f;
        if (x < 2.5 / d1) return n1 * (x -= 2.25f / d1) * x + 0.9375f;
        return n1 * (x -= 2.625f / d1) * x + 0.984375f;
    }

    IEnumerator Pop(Transform t, float time, float from)
    {
        if (t == null) yield break;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / time)
        {
            t.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, Back(k));
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
