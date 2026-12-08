using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nút Play ở Home đổi màu theo độ khó của màn tiếp theo:
/// vàng = màn thường, tím = khó, đỏ = siêu khó. Màn không có trong bảng = thường.
/// </summary>
[RequireComponent(typeof(Image))]
public class PlayButtonDifficulty : MonoBehaviour
{
    public enum Difficulty { Normal, Hard, SuperHard }

    [Serializable]
    public class Entry
    {
        [Tooltip("Số màn (1 = Level1, 3 = Level3...)")]
        public int level = 1;
        public Difficulty difficulty;
    }

    public Sprite normal;
    public Sprite hard;
    public Sprite superHard;

    [Tooltip("Độ khó từng màn. Màn không có trong bảng = thường (vàng).")]
    public Entry[] levels = new Entry[0];

    void OnEnable() => Refresh();

    public Difficulty Get(int level)
    {
        if (levels != null)
            foreach (var e in levels)
                if (e != null && e.level == level) return e.difficulty;
        return Difficulty.Normal;
    }

    public void Refresh()
    {
        var img = GetComponent<Image>();
        Sprite s;
        switch (Get(LevelLauncher.CurrentLevel))
        {
            case Difficulty.Hard: s = hard; break;
            case Difficulty.SuperHard: s = superHard; break;
            default: s = normal; break;
        }
        if (s != null) img.sprite = s;
    }
}
