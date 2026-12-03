using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

// Paso 2: configuracion de Player, XR (OpenXR + Meta), manos y calidad para Quest.
public static class MuseoPaso2
{
    [MenuItem("Museo/3 Configurar proyecto para Quest")]
    public static void Configurar()
    {
        ConfigurarPlayer();
        ConfigurarXR();
        ConfigurarManos();
        ConfigurarCalidad();
        AssetDatabase.SaveAssets();
        Debug.Log("[Museo] Configuracion terminada");
    }

    static void ConfigurarPlayer()
    {
        PlayerSettings.companyName = "CarlosGomez";
        PlayerSettings.productName = "MiMuseoVR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.carlosgomez.mimuseovr");
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        Debug.Log("[Museo] Player listo: " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
    }

    static void ConfigurarXR()
    {
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget porTarget);
        if (porTarget == null)
        {
            porTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            if (!AssetDatabase.IsValidFolder("Assets/XR")) AssetDatabase.CreateFolder("Assets", "XR");
            AssetDatabase.CreateAsset(porTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, porTarget, true);
        }

        foreach (var grupo in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
        {
            if (!porTarget.HasSettingsForBuildTarget(grupo)) porTarget.CreateDefaultSettingsForBuildTarget(grupo);
            if (!porTarget.HasManagerSettingsForBuildTarget(grupo)) porTarget.CreateDefaultManagerSettingsForBuildTarget(grupo);
            var general = porTarget.SettingsForBuildTarget(grupo);
            general.InitManagerOnStart = true;
            bool ok = XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", grupo);
            Debug.Log("[Museo] OpenXR asignado en " + grupo + ": " + ok);
            EditorUtility.SetDirty(general);

            foreach (var set in OpenXRFeatureSetManager.FeatureSetsForBuildTarget(grupo))
            {
                if (set.name.Contains("Meta")) set.isEnabled = true;
                Debug.Log("[Museo] FeatureSet " + grupo + ": " + set.name + " = " + set.isEnabled);
            }
            OpenXRFeatureSetManager.SetFeaturesFromEnabledFeatureSets(grupo);

            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(grupo);
            if (openxr == null) { Debug.LogWarning("[Museo] Sin OpenXRSettings para " + grupo); continue; }
            foreach (var f in openxr.GetFeatures())
            {
                string tipo = f.GetType().Name;
                bool activar = tipo == "OculusTouchControllerProfile" || tipo == "MetaQuestTouchPlusControllerProfile"
                    || tipo == "MetaQuestTouchProControllerProfile" || tipo == "HandInteractionProfile"
                    || (grupo == BuildTargetGroup.Android && tipo == "MetaQuestFeature");
                if (activar) { f.enabled = true; EditorUtility.SetDirty(f); }
                if (f.enabled) Debug.Log("[Museo] Feature activa " + grupo + ": " + tipo);
            }
            EditorUtility.SetDirty(openxr);
        }
    }

    static void ConfigurarManos()
    {
        var cfg = OVRProjectConfig.CachedProjectConfig;
        cfg.handTrackingSupport = OVRProjectConfig.HandTrackingSupport.ControllersAndHands;
        OVRProjectConfig.CommitProjectConfig(cfg);
        Debug.Log("[Museo] Hand tracking: " + cfg.handTrackingSupport);
    }

    static void ConfigurarCalidad()
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
        if (asset == null) { Debug.LogWarning("[Museo] No se encontro QualitySettings"); return; }
        var so = new SerializedObject(asset);
        var niveles = so.FindProperty("m_QualitySettings");
        int mobile = -1;
        for (int i = 0; i < niveles.arraySize; i++)
        {
            var nivel = niveles.GetArrayElementAtIndex(i);
            string nombre = nivel.FindPropertyRelative("name").stringValue;
            var excluidos = nivel.FindPropertyRelative("excludedTargetPlatforms");
            if (nombre == "Mobile") { mobile = i; continue; }
            bool ya = false;
            for (int j = 0; j < excluidos.arraySize; j++)
                if (excluidos.GetArrayElementAtIndex(j).stringValue == "Android") ya = true;
            if (!ya)
            {
                excluidos.InsertArrayElementAtIndex(excluidos.arraySize);
                excluidos.GetArrayElementAtIndex(excluidos.arraySize - 1).stringValue = "Android";
            }
            Debug.Log("[Museo] Calidad '" + nombre + "' excluida de Android");
        }
        if (mobile >= 0)
        {
            var porPlataforma = so.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < porPlataforma.arraySize; i++)
            {
                var par = porPlataforma.GetArrayElementAtIndex(i);
                if (par.FindPropertyRelative("first").stringValue == "Android")
                    par.FindPropertyRelative("second").intValue = mobile;
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log("[Museo] Calidad Android = Mobile (indice " + mobile + ")");
    }
}
