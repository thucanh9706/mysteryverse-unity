using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Màn "NEW CHARACTER" / "NEW PET" (frame Figma "new char"): hiện trước màn Thắng khi hoàn thành màn
/// có nhân vật hoặc pet mới. Tia sáng xoay phía sau, nhân vật bật ra rồi đung đưa nhẹ.
/// Chạm bất kỳ đâu để tắt, sau đó mới tới màn Thắng.
/// </summary>
public class NewRewardScreen : MonoBehaviour
{
    [Serializable]
    public class Art
    {
        public string id;
        public Sprite sprite;
    }

    public CanvasGroup group;
    public RectTransform rays;
    public Image character;
    public Text title;
    public Button tapArea;

    [Header("Ảnh nhân vật / pet theo id (giống id trong Collection)")]
    public Art[] characters;
    public Art[] pets;

    public string characterTitle = "NEW CHARACTER";
    public string petTitle = "NEW PET";
    [Tooltip("Tốc độ xoay tia sáng (độ / giây)")]
    public float raySpeed = 14f;
    [Tooltip("Chờ bao lâu mới cho chạm để tắt (tránh bấm nhầm)")]
    public float minShowTime = 0.8f;
    public AudioClip showSfx;

    Action _onClosed;
    float _shownAt;
    bool _closing;

    void Awake()
    {
        if (tapArea) tapArea.onClick.AddListener(Close);
    }

    void Update()
    {
        if (rays) rays.Rotate(0, 0, -raySpeed * Time.unscaledDeltaTime);
    }

    public Sprite CharacterSprite(string id) => Find(characters, id);
    public Sprite PetSprite(string id) => Find(pets, id);

    static Sprite Find(Art[] list, string id)
    {
        if (list == null || string.IsNullOrEmpty(id)) return null;
        foreach (var a in list) if (a != null && a.id == id) return a.sprite;
        return null;
    }

    /// <summary>Hiện màn. isPet = true thì tiêu đề "NEW PET". onClosed chạy sau khi người chơi chạm để tắt.</summary>
    public void Show(Sprite sprite, bool isPet, Action onClosed)
    {
        _onClosed = onClosed;
        _closing = false;
        gameObject.SetActive(true);
        if (character) { character.sprite = sprite; character.enabled = sprite != null; }
        if (title) title.text = isPet ? petTitle : characterTitle;
        _shownAt = Time.unscaledTime;
        StopAllCoroutines();
        StartCoroutine(Appear());
    }

    IEnumerator Appear()
    {
        if (group) group.alpha = 0f;
        if (rays) rays.localScale = Vector3.one * 0.3f;
        if (title) title.transform.localScale = Vector3.zero;
        var idle = character ? character.GetComponent<UIIdleCharacter>() : null;
        if (idle) idle.enabled = false;
        if (character) character.transform.localScale = Vector3.zero;

        if (showSfx != null) AudioManager.PlayJingle(showSfx, 0.9f);
        else AudioManager.Play("reward_claim");

        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.25f)
        {
            if (group) group.alpha = k;
            yield return null;
        }
        if (group) group.alpha = 1f;

        StartCoroutine(Grow(rays, 0.3f, 0.6f));
        yield return Pop(character ? character.transform : null, 0.45f);
        if (idle) { idle.enabled = true; idle.Celebrate(); }
        yield return Pop(title ? title.transform : null, 0.35f);
    }

    public void Close()
    {
        if (_closing || Time.unscaledTime - _shownAt < minShowTime) return;
        _closing = true;
        StopAllCoroutines();
        StartCoroutine(Hide());
    }

    IEnumerator Hide()
    {
        float a0 = group ? group.alpha : 1f;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / 0.25f)
        {
            if (group) group.alpha = a0 * (1f - k);
            yield return null;
        }
        gameObject.SetActive(false);
        var cb = _onClosed; _onClosed = null;
        cb?.Invoke();
    }

    static IEnumerator Grow(Transform t, float from, float time)
    {
        if (t == null) yield break;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / time)
        {
            float e = 1f - Mathf.Pow(1f - k, 3f);
            t.localScale = Vector3.one * Mathf.Lerp(from, 1f, e);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    static IEnumerator Pop(Transform t, float time)
    {
        if (t == null) yield break;
        for (float k = 0; k < 1; k += Time.unscaledDeltaTime / time)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            float e = 1 + c3 * Mathf.Pow(k - 1, 3) + c1 * Mathf.Pow(k - 1, 2);
            t.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, e);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
