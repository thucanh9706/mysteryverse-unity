using UnityEngine;
using UnityEngine.UI;

/// <summary>Hiển thị số vàng / kim cương trên thanh HUD. Gọi SetValue(...) từ code game.</summary>
public class CurrencyDisplay : MonoBehaviour
{
    public Text label;
    [SerializeField] int value = 9706;
    [Tooltip("Rút gọn số lớn: 12500 -> 12.5K, 3400000 -> 3.4M")]
    public bool abbreviate = true;

    public int Value => value;

    void OnEnable() => Refresh();
    void OnValidate() => Refresh();

    public void SetValue(int v)
    {
        value = Mathf.Max(0, v);
        Refresh();
    }

    public void Add(int delta) => SetValue(value + delta);

    void Refresh()
    {
        if (label == null) return;
        label.text = abbreviate ? Format(value) : value.ToString();
    }

    static string Format(int v)
    {
        if (v >= 1000000) return (v / 1000000f).ToString("0.#") + "M";
        if (v >= 100000) return (v / 1000f).ToString("0.#") + "K";
        return v.ToString();
    }
}
