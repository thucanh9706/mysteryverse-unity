using UnityEngine;

/// <summary>Gắn trên mỗi vật do tool import dựng, để luật chơi tìm vật theo id.</summary>
public class LevelObjectRef : MonoBehaviour
{
    public string id;
    public LevelObjKind kind;
    public int scene;
    [Tooltip("Cửa: transform bản lề (xoay/scale khi mở)")]
    public Transform hinge;
    public SpriteRenderer sprite;
    public LevelClickable click;
}
