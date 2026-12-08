using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pháo giấy (confetti) vẽ bằng UI Image, chạy trên Canvas Screen Space - Overlay.
/// Gọi Cannon(...) để bắn một loạt từ một điểm, hoặc Shower(...) để rắc từ mép trên.
/// Đặt component này trên một RectTransform phủ toàn màn hình, không chặn bấm.
/// </summary>
public class UIConfetti : MonoBehaviour
{
    public Sprite pieceSprite;
    public Color[] colors =
    {
        new Color32(255, 92, 120, 255), new Color32(255, 196, 61, 255), new Color32(96, 205, 120, 255),
        new Color32(80, 170, 255, 255), new Color32(185, 120, 255, 255), new Color32(255, 140, 60, 255)
    };
    [Tooltip("Phóng to mảnh giấy")]
    public float sizeScale = 2.2f;
    public float gravity = 1400f;
    public float drag = 1.1f;
    public float lifetime = 3.2f;

    class Piece
    {
        public RectTransform rt;
        public Image img;
        public Vector2 vel;
        public float rot, rotSpeed, flutter, flutterSpeed, age, life;
    }

    readonly List<Piece> _live = new List<Piece>();
    readonly Stack<Piece> _pool = new Stack<Piece>();
    RectTransform _rt;

    void Awake() => _rt = (RectTransform)transform;

    /// <summary>Bắn một loạt từ điểm (toạ độ chuẩn hoá 0..1 của khung), theo góc (độ, 90 = thẳng lên).</summary>
    public void Cannon(Vector2 origin01, float angleDeg, int count = 60, float spreadDeg = 22f, float speedMin = 900f, float speedMax = 1700f)
    {
        var size = _rt.rect.size;
        var p0 = new Vector2((origin01.x - _rt.pivot.x) * size.x, (origin01.y - _rt.pivot.y) * size.y);
        for (int i = 0; i < count; i++)
        {
            float a = (angleDeg + Random.Range(-spreadDeg, spreadDeg)) * Mathf.Deg2Rad;
            float sp = Random.Range(speedMin, speedMax);
            Spawn(p0, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp);
        }
    }

    /// <summary>Rắc giấy rơi từ mép trên xuống.</summary>
    public void Shower(int count = 50)
    {
        var size = _rt.rect.size;
        for (int i = 0; i < count; i++)
        {
            var p = new Vector2(Random.Range(-0.5f, 0.5f) * size.x, size.y * (0.5f + Random.Range(0.02f, 0.25f)));
            Spawn(p, new Vector2(Random.Range(-120f, 120f), Random.Range(-250f, 50f)));
        }
    }

    void Spawn(Vector2 pos, Vector2 vel)
    {
        var pc = _pool.Count > 0 ? _pool.Pop() : Create();
        pc.rt.gameObject.SetActive(true);
        pc.rt.anchoredPosition = pos;
        bool round = Random.value < 0.25f;
        pc.rt.sizeDelta = (round ? Vector2.one * Random.Range(12f, 18f) : new Vector2(Random.Range(14f, 26f), Random.Range(8f, 13f))) * sizeScale;
        pc.img.color = colors[Random.Range(0, colors.Length)];
        pc.vel = vel;
        pc.rot = Random.Range(0f, 360f);
        pc.rotSpeed = Random.Range(-540f, 540f);
        pc.flutter = Random.Range(0f, 10f);
        pc.flutterSpeed = Random.Range(5f, 10f);
        pc.age = 0;
        pc.life = lifetime * Random.Range(0.75f, 1.15f);
        _live.Add(pc);
    }

    Piece Create()
    {
        var go = new GameObject("Confetti", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(_rt, false);
        var img = go.GetComponent<Image>();
        img.sprite = pieceSprite;
        img.raycastTarget = false;
        return new Piece { rt = rt, img = img };
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            var p = _live[i];
            p.age += dt;
            if (p.age >= p.life) { p.rt.gameObject.SetActive(false); _pool.Push(p); _live.RemoveAt(i); continue; }
            p.vel.y -= gravity * dt;
            p.vel *= 1f / (1f + drag * dt);
            if (p.vel.y < -380f) p.vel.y = -380f;   // rơi chậm như giấy
            float sway = Mathf.Sin(p.age * p.flutterSpeed + p.flutter) * 60f;
            p.rt.anchoredPosition += new Vector2(p.vel.x + sway, p.vel.y) * dt;
            p.rot += p.rotSpeed * dt;
            // lật giấy: co giãn chiều dọc theo sin để trông như đang xoay trong không khí
            p.rt.localScale = new Vector3(1f, Mathf.Abs(Mathf.Cos(p.age * p.flutterSpeed * 0.8f + p.flutter)) * 0.8f + 0.2f, 1f);
            p.rt.localRotation = Quaternion.Euler(0, 0, p.rot);
            float fade = Mathf.Clamp01((p.life - p.age) / 0.5f);
            var c = p.img.color; c.a = fade; p.img.color = c;
        }
    }

    public void Clear()
    {
        foreach (var p in _live) { p.rt.gameObject.SetActive(false); _pool.Push(p); }
        _live.Clear();
    }
}
