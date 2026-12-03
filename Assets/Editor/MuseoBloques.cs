using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Agrega los Building Blocks de Meta por codigo (Teleport instala sus dependencias: Interactions Rig y Camera Rig).
public static class MuseoBloques
{
    const string Teleport = "Packages/com.meta.xr.sdk.interaction.ovr/Editor/Blocks/Teleport/Teleport.asset";

    [MenuItem("Museo/4b Agregar rig, manos y teletransporte")]
    public static async void Agregar()
    {
        if (SceneManager.GetActiveScene().path != "Assets/Scenes/Museo.unity")
            EditorSceneManager.OpenScene("Assets/Scenes/Museo.unity");
        await Instalar(Teleport);
        var escena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Museo] Raices de la escena: " + string.Join(", ", escena.GetRootGameObjects().Select(g => g.name)));
    }

    static async Task Instalar(string ruta)
    {
        var bloque = AssetDatabase.LoadMainAssetAtPath(ruta);
        if (bloque == null) { Debug.LogError("[Museo] No encontre el bloque " + ruta); return; }
        var metodo = bloque.GetType().GetMethod("AddToProject", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (metodo == null) { Debug.LogError("[Museo] Sin AddToProject en " + bloque.GetType()); return; }
        try
        {
            var tarea = metodo.Invoke(bloque, new object[] { null, null }) as Task;
            if (tarea != null) await tarea;
            Debug.Log("[Museo] Bloque instalado: " + bloque.name);
        }
        catch (Exception e) { Debug.LogError("[Museo] Fallo bloque " + bloque.name + ": " + e); }
    }
}
