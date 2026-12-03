using System.IO;
using UnityEditor;
using UnityEngine;

// Toma capturas de la escena desde varios puntos de vista para revisarla sin visor.
public static class MuseoCaptura
{
    [MenuItem("Museo/Capturas de revision")]
    public static void Capturar()
    {
        Directory.CreateDirectory("Capturas");
        var vistas = new (string nombre, Vector3 pos, Vector3 mira)[]
        {
            ("1_entrada", new Vector3(0, 1.6f, -3.5f), new Vector3(0, 1.5f, 3f)),
            ("2_obra_centro", new Vector3(0, 1.6f, 0.9f), new Vector3(0, 1.15f, 2f)),
            ("3_cuadros_este", new Vector3(1.5f, 1.6f, 0f), new Vector3(6f, 1.6f, 0f)),
            ("4_cuadros_oeste", new Vector3(-1.5f, 1.6f, 0f), new Vector3(-6f, 1.6f, 0f)),
            ("5_titulo", new Vector3(0, 1.6f, 0.9f), new Vector3(0, 2.3f, 6f)),
            ("6_cartel", new Vector3(0, 1.6f, -3.5f), new Vector3(-1.9f, 1.45f, -2.2f)),
            ("7_obra_izq", new Vector3(-2.5f, 1.55f, 0.9f), new Vector3(-2.5f, 1.05f, 2f)),
        };
        var go = new GameObject("CamaraCaptura");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 80f;
        cam.nearClipPlane = 0.03f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var rt = new RenderTexture(1280, 960, 24) { antiAliasing = 4 };
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 960, TextureFormat.RGB24, false);
        foreach (var v in vistas)
        {
            go.transform.position = v.pos;
            go.transform.LookAt(v.mira);
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 960), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Capturas/" + v.nombre + ".png", tex.EncodeToJPG(85));
        }
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
        Debug.Log("[Museo] Capturas guardadas en Capturas/");
    }
}
