using UnityEngine;
using UnityEditor;

/// <summary>Chụp popup trong scene Home ra ảnh (dùng để so với Figma). Không thay đổi scene.</summary>
public static class PopupSnapshot
{
    public static string Render(string popupName, string outPath, int w = 1825, int h = 838, string activateChild = null)
    {
        var layer = GameObject.Find("PopupLayer");
        var popup = layer.transform.Find(popupName).gameObject;
        var cam = Camera.main;
        var states = new System.Collections.Generic.Dictionary<GameObject, bool>();
        foreach (Transform c in layer.transform) { states[c.gameObject] = c.gameObject.activeSelf; c.gameObject.SetActive(c.gameObject == popup); }
        var cg = popup.GetComponent<CanvasGroup>(); float oa = cg ? cg.alpha : 1; if (cg) cg.alpha = 1;
        var content = popup.transform.Find("Content"); Vector3 os = content ? content.localScale : Vector3.one; if (content) content.localScale = Vector3.one;
        var hud = GameObject.Find("HomeHUD"); Canvas hc = hud ? hud.GetComponent<Canvas>() : null;
        RenderMode hm = hc ? hc.renderMode : RenderMode.ScreenSpaceOverlay; Camera hcam = hc ? hc.worldCamera : null;
        if (hc && hm == RenderMode.ScreenSpaceOverlay) { hc.renderMode = RenderMode.ScreenSpaceCamera; hc.worldCamera = cam; hc.planeDistance = 8; }
        var lc = layer.GetComponent<Canvas>(); var lm = lc.renderMode; var lcam = lc.worldCamera;
        if (lm == RenderMode.ScreenSpaceOverlay) { lc.renderMode = RenderMode.ScreenSpaceCamera; lc.worldCamera = cam; lc.planeDistance = 5; }
        var rt = new RenderTexture(w, h, 24); var oldT = cam.targetTexture; cam.targetTexture = rt;
        Canvas.ForceUpdateCanvases(); cam.Render();
        RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
        cam.targetTexture = oldT; rt.Release();
        if (hc) { hc.renderMode = hm; hc.worldCamera = hcam; }
        lc.renderMode = lm; lc.worldCamera = lcam;
        if (content) content.localScale = os; if (cg) cg.alpha = oa;
        foreach (var kv in states) kv.Key.SetActive(kv.Value);
        var bytes = tex.EncodeToJPG(80);
        System.IO.File.WriteAllBytes(outPath, bytes);
        return System.Convert.ToBase64String(bytes);
    }
}
