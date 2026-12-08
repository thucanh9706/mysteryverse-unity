using System.IO;
using System.Net;
using UnityEditor;
using UnityEngine;

/// <summary>Tiện ích editor: tải ảnh từ Figma về project và cắt sprite từ ảnh sprite sheet.</summary>
public static class FigmaImport
{
    public static string Download(string url, string assetPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
        using (var wc = new WebClient())
        {
            var data = wc.DownloadData(url);
            File.WriteAllBytes(assetPath, data);
            return assetPath + " " + data.Length;
        }
    }

    /// <summary>
    /// Cắt một vùng từ sheet giống cách Figma crop: khung (cw x ch), ảnh con đặt ở (l,t) với kích thước (w x h).
    /// </summary>
    public static string Crop(string sheetPath, string outPath, float cw, float ch, float l, float t, float w, float h, float scale = 1f)
    {
        var src = new Texture2D(2, 2);
        src.LoadImage(File.ReadAllBytes(sheetPath));
        float sx = src.width / w, sy = src.height / h;
        int x = Mathf.RoundToInt(-l * sx), y = Mathf.RoundToInt(-t * sy);
        int pw = Mathf.RoundToInt(cw * sx), ph = Mathf.RoundToInt(ch * sy);
        x = Mathf.Clamp(x, 0, src.width - 1); y = Mathf.Clamp(y, 0, src.height - 1);
        pw = Mathf.Min(pw, src.width - x); ph = Mathf.Min(ph, src.height - y);
        var px = src.GetPixels(x, src.height - y - ph, pw, ph);
        var dst = new Texture2D(pw, ph, TextureFormat.RGBA32, false);
        dst.SetPixels(px); dst.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllBytes(outPath, dst.EncodeToPNG());
        Object.DestroyImmediate(src); Object.DestroyImmediate(dst);
        return outPath + " " + pw + "x" + ph;
    }

    /// <summary>Lật ngang ảnh (Figma dùng rotate 180 + scaleY -1).</summary>
    public static void FlipX(string path)
    {
        var src = new Texture2D(2, 2);
        src.LoadImage(File.ReadAllBytes(path));
        var px = src.GetPixels();
        int w = src.width, h = src.height;
        var o = new Color[px.Length];
        for (int yy = 0; yy < h; yy++) for (int xx = 0; xx < w; xx++) o[yy * w + xx] = px[yy * w + (w - 1 - xx)];
        var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
        dst.SetPixels(o); dst.Apply();
        File.WriteAllBytes(path, dst.EncodeToPNG());
        Object.DestroyImmediate(src); Object.DestroyImmediate(dst);
    }

    /// <summary>Vẽ ô bo góc có gradient dọc + viền + bóng đáy (dùng cho ô nhân vật đang chọn).</summary>
    public static void RoundedSlot(string outPath, int size, int radius, int border, int shadow, Color top, Color bottom, Color borderCol, Color shadowCol, int scale = 2)
    {
        int S = size * scale, R = radius * scale, B = border * scale, SH = shadow * scale;
        int H = S + SH;
        var tex = new Texture2D(S, H, TextureFormat.RGBA32, false);
        var px = new Color[S * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < S; x++)
            {
                int fy = H - 1 - y; // từ trên xuống
                Color c = Color.clear;
                float dShadow = SdRound(x + .5f, fy + .5f - SH, S, S, R);
                if (dShadow <= 0) c = shadowCol;
                float d = SdRound(x + .5f, fy + .5f, S, S, R);
                if (d <= 0)
                {
                    float tt = Mathf.Clamp01(fy / (float)S);
                    c = d > -B ? borderCol : Color.Lerp(top, bottom, tt);
                }
                float aa = Mathf.Clamp01(-Mathf.Min(d, dShadow) + .5f);
                if (c.a > 0) c.a *= aa;
                px[y * S + x] = c;
            }
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(outPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static float SdRound(float x, float y, float w, float h, float r)
    {
        float cx = Mathf.Clamp(x, r, w - r), cy = Mathf.Clamp(y, r, h - r);
        if (x >= r && x <= w - r) return Mathf.Max(-y, y - h);
        if (y >= r && y <= h - r) return Mathf.Max(-x, x - w);
        return Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) - r;
    }

    public static void MakeSprites(string folder)
    {
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            if (imp.textureType == TextureImporterType.Sprite && imp.maxTextureSize == 4096) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.maxTextureSize = 4096;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }
}
