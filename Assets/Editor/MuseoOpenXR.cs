using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

public static class MuseoOpenXR
{
    static AddRequest req;

    [MenuItem("Museo/1b Instalar OpenXR")]
    public static void Instalar()
    {
        req = Client.Add("com.unity.xr.openxr");
        Debug.Log("[Museo] Instalando com.unity.xr.openxr ...");
        EditorApplication.update += Revisar;
    }

    static void Revisar()
    {
        if (req == null || !req.IsCompleted) return;
        EditorApplication.update -= Revisar;
        if (req.Status == StatusCode.Success) Debug.Log("[Museo] OpenXR instalado: " + req.Result.version);
        else Debug.LogError("[Museo] Fallo OpenXR: " + req.Error.message);
    }
}
