using UnityEngine;

// Ajustes de rendimiento en el visor: 90 Hz si el Quest lo permite y foveated rendering dinamico.
public class ConfigQuest : MonoBehaviour
{
    [SerializeField] private float frecuenciaDeseada = 90f;

    private void Start()
    {
        try
        {
            foreach (var f in OVRPlugin.systemDisplayFrequenciesAvailable)
            {
                if (Mathf.Approximately(f, frecuenciaDeseada))
                {
                    OVRPlugin.systemDisplayFrequency = frecuenciaDeseada;
                    break;
                }
            }
            OVRManager.foveatedRenderingLevel = OVRManager.FoveatedRenderingLevel.Medium;
            OVRManager.useDynamicFoveatedRendering = true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[Museo] ConfigQuest: " + e.Message);
        }
    }
}
