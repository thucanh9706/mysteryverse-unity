using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bảng xếp hạng (cuộn dọc, top 20). Gọi SetRow để điền tên, điểm, avatar cho từng hàng.</summary>
public class RankingPopup : MonoBehaviour
{
    [Serializable]
    public class Row
    {
        public Text nameText;
        public Text scoreText;
        public Image avatar;
    }

    public Row[] rows;
    public ScrollRect scroll;

    void OnEnable()
    {
        // mỗi lần mở popup thì quay về đầu danh sách
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    public void SetRow(int index, string playerName, int score, Sprite avatar = null)
    {
        if (rows == null || index < 0 || index >= rows.Length) return;
        var r = rows[index];
        if (r.nameText != null) r.nameText.text = playerName;
        if (r.scoreText != null) r.scoreText.text = score.ToString("N0");
        if (avatar != null && r.avatar != null) r.avatar.sprite = avatar;
    }

    public void Clear()
    {
        if (rows == null) return;
        foreach (var r in rows)
        {
            if (r.nameText != null) r.nameText.text = "";
            if (r.scoreText != null) r.scoreText.text = "";
        }
    }
}
