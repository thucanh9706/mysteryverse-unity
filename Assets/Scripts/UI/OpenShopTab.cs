using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gắn lên nút (vd dấu + cạnh thanh vàng / kim cương): bấm vào thì mở Shop ở đúng tab.
/// </summary>
[RequireComponent(typeof(Button))]
public class OpenShopTab : MonoBehaviour
{
    public UIPopup shop;
    public UITabGroup tabs;
    [Tooltip("Số thứ tự tab cần mở (0 = Gift Packs, 1 = Items, 2 = Coins)")]
    public int tab = 2;

    void Awake() { GetComponent<Button>().onClick.AddListener(Open); }

    public void Open()
    {
        if (shop == null) return;
        if (tabs != null) tabs.SetSilently(tab);   // chọn tab trước, Shop mở ra là thấy luôn
        shop.Open();
    }
}
