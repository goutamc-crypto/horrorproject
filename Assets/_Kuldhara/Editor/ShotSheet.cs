using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Six fixed viewpoints of the Prologue in one image (Captures/up/<name>.jpg) for before/after lighting checks, torch on.
public static class ShotSheet
{
    static readonly Vector4[] Views = { // x, z, yaw, pitch
        new Vector4(430, 203, 0, -2), new Vector4(430, 212.5f, 0, 0), new Vector4(420, 219, 200, 10),
        new Vector4(428, 236, 160, 3), new Vector4(430, 250, 0, -4), new Vector4(430, 280, -12, -3) };

    [MenuItem("Tools/Kuldhara/Prologue Shot Sheet")]
    public static void Take() => Take("sheet", Views, true);

    public static void Take(string name, Vector4[] views, bool torch)
    {
        var go = new GameObject("ShotSheet"); var c = go.AddComponent<Camera>(); c.CopyFrom(Camera.main); c.useOcclusionCulling = false;
        go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
        if (torch) EditorUtility.CopySerialized(Camera.main.GetComponentInChildren<TorchController>(true).GetComponentInChildren<Light>(true), go.AddComponent<Light>());
        int rows = (views.Length + 1) / 2;
        var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.DefaultHDR); var sheet = new Texture2D(1920, 540 * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < views.Length; i++)
        {
            var p = new Vector3(views[i].x, 0, views[i].y); var t = Terrain.activeTerrain;
            p.y = t.SampleHeight(p) + t.transform.position.y + 1.6f;
            c.transform.SetPositionAndRotation(p, Quaternion.Euler(views[i].w, views[i].z, 0));
            c.targetTexture = rt; c.Render();
            var ldr = RenderTexture.GetTemporary(960, 540, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(rt, ldr); RenderTexture.active = ldr;
            sheet.ReadPixels(new Rect(0, 0, 960, 540), i % 2 * 960, (rows - 1 - i / 2) * 540);
            RenderTexture.active = null; RenderTexture.ReleaseTemporary(ldr);
        }
        System.IO.Directory.CreateDirectory("Captures/up");
        System.IO.File.WriteAllBytes("Captures/up/" + name + ".jpg", sheet.EncodeToJPG(88));
        c.targetTexture = null; Object.DestroyImmediate(go); Object.DestroyImmediate(sheet); rt.Release();
    }
}
