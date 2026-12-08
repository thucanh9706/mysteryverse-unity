using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Màn hình thắng (theo frame Figma "win"): tia sáng xoay, tem bật ra, đếm xu,
/// nút x2 xu bằng quảng cáo, pháo giấy hai bên. Nút Home về nhà, nút Next sang màn kế (chưa có thì về nhà).
/// </summary>
public class WinScreen : MonoBehaviour
{
    public RectTransform content;
    public RectTransform rays;
    public RectTransform header;
    public RectTransform stamp;
    public Text levelText;
    public GameObject coinGroup;
    public Text coinText;
    public Button doubleButton;
    public Button homeButton;
    public Button nextButton;
    public UIConfetti confetti;
    public AudioClip confettiSfx;
    [Tooltip("Nhạc ngắn khi thắng")]
    public AudioClip winSfx;
    [Range(0, 1)] public float winSfxVolume = 0.9f;

    [Tooltip("Số lần x2 bằng quảng cáo mỗi ngày")]
    public int doublePerDay = 5;
    public string nextScene = "Level2";

    [Header("Nhân vật / pet mới (frame Figma win có nhân vật)")]
    public Image rewardImage;
    [Tooltip("Vị trí / kích thước tem khi có nhân vật mới (tem nhỏ lại, lệch trái)")]
    public Vector2 stampPosWithReward = new Vector2(-64.5f, -62.5f);
    public Vector2 stampSizeWithReward = new Vector2(187f, 187f);
    Vector2 _stampPos, _stampSize;
    bool _stampCached;

    int _coins;
    bool _doubled;
    Vector2 _headerPos;
    bool _idle;
    float _idleT;

    const string AdKey = "ad_x2_win";

    void Awake()
    {
        if (header) _headerPos = header.anchoredPosition;
        if (doubleButton) doubleButton.onClick.AddListener(Double);
        if (homeButton) homeButton.onClick.AddListener(() => EventMapScreen.ShowAfterWin(() => SceneManager.LoadScene("Home")));   // hiện bản đồ event trước khi về Home
        if (nextButton) nextButton.onClick.AddListener(() => EventMapScreen.ShowAfterWin(Next));   // hiện bản đồ event trước khi sang màn sau
    }

    void Update()
    {
        if (rays) rays.Rotate(0, 0, -25f * Time.unscaledDeltaTime);
        if (_idle) HappyIdle();
    }

    /// <summary>Sau khi hiện xong: bảng tiêu đề nhún nhảy mừng theo nhịp, tem phập phồng nhẹ.</summary>
    void HappyIdle()
    {
        _idleT += Time.unscaledDeltaTime;
        if (false && header) // tiêu đề đứng yên sau khi hiện
        {
            // mỗi 1.6s nhảy 1 cái: lấy đà (bóp dẹt) -> bật lên -> tiếp đất
            float u = Mathf.Repeat(_idleT, 1.6f) / 0.55f;
            float y = 0f, sx = 1f, sy = 1f, rot = 2f * Mathf.Sin(_idleT * 2.4f);
            if (u < 1f)
            {
                if (u < 0.2f) { float s = Mathf.Sin(u / 0.2f * Mathf.PI) * 0.05f; sx += s; sy -= s; }
                else { float k = (u - 0.2f) / 0.8f; y = 22f * Mathf.Sin(k * Mathf.PI); float s = 0.03f * Mathf.Sin(k * Mathf.PI); sx -= s; sy += s; }
            }
            header.anchoredPosition = _headerPos + new Vector2(0, y);
            header.localScale = new Vector3(sx, sy, 1f);
            header.localRotation = Quaternion.Euler(0, 0, rot);
        }
        if (stamp)
        {
            float s = 1f + 0.035f * Mathf.Sin(_idleT * 3f);
            stamp.localScale = new Vector3(s, s, 1f);
            stamp.localRotation = Quaternion.Euler(0, 0, 3f * Mathf.Sin(_idleT * 1.7f));
        }
        if (rewardImage && rewardImage.gameObject.activeSelf)
        {
            // nhân vật / pet mới phập phồng giống tem (lệch nhịp một chút cho tự nhiên)
            float t = _idleT + 0.6f;
            float s = 1f + 0.035f * Mathf.Sin(t * 3f);
            rewardImage.transform.localScale = new Vector3(s, s, 1f);
            rewardImage.transform.localRotation = Quaternion.Euler(0, 0, 3f * Mathf.Sin(t * 1.7f));
        }
    }

    public void Play(int coins, string levelLabel, Sprite reward = null)
    {
        if (stamp && !_stampCached) { _stampPos = stamp.anchoredPosition; _stampSize = stamp.sizeDelta; _stampCached = true; }
        bool hasReward = reward != null && rewardImage != null;
        if (stamp)
        {
            stamp.anchoredPosition = hasReward ? stampPosWithReward : _stampPos;
            stamp.sizeDelta = hasReward ? stampSizeWithReward : _stampSize;
        }
        if (rewardImage)
        {
            rewardImage.transform.localRotation = Quaternion.identity;
            rewardImage.gameObject.SetActive(hasReward);
            if (hasReward) rewardImage.sprite = reward;
        }
        _coins = coins;
        _doubled = false;
        if (levelText) levelText.text = levelLabel;
        if (coinGroup) coinGroup.SetActive(coins > 0);
        if (coinText) coinText.text = "0";
        if (doubleButton) doubleButton.interactable = coins > 0 && DoublesLeft() > 0 && RewardedAd.IsAvailable;
        _idle = false; _idleT = 0f;
        if (header) { header.anchoredPosition = _headerPos; header.localRotation = Quaternion.identity; }
        if (stamp) stamp.localRotation = Quaternion.identity;
        StopAllCoroutines();
        StartCoroutine(Sequence());
    }

