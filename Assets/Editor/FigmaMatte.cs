using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Ảnh export từ Figma MCP bị dính nền canvas (#1E1E1E). Hàm này tách nền đó ra thành trong suốt,
/// và gỡ màu nền khỏi các điểm ảnh ở mép (khử viền đen).
/// </summary>
public static class FigmaMatte
{
    public static string Unmatte(string path, int band = 6, float tol = 0.035f, bool force = false)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(path));
        int w = tex.width, h = tex.height;
        var px = tex.GetPixels();
        Color B = force ? new Color(0.118f, 0.118f, 0.118f, 1f) : px[0];
        if (!force && Mathf.Abs(B.r - 0.118f) > 0.03f || Mathf.Abs(B.g - 0.118f) > 0.03f || Mathf.Abs(B.b - 0.118f) > 0.03f)
            return path + " skip (corner " + B + ")";

        // 1) loang nền từ viền ảnh
        var bg = new bool[w * h];
        var q = new Queue<int>();
        System.Func<int, bool> near = i => Mathf.Abs(px[i].r - B.r) < tol && Mathf.Abs(px[i].g - B.g) < tol && Mathf.Abs(px[i].b - B.b) < tol;
        for (int x = 0; x < w; x++) { Seed(x, 0); Seed(x, h - 1); }
        for (int y = 0; y < h; y++) { Seed(0, y); Seed(w - 1, y); }
        void Seed(int x, int y) { int i = y * w + x; if (!bg[i] && near(i)) { bg[i] = true; q.Enqueue(i); } }
        while (q.Count > 0)
        {
            int i = q.Dequeue(); int x = i % w, y = i / w;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int j = ny * w + nx; if (!bg[j] && near(j)) { bg[j] = true; q.Enqueue(j); }
            }
        }

        // 2) khoảng cách tới nền (tối đa band+1)
        var dist = new int[w * h];
        for (int i = 0; i < dist.Length; i++) dist[i] = bg[i] ? 0 : int.MaxValue;
        for (int i = 0; i < dist.Length; i++) if (bg[i]) q.Enqueue(i);
        while (q.Count > 0)
        {
            int i = q.Dequeue(); int x = i % w, y = i / w; int d = dist[i];
            if (d > band) continue;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int j = ny * w + nx; if (dist[j] > d + 1) { dist[j] = d + 1; q.Enqueue(j); }
            }
        }

        // 3) lan màu "lõi" (điểm xa nền) ra vùng mép để biết màu thật F
        var F = new Color[w * h];
        var has = new bool[w * h];
        for (int i = 0; i < dist.Length; i++) if (!bg[i] && dist[i] > band) { F[i] = px[i]; has[i] = true; q.Enqueue(i); }
        while (q.Count > 0)
        {
            int i = q.Dequeue(); int x = i % w, y = i / w;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int j = ny * w + nx; if (!has[j] && !bg[j]) { has[j] = true; F[j] = F[i]; q.Enqueue(j); }
            }
        }

        // 4) tính alpha
        var outPx = new Color[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            if (bg[i]) { outPx[i] = new Color(0, 0, 0, 0); continue; }
            if (dist[i] > band) { c.a = 1; outPx[i] = c; continue; }
            float a;
            if (has[i])
            {
                var f = F[i];
                Vector3 fb = new Vector3(f.r - B.r, f.g - B.g, f.b - B.b);
                Vector3 cb = new Vector3(c.r - B.r, c.g - B.g, c.b - B.b);
                float l2 = Vector3.Dot(fb, fb);
                a = l2 < 0.002f ? 1f : Mathf.Clamp01(Vector3.Dot(cb, fb) / l2);
            }
            else
            {
                // điểm mảnh (không có lõi): kiểu "color to alpha"
                a = 0f;
                a = Mathf.Max(a, Chan(c.r, B.r)); a = Mathf.Max(a, Chan(c.g, B.g)); a = Mathf.Max(a, Chan(c.b, B.b));
            }
            if (a <= 0.003f) { outPx[i] = new Color(0, 0, 0, 0); continue; }
            var o = new Color(
                Mathf.Clamp01((c.r - (1 - a) * B.r) / a),
                Mathf.Clamp01((c.g - (1 - a) * B.g) / a),
                Mathf.Clamp01((c.b - (1 - a) * B.b) / a), a);
            outPx[i] = o;
        }
        var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
        dst.SetPixels(outPx); dst.Apply();
        File.WriteAllBytes(path, dst.EncodeToPNG());
        Object.DestroyImmediate(tex); Object.DestroyImmediate(dst);
        return path + " ok";
    }

    static float Chan(float c, float b) => c > b ? (c - b) / (1f - b) : (b - c) / Mathf.Max(b, 0.0001f);
}
