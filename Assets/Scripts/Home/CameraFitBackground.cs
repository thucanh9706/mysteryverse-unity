using UnityEngine;

/// <summary>Chỉnh orthographicSize để ảnh nền phủ kín màn hình ở mọi tỉ lệ (không viền đen).</summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CameraFitBackground : MonoBehaviour
{
    public SpriteRenderer background;
    [Tooltip("Bật: luôn hiện đủ cả ảnh (thừa thì lộ viền trên/dưới hoặc hai bên). Tắt: phủ kín màn hình, cắt bớt mép ảnh.")]
    public bool fitWholeImage = false;

    Camera _cam;

    void OnEnable() => _cam = GetComponent<Camera>();

    void LateUpdate()
    {
        if (background == null || _cam == null || !_cam.orthographic) return;
        Vector2 size = background.sprite != null ? (Vector2)background.sprite.bounds.size : Vector2.one;
        size = Vector2.Scale(size, background.transform.lossyScale);

        float screenAspect = (float)_cam.pixelWidth / Mathf.Max(1, _cam.pixelHeight);
        float bgAspect = size.x / size.y;
        bool wider = screenAspect > bgAspect;
        if (fitWholeImage) wider = !wider;
        _cam.orthographicSize = wider
            ? size.x / screenAspect * 0.5f   // màn rộng hơn ảnh: khớp chiều ngang
            : size.y * 0.5f;                  // màn hẹp hơn: khớp chiều dọc, cắt hai bên

        Vector3 p = background.transform.position;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
    }
}
