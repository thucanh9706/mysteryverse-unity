using UnityEngine;

/// <summary>
/// Vật bấm được / thả đồ vào được trong màn chơi. Cần Collider2D.
/// LevelController đọc <see cref="id"/> để biết người chơi vừa chạm hay thả đồ vào vật nào.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelClickable : MonoBehaviour
{
    [Tooltip("Tên dùng trong code màn chơi, vd: pot, key, door, oven")]
    public string id;
    [Tooltip("Tắt để vật vẫn hiện nhưng không bấm/thả vào được")]
    public bool interactable = true;

    SpriteRenderer _sr;

    public int SortingOrder => _sr != null ? _sr.sortingOrder : 0;
    public SpriteRenderer Renderer => _sr;

    void Awake() => _sr = GetComponentInChildren<SpriteRenderer>();

    public bool CanUse => interactable && isActiveAndEnabled && gameObject.activeInHierarchy;
}
