using System.IO;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

// Paso 1: instala el Meta XR SDK y cambia la plataforma a Android.
public static class MuseoPaso1
{
    static AddAndRemoveRequest request;

    [MenuItem("Museo/1 Instalar Meta XR SDK")]
    public static void InstalarPaquetes()
    {
        Debug.Log("[Museo] Instalando com.meta.xr.sdk.all ...");
        request = Client.AddAndRemove(new[] { "com.meta.xr.sdk.all" }, null);
        EditorApplication.update += Revisar;
    }

    static void Revisar()
    {
        if (!request.IsCompleted) return;
        EditorApplication.update -= Revisar;
        if (request.Status == StatusCode.Success)
            Debug.Log("[Museo] Paquetes instalados OK");
        else
            Debug.LogError("[Museo] Error instalando paquetes: " + request.Error.message);
    }

    [MenuItem("Museo/2 Cambiar a Android")]
    public static void CambiarAndroid()
    {
        bool ok = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
        Debug.Log("[Museo] Modulo Android instalado: " + ok);
        if (!ok) return;
        bool cambio = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        Debug.Log("[Museo] Cambio a Android: " + cambio);
    }

    [MenuItem("Museo/Estado")]
    public static void Estado()
    {
        Debug.Log("[Museo] Target: " + EditorUserBuildSettings.activeBuildTarget +
                  " | Android soportado: " + BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android));
    }
}
