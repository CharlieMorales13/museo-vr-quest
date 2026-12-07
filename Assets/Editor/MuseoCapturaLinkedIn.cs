using System.IO;
using UnityEditor;
using UnityEngine;

// Capturas en alta resolucion para redes (LinkedIn): horizontales 1920x1080 y verticales 1080x1350.
public static class MuseoCapturaLinkedIn
{
    [MenuItem("Museo/Capturas para LinkedIn")]
    public static void Capturar()
    {
        Directory.CreateDirectory("Capturas/LinkedIn");
        var vistas = new (string nombre, Vector3 pos, Vector3 mira, int w, int h, float fov)[]
        {
            ("01_sala", new Vector3(0, 1.6f, -3.6f), new Vector3(0, 1.75f, 3f), 1920, 1080, 78f),
            ("02_timbre", new Vector3(-2.5f, 1.5f, 1.22f), new Vector3(-2.5f, 1.3f, 2f), 1080, 1350, 55f),
            ("03_carta", new Vector3(0f, 1.47f, 1.28f), new Vector3(0f, 1.3f, 2f), 1080, 1350, 55f),
            ("04_lupa", new Vector3(2.5f, 1.5f, 1.25f), new Vector3(2.5f, 1.25f, 2f), 1080, 1350, 55f),
            ("05_hoja_timbres", new Vector3(4.55f, 1.62f, 1.55f), new Vector3(5.9f, 1.62f, 2.25f), 1920, 1080, 60f),
            ("06_vitrina", new Vector3(2.2f, 1.75f, -1.4f), new Vector3(5.6f, 1.25f, 0.4f), 1920, 1080, 70f),
            ("07_correo_en_vuelo", new Vector3(0.4f, 1.3f, -3.4f), new Vector3(0f, 2.4f, -1.7f), 1080, 1350, 70f),
            ("08_titulo", new Vector3(0f, 1.65f, 1.6f), new Vector3(0f, 2.2f, 6f), 1920, 1080, 62f),
            ("09_bienvenida", new Vector3(0.2f, 1.6f, -3.6f), new Vector3(-1.9f, 1.5f, -2.2f), 1080, 1350, 60f),
        };
        var go = new GameObject("CamaraCaptura");
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.02f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        foreach (var v in vistas)
        {
            var rt = new RenderTexture(v.w, v.h, 24) { antiAliasing = 8 };
            var tex = new Texture2D(v.w, v.h, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            cam.fieldOfView = v.fov;
            go.transform.position = v.pos;
            go.transform.LookAt(v.mira);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, v.w, v.h), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Capturas/LinkedIn/" + v.nombre + ".png", tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
        Object.DestroyImmediate(go);
        Debug.Log("[Museo] Capturas LinkedIn listas");
    }
}