    IEnumerator Sequence()
    {
        // xuất hiện lần lượt: khung -> tiêu đề -> tem -> xu -> nút
        if (stamp) stamp.localScale = Vector3.zero;
        if (rewardImage) rewardImage.transform.localScale = Vector3.zero;
        if (header) { header.localScale = Vector3.one; header.anchoredPosition = _headerPos + new Vector2(0, 450); }
        if (homeButton) homeButton.transform.localScale = Vector3.zero;
        if (nextButton) nextButton.transform.localScale = Vector3.zero;

        AudioManager.PlayJingle(winSfx, winSfxVolume);
        yield return Pop(content, 0.3f, 0.75f);
        StartCoroutine(HeaderDrop());
        // pháo hai bên
        if (confetti)
        {
            confetti.Cannon(new Vector2(0.02f, 0.05f), 62f, 110, 24f, 1300f, 2300f);
            confetti.Cannon(new Vector2(0.98f, 0.05f), 118f, 110, 24f, 1300f, 2300f);
        }
        if (confettiSfx != null) AudioManager.PlayClip(confettiSfx, 0.9f);
        yield return new WaitForSecondsRealtime(0.15f);
        if (rewardImage && rewardImage.gameObject.activeSelf) StartCoroutine(Pop(rewardImage.transform, 0.4f, 0.2f));
        yield return Pop(stamp, 0.35f, 0.2f);
        if (confetti) confetti.Shower(70);
        yield return new WaitForSecondsRealtime(0.35f);
        if (confetti)
        {
            // loạt thứ 2 ở giữa hai bên
            confetti.Cannon(new Vector2(0.15f, 0.0f), 75f, 70, 18f, 1200f, 2000f);
            confetti.Cannon(new Vector2(0.85f, 0.0f), 105f, 70, 18f, 1200f, 2000f);
        }

        // đếm xu
        for (float k = 0; k < 1 && _coins > 0; k += Time.unscaledDeltaTime / 0.6f)
        {
            coinText.text = Mathf.RoundToInt(Mathf.Lerp(0, _coins, k)).ToString();
            yield return null;
        }
        if (coinText) coinText.text = _coins.ToString();

        StartCoroutine(Pop(homeButton ? homeButton.transform : null, 0.25f, 0.4f));
        yield return new WaitForSecondsRealtime(0.08f);
        yield return Pop(nextButton ? nextButton.transform : null, 0.25f, 0.4f);
        _idle = true;
    }

    /// <summary>Bảng "Level Cleared!" rơi từ trên xuống, nảy rồi lắc vui (giống màn Thua).</summary>
    IEnumerator HeaderDrop()
    {
        if (header == null) yield break;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.5f)
        {
            header.anchoredPosition = _headerPos + new Vector2(0, 450f * (1f - Bounce(k)));
            yield return null;
        }
        header.anchoredPosition = _headerPos;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.7f)
        {
            header.localRotation = Quaternion.Euler(0, 0, 6f * Mathf.Sin(k * Mathf.PI * 5f) * (1f - k));
            yield return null;
        }
        header.localRotation = Quaternion.identity;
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

    static float Back(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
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

    // ---------- x2 xu bằng quảng cáo ----------
    static string Today => DateTime.Now.ToString("yyyy-MM-dd");

    int DoublesLeft()
    {
        if (PlayerPrefs.GetString(AdKey + "_day", "") != Today) return doublePerDay;
        return Mathf.Max(0, doublePerDay - PlayerPrefs.GetInt(AdKey + "_count", 0));
    }

    void Double()
    {
        if (_doubled || _coins <= 0 || DoublesLeft() <= 0) return;
        doubleButton.interactable = false;
        RewardedAd.Show("win_double", ok =>
        {
            if (!ok) { doubleButton.interactable = true; return; }
            _doubled = true;
            if (PlayerPrefs.GetString(AdKey + "_day", "") != Today) { PlayerPrefs.SetString(AdKey + "_day", Today); PlayerPrefs.SetInt(AdKey + "_count", 0); }
            PlayerPrefs.SetInt(AdKey + "_count", PlayerPrefs.GetInt(AdKey + "_count", 0) + 1);
            LevelController.Coins += _coins;
            GameAnalytics.EarnCurrency("gold", _coins, "win_double_ad");       // lần đầu đã cộng khi thắng, giờ cộng thêm 1 lần nữa
            StartCoroutine(CountTo(_coins * 2));
            if (AudioManager.Instance != null) AudioManager.Play("coin_collect");
            if (confetti) confetti.Shower(30);
        });
    }

    IEnumerator CountTo(int target)
    {
        int start = _coins;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.5f)
        {
            coinText.text = Mathf.RoundToInt(Mathf.Lerp(start, target, k)).ToString();
            coinText.transform.localScale = Vector3.one * (1f + Mathf.Sin(k * Mathf.PI) * 0.3f);
            yield return null;
        }
        coinText.text = target.ToString();
        coinText.transform.localScale = Vector3.one;
        if (LevelController.Instance != null) LevelController.Instance.RefreshCoinsPublic();
    }

    void Next()
    {
        if (Application.CanStreamedLevelBeLoaded(nextScene)) SceneManager.LoadScene(nextScene);
        else SceneManager.LoadScene("Home");
    }
}
