using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Popup / màn hình phủ lên Home. Mở bằng Open(), đóng bằng Close().
/// Có hiệu ứng mờ nền + nảy nhẹ phần nội dung.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class UIPopup : MonoBehaviour
{
    [Tooltip("Phần nội dung sẽ nảy khi mở (để trống nếu không muốn nảy)")]
    public RectTransform content;
    [Tooltip("Nút nền tối: bấm ra ngoài để đóng")]
    public Button dimButton;
    public bool closeOnDim = true;
    public float duration = 0.22f;
    [Tooltip("Các canvas con (vd thanh vàng/kim cương) được đưa lên trên popup khi mở")]
    public Canvas[] raiseOnOpen;
    public int raisedOrder = 400;

    CanvasGroup _group;
    Coroutine _anim;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        if (dimButton != null) dimButton.onClick.AddListener(() => { if (closeOnDim) Close(); });
    }

    public void Open()
    {
        if (_group == null) _group = GetComponent<CanvasGroup>();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Raise(true);
        Play(true);
    }

    public void Close()
    {
        if (!gameObject.activeSelf) return;
        Play(false);
    }

    public void Toggle() { if (IsOpen) Close(); else Open(); }

    void Play(bool opening)
    {
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(Animate(opening));
    }

    IEnumerator Animate(bool opening)
    {
        _group.interactable = false;
        _group.blocksRaycasts = true;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            float a = opening ? k : 1f - k;
            _group.alpha = a;
            if (content != null)
            {
                float sc = opening ? Mathf.LerpUnclamped(0.85f, 1f, EaseOutBack(k)) : Mathf.Lerp(1f, 0.9f, k);
                content.localScale = new Vector3(sc, sc, 1f);
            }
            yield return null;
        }
        _group.alpha = opening ? 1f : 0f;
        if (content != null) content.localScale = Vector3.one;
        _group.interactable = opening;
        _group.blocksRaycasts = opening;
        if (!opening) { Raise(false); gameObject.SetActive(false); }
        _anim = null;
    }

    void Raise(bool on)
    {
        if (raiseOnOpen == null) return;
        foreach (var c in raiseOnOpen)
        {
            if (c == null) continue;
            c.overrideSorting = on;
            c.sortingOrder = on ? raisedOrder : 0;
        }
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}
