using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Paso 3: construye la escena del museo y conecta la interaccion de los 3 objetos.
public static class MuseoPaso3
{
    const string RutaEscena = "Assets/Scenes/Museo.unity";
    const string RutaMateriales = "Assets/Museo/Materiales";

    [MenuItem("Museo/4 Construir escena del museo")]
    public static void Construir()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var camara = GameObject.Find("Main Camera");
        if (camara != null) Object.DestroyImmediate(camara);

        var luz = GameObject.Find("Directional Light");
        if (luz != null)
        {
            luz.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var l = luz.GetComponent<Light>();
            l.intensity = 1.2f;
            l.shadows = LightShadows.None; // Quest 2 es hardware movil
        }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);

        Carpeta("Assets", "Museo");
        Carpeta("Assets/Museo", "Materiales");
        Carpeta("Assets", "Scenes");

        var matPiso = Material("Piso", new Color(0.72f, 0.72f, 0.74f), 0f, 0.2f);
        var matPared = Material("Pared", new Color(0.93f, 0.9f, 0.84f), 0f, 0.1f);
        var matPedestal = Material("Pedestal", Color.white, 0f, 0.4f);
        var matOro = Material("Oro", new Color(1f, 0.78f, 0.25f), 1f, 0.8f);
        var matRojo = Material("Rojo", new Color(0.85f, 0.15f, 0.15f), 0f, 0.5f);
        var matAzul = Material("Azul", new Color(0.15f, 0.4f, 0.9f), 0f, 0.5f);

        var raiz = new GameObject("Museo");

        var piso = Primitiva(PrimitiveType.Plane, "Piso", raiz, new Vector3(0, 0, 0), new Vector3(1.2f, 1, 1.2f), matPiso);
        piso.isStatic = true;

        var paredes = new GameObject("Paredes"); paredes.transform.SetParent(raiz.transform);
        Primitiva(PrimitiveType.Cube, "Pared Norte", paredes, new Vector3(0, 1.5f, 6), new Vector3(12, 3, 0.2f), matPared);
        Primitiva(PrimitiveType.Cube, "Pared Sur", paredes, new Vector3(0, 1.5f, -6), new Vector3(12, 3, 0.2f), matPared);
        Primitiva(PrimitiveType.Cube, "Pared Este", paredes, new Vector3(6, 1.5f, 0), new Vector3(0.2f, 3, 12), matPared);
        Primitiva(PrimitiveType.Cube, "Pared Oeste", paredes, new Vector3(-6, 1.5f, 0), new Vector3(0.2f, 3, 12), matPared);

        var obras = new GameObject("Obras"); obras.transform.SetParent(raiz.transform);
        var datos = new (PrimitiveType tipo, string nombre, float x, float y, Vector3 escala, Material mat, float giro)[]
        {
            (PrimitiveType.Sphere, "Esfera Dorada", -2.5f, 1.2f, Vector3.one * 0.38f, matOro, 0f),
            (PrimitiveType.Cube, "Cubo Rojo", 0f, 1.17f, Vector3.one * 0.3f, matRojo, 45f),
            (PrimitiveType.Capsule, "Capsula Azul", 2.5f, 1.27f, Vector3.one * 0.25f, matAzul, 0f),
        };
        int conectados = 0;
        for (int i = 0; i < datos.Length; i++)
        {
            var d = datos[i];
            var estacion = new GameObject("Estacion " + (i + 1));
            estacion.transform.SetParent(obras.transform);
            Primitiva(PrimitiveType.Cylinder, "Pedestal", estacion, new Vector3(d.x, 0.5f, 2f), new Vector3(0.6f, 0.5f, 0.6f), matPedestal);
            var obj = Primitiva(d.tipo, d.nombre, estacion, new Vector3(d.x, d.y, 2f), d.escala, d.mat);
            obj.transform.rotation = Quaternion.Euler(0, d.giro, 0);
            if (ConectarInteraccion(obj)) conectados++;
        }

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
        Debug.Log("[Museo] Escena guardada en " + RutaEscena + " | objetos interactivos conectados: " + conectados + "/3");
    }

    static bool ConectarInteraccion(GameObject obj)
    {
        var script = obj.AddComponent<ObjetoInteractivo>();
        var col = obj.GetComponent<Collider>();

        var superficie = obj.AddComponent<ColliderSurface>();
        if (!Asignar(superficie, "_collider", col)) return false;

        var rayo = obj.AddComponent<RayInteractable>();
        if (!Asignar(rayo, "_surface", superficie)) return false;

        var envoltura = obj.AddComponent<InteractableUnityEventWrapper>();
        if (!Asignar(envoltura, "_interactableView", rayo)) return false;

        UnityEventTools.AddPersistentListener(envoltura.WhenSelect, script.Activar);
        EditorUtility.SetDirty(envoltura);
        return true;
    }

    static bool Asignar(Object componente, string campo, Object valor)
    {
        var so = new SerializedObject(componente);
        var prop = so.FindProperty(campo);
        if (prop == null)
        {
            string campos = "";
            var it = so.GetIterator();
            while (it.NextVisible(true)) campos += it.name + " ";
            Debug.LogError("[Museo] No existe " + campo + " en " + componente.GetType().Name + ". Campos: " + campos);
            return false;
        }
        prop.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    static GameObject Primitiva(PrimitiveType tipo, string nombre, GameObject padre, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(padre.transform);
        go.transform.position = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material Material(string nombre, Color color, float metal, float suave)
    {
        string ruta = RutaMateriales + "/" + nombre + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, ruta);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Metallic", metal);
        mat.SetFloat("_Smoothness", suave);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Carpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }

    [MenuItem("Museo/5 Colocar puntos de teletransporte y jugador")]
    public static void ColocarPuntos()
    {
        GameObject hotspot = null, rig = null;
        foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go.parent != null) continue;
            if (go.name.Contains("Teleport Hotspot") && hotspot == null) hotspot = go.gameObject;
            if (go.name.Contains("Camera Rig") && rig == null) rig = go.gameObject;
        }
        if (rig != null) { rig.transform.position = new Vector3(0, 0, -3.5f); rig.transform.rotation = Quaternion.identity; }
        if (hotspot == null) { Debug.LogError("[Museo] No encontre ningun Teleport Hotspot en la raiz"); return; }

        var puntos = new[] { new Vector3(-2.5f, 0, 0.9f), new Vector3(0, 0, 0.9f), new Vector3(2.5f, 0, 0.9f), new Vector3(0, 0, -3.5f) };
        hotspot.transform.position = puntos[0];
        hotspot.name = "Teleport Hotspot 1";
        for (int i = 1; i < puntos.Length; i++)
        {
            var copia = Object.Instantiate(hotspot, puntos[i], hotspot.transform.rotation);
            copia.name = "Teleport Hotspot " + (i + 1);
        }
        EditorSceneManager.MarkSceneDirty(hotspot.scene);
        EditorSceneManager.SaveScene(hotspot.scene);
        Debug.Log("[Museo] Jugador y 4 puntos de teletransporte colocados");
    }

    [MenuItem("Museo/6 Compilar APK")]
    public static void Compilar()
    {
        System.IO.Directory.CreateDirectory("Builds");
        var opciones = new BuildPlayerOptions
        {
            scenes = new[] { RutaEscena },
            locationPathName = "Builds/MiMuseoVR.apk",
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        var reporte = BuildPipeline.BuildPlayer(opciones);
        var r = reporte.summary;
        Debug.Log("[Museo] Build: " + r.result + " | " + r.totalErrors + " errores | " + (r.totalSize / (1024 * 1024)) + " MB | " + r.totalTime);
    }
}
