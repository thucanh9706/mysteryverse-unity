using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tải scene tiếp theo ở nền và chạy thanh loading.
/// Thanh fill dùng SpriteRenderer kiểu Sliced, pivot ở mép trái, nên chỉ cần đổi size.x.
/// Kính lúp và lấp lánh chạy theo đầu thanh fill.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    [Header("Scene")]
    public string nextScene = "Home";
    [Tooltip("Thời gian tối thiểu hiển thị màn loading (giây), để kịp xem animation")]
    public float minDuration = 3.5f;
    [Tooltip("Chờ thêm một chút khi thanh đã đầy rồi mới chuyển scene")]
    public float holdAtFull = 0.35f;

    [Header("Bar")]
    public SpriteRenderer fill;
    public float minWidth = 0.4f;
    public float maxWidth = 9.8f;
    public Transform followFillEnd;          // kính lúp
    public Vector2 followOffset;
    public Transform sparkles;
    public Vector2 sparklesOffset;

    [Header("Debug")]
    [Range(0f, 1f)] public float previewProgress = 0.65f;
    public bool loadOnStart = true;

    float _shown;

#if UNITY_EDITOR
    // Xem trước thanh loading trong Edit mode (kéo thanh Preview Progress)
    void OnValidate()
    {
        if (Application.isPlaying) return;
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying) SetProgress(previewProgress);
        };
    }
#endif

    void Start()
    {
        SetProgress(0f);
        if (loadOnStart) StartCoroutine(Load());
    }

    IEnumerator Load()
    {
        AsyncOperation op = null;
        if (!string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
        {
            op = SceneManager.LoadSceneAsync(nextScene);
            op.allowSceneActivation = false;
        }
        else
        {
            Debug.LogWarning($"[LoadingScreen] Scene '{nextScene}' chưa có trong Build Settings, chỉ chạy thanh loading.");
        }

        float t = 0f;
        while (_shown < 0.999f)
        {
            t += Time.deltaTime;
            float real = op != null ? Mathf.Clamp01(op.progress / 0.9f) : 1f;
            float timed = Mathf.Clamp01(t / Mathf.Max(0.01f, minDuration));
            float target = Mathf.Min(real, timed);
            _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime * 1.5f);
            SetProgress(EaseOut(_shown));
            yield return null;
        }
        SetProgress(1f);
        yield return new WaitForSeconds(holdAtFull);
        if (op != null) op.allowSceneActivation = true;
    }

    public void SetProgress(float p)
    {
        if (fill == null) return;
        var size = fill.size;
        size.x = Mathf.Lerp(minWidth, maxWidth, Mathf.Clamp01(p));
        fill.size = size;

        Vector3 end = fill.transform.TransformPoint(new Vector3(size.x, 0f, 0f));
        if (followFillEnd) followFillEnd.position = end + (Vector3)followOffset;
        if (sparkles) sparkles.position = end + (Vector3)sparklesOffset;
    }

    static float EaseOut(float x) => 1f - (1f - x) * (1f - x);
}
