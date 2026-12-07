using UnityEditor;
using UnityEngine;
using UnityEngine.XR.OpenXR;

// Activa en OpenXR (Android) el subsistema de seguimiento de manos que exige el feature de Meta.
public static class MuseoFixXR
{
    [MenuItem("Museo/3c Activar Hand Tracking Subsystem")]
    public static void Activar()
    {
        var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        int n = 0;
        foreach (var f in openxr.GetFeatures())
        {
            string tipo = f.GetType().Name;
            if (tipo == "HandTracking" || tipo == "MetaHandTrackingAim")
            {
                f.enabled = true;
                EditorUtility.SetDirty(f);
                n++;
                Debug.Log("[Museo] Feature activada: " + tipo);
            }
        }
        EditorUtility.SetDirty(openxr);
        AssetDatabase.SaveAssets();
        Debug.Log("[Museo] Hand tracking subsystem: " + n + " features activadas");
    }
}
