using System.IO;
using UnityEditor;
using UnityEngine;

// Capturas de revision de la version final, desde el punto de inicio del jugador.
// Parametro "estado": con fichas y cierre visibles (fin del recorrido) o con todo oculto (inicio).
public static class MuseoCapturaFinal
{
    [MenuItem("Museo/Capturas finales")]
    public static void Capturar()
    {
        Directory.CreateDirectory("Capturas/Final");
        var cierre = GameObject.Find("Museo/Cierre");
        var fichas = new System.Collections.Generic.List<GameObject>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "Ficha") fichas.Add(t.gameObject);

        // inicio: sin fichas ni cierre
        foreach (var f in fichas) f.SetActive(false);
        if (cierre != null) cierre.SetActive(false);
        Vista("01_inicio", new Vector3(0, 1.6f, -0.6f), new Vector3(0, 1.45f, 2.5f), 1920, 1080, 80f);
        Vista("02_panel_recorrido", new Vector3(-0.6f, 1.55f, -0.6f), new Vector3(-2.2f, 1.45f, 0f), 1600, 1000, 60f);
        Vista("03_panel_bienvenida", new Vector3(0.6f, 1.55f, -0.6f), new Vector3(2.2f, 1.45f, 0f), 1600, 1000, 60f);
        Vista("04_buzon_glb", new Vector3(1.9f, 1.45f, 0.4f), new Vector3(3.3f, 0.85f, 2.6f), 1600, 1000, 60f);

        // fin: fichas y cierre visibles
        foreach (var f in fichas) f.SetActive(true);
        if (cierre != null) cierre.SetActive(true);
        Vista("05_fichas", new Vector3(0, 1.75f, -0.9f), new Vector3(0, 1.8f, 0.9f), 1920, 1080, 80f);
        Vista("06_ficha_timbre", new Vector3(-1.0f, 1.8f, -0.1f), new Vector3(-1.35f, 1.9f, 0.9f), 1600, 1000, 55f);
        Vista("07_cierre", new Vector3(0, 1.6f, -0.6f), new Vector3(0, 1.5f, 0.25f), 1600, 1000, 70f);

        foreach (var f in fichas) f.SetActive(true);
        if (cierre != null) cierre.SetActive(true);
        Debug.Log("[Museo] Capturas finales listas (" + fichas.Count + " fichas, cierre " + (cierre != null) + ")");
    }

    static void Vista(string nombre, Vector3 pos, Vector3 mira, int w, int h, float fov)
    {
        var go = new GameObject("CamaraCaptura");
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.02f;
        cam.fieldOfView = fov;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 };
        cam.targetTexture = rt;
        go.transform.position = pos;
        go.transform.LookAt(mira);
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes("Capturas/Final/" + nombre + ".png", tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(go);
    }
}
