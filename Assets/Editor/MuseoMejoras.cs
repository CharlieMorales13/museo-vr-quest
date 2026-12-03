using System.IO;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Version mejorada del museo: texturas procedurales, shaders propios, textos con creditos,
// cuadros generativos, escultura suspendida, particulas, sonido e iluminacion lista para hornear.
public static class MuseoMejoras
{
    const string Escena = "Assets/Scenes/Museo.unity";
    const string Base = "Assets/Museo";
    const string Tex = Base + "/Texturas";
    const string Mat = Base + "/Materiales";
    const string Mallas = Base + "/Mallas";
    const string Audio = Base + "/Audio";

    const string Autor = "Carlos Antonio Gomez Morales";

    static readonly Vector3 PosJugador = new Vector3(0f, 1.6f, -3.5f);
    static Mesh mCubo, mCilindro, mPlano, mQuad;

    // ---------------------------------------------------------------- menus

    [MenuItem("Museo/7 Importar recursos de texto (TMP)")]
    public static void ImportarTMP()
    {
        TMP_PackageResourceImporter.ImportResources(true, false, false);
        Debug.Log("[Museo] Importando TMP Essential Resources...");
    }

    [MenuItem("Museo/8 Construir museo mejorado")]
    public static void Construir()
    {
        if (TMP_Settings.defaultFontAsset == null) { Debug.LogError("[Museo] Falta importar TMP (paso 7)"); return; }
        if (SceneManager.GetActiveScene().path != Escena) EditorSceneManager.OpenScene(Escena);

        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == "Museo" || go.name == "Directional Light") Object.DestroyImmediate(go);

        foreach (var c in new[] { "Texturas", "Materiales", "Mallas", "Audio" })
            if (!AssetDatabase.IsValidFolder(Base + "/" + c)) AssetDatabase.CreateFolder(Base, c);

        PrepararMallas();

        // ---- texturas procedurales
        var tPiso = Textura("Piso", 1024, TexPiso);
        var tPared = Textura("Pared", 512, TexPared);
        var tMadera = Textura("Madera", 512, TexMadera);
        var tMarmol = Textura("Marmol", 512, TexMarmol);

        // ---- materiales URP Lit
        var piso = Lit("Piso", new Color(0.78f, 0.76f, 0.73f), 0f, 0.62f, tPiso, new Vector2(6, 6));
        var pared = Lit("Pared", new Color(0.93f, 0.9f, 0.85f), 0f, 0.12f, tPared, new Vector2(3, 1));
        var acento = Lit("ParedAcento", new Color(0.6f, 0.24f, 0.16f), 0f, 0.15f, tPared, new Vector2(3, 1));
        var techo = Lit("Techo", new Color(0.88f, 0.88f, 0.9f), 0f, 0.05f);
        var madera = Lit("Madera", new Color(0.55f, 0.36f, 0.22f), 0f, 0.45f, tMadera, Vector2.one);
        var maderaOscura = Lit("MaderaOscura", new Color(0.22f, 0.14f, 0.09f), 0f, 0.4f, tMadera, Vector2.one);
        var marmol = Lit("Marmol", new Color(0.95f, 0.95f, 0.95f), 0f, 0.75f, tMarmol, Vector2.one);
        var oroMate = Lit("OroMate", new Color(0.8f, 0.62f, 0.3f), 1f, 0.55f);
        var grafito = Lit("Grafito", new Color(0.12f, 0.12f, 0.14f), 0.2f, 0.5f);
        var panelLuz = Lit("PanelLuz", Color.white, 0f, 0.2f, null, null, new Color(2.2f, 2.1f, 1.9f));
        var lineaOro = Lit("LineaOro", new Color(1f, 0.8f, 0.4f), 0f, 0.3f, null, null, new Color(1.2f, 0.85f, 0.35f));

        var raiz = new GameObject("Museo");
        raiz.AddComponent<ConfigQuest>();

        // ---- arquitectura (estatica, recibe luz horneada)
        var arq = Hijo(raiz, "Arquitectura");
        Estatico(Malla(mPlano, "Piso", arq, new Vector3(0, 0, 0), new Vector3(1.2f, 1, 1.2f), piso));
        Estatico(Malla(mCubo, "Techo", arq, new Vector3(0, 3.05f, 0), new Vector3(12, 0.1f, 12), techo));
        Estatico(Malla(mCubo, "Pared Norte", arq, new Vector3(0, 1.5f, 6), new Vector3(12, 3, 0.2f), acento));
        Estatico(Malla(mCubo, "Pared Sur", arq, new Vector3(0, 1.5f, -6), new Vector3(12, 3, 0.2f), pared));
        Estatico(Malla(mCubo, "Pared Este", arq, new Vector3(6, 1.5f, 0), new Vector3(0.2f, 3, 12), pared));
        Estatico(Malla(mCubo, "Pared Oeste", arq, new Vector3(-6, 1.5f, 0), new Vector3(0.2f, 3, 12), pared));
        // zoclos
        Estatico(Malla(mCubo, "Zoclo N", arq, new Vector3(0, 0.06f, 5.88f), new Vector3(11.8f, 0.12f, 0.04f), maderaOscura));
        Estatico(Malla(mCubo, "Zoclo S", arq, new Vector3(0, 0.06f, -5.88f), new Vector3(11.8f, 0.12f, 0.04f), maderaOscura));
        Estatico(Malla(mCubo, "Zoclo E", arq, new Vector3(5.88f, 0.06f, 0), new Vector3(0.04f, 0.12f, 11.8f), maderaOscura));
        Estatico(Malla(mCubo, "Zoclo O", arq, new Vector3(-5.88f, 0.06f, 0), new Vector3(0.04f, 0.12f, 11.8f), maderaOscura));
        // paneles de luz en el techo
        foreach (float z in new[] { -3.5f, 0f, 3.5f })
            Estatico(Malla(mCubo, "Panel de luz", arq, new Vector3(0, 2.985f, z), new Vector3(2.4f, 0.03f, 0.9f), panelLuz));
        // bancas
        foreach (float x in new[] { -4.3f, 4.3f })
        {
            var banca = Hijo(arq, "Banca");
            Estatico(Malla(mCubo, "Asiento", banca, new Vector3(x, 0.44f, 0), new Vector3(0.5f, 0.06f, 2.2f), madera));
            Estatico(Malla(mCubo, "Pata 1", banca, new Vector3(x, 0.21f, -0.9f), new Vector3(0.42f, 0.42f, 0.06f), grafito));
            Estatico(Malla(mCubo, "Pata 2", banca, new Vector3(x, 0.21f, 0.9f), new Vector3(0.42f, 0.42f, 0.06f), grafito));
        }

        // ---- muro de titulo con creditos
        var titulo = Hijo(raiz, "Titulo");
        titulo.transform.position = new Vector3(0, 0, 5.885f);
        Texto("Titulo", titulo, new Vector3(0, 2.62f, 0), "MUSEO VIRTUAL", 4.2f, new Color(1f, 0.82f, 0.45f), 9f, FontStyles.Bold, 14f);
        Estatico(Malla(mCubo, "Linea", titulo, new Vector3(0, 2.36f, 5.88f), new Vector3(3.6f, 0.012f, 0.01f), lineaOro));
        Texto("Autor", titulo, new Vector3(0, 2.16f, 0), Autor, 2.4f, Color.white, 9f, FontStyles.Normal, 4f);
        Texto("Materia", titulo, new Vector3(0, 1.88f, 0),
            "Realidad Virtual y Realidad Aumentada\nIngeniería en Tecnologías de la Información y Negocios Digitales\nUniversidad Anáhuac Oaxaca  ·  2026",
            1.05f, new Color(1f, 0.92f, 0.85f), 9f, FontStyles.Normal, 2f);

        // ---- cartel de bienvenida e instrucciones
        Cartel(raiz, grafito, oroMate);

        // ---- cuadros generativos
        var cuadros = Hijo(raiz, "Cuadros");
        Cuadro(cuadros, "Atardecer en Monte Alban", 0, new Color(0.2f, 0.04f, 0.15f), new Color(0.95f, 0.35f, 0.15f), new Color(1f, 0.85f, 0.35f),
            new Vector3(5.885f, 1.65f, 2.2f), 90f, maderaOscura, oroMate);
        Cuadro(cuadros, "Resonancia", 2, new Color(0.02f, 0.05f, 0.2f), new Color(0.1f, 0.5f, 0.9f), new Color(0.75f, 0.95f, 1f),
            new Vector3(5.885f, 1.65f, -2.2f), 90f, maderaOscura, oroMate, 1.1f);
        Cuadro(cuadros, "Talavera digital", 1, new Color(0.04f, 0.12f, 0.45f), new Color(0.95f, 0.95f, 0.98f), new Color(1f, 0.78f, 0.2f),
            new Vector3(-5.885f, 1.65f, 2.2f), -90f, maderaOscura, oroMate);
        Cuadro(cuadros, "Bioluminiscencia", 0, new Color(0.0f, 0.08f, 0.1f), new Color(0.05f, 0.7f, 0.55f), new Color(0.7f, 1f, 0.5f),
            new Vector3(-5.885f, 1.65f, -2.2f), -90f, maderaOscura, oroMate, 2.3f);

        // ---- escultura suspendida (nudo toroidal procedural)
        var escultura = Hijo(raiz, "Escultura suspendida");
        escultura.transform.position = new Vector3(0, 2.42f, -1.7f);
        var nudo = new GameObject("Nudo toroidal (2,3)");
        nudo.transform.SetParent(escultura.transform, false);
        nudo.AddComponent<MeshFilter>().sharedMesh = NudoToroidal();
        var matNudo = Obra("Nudo", new Color(0.08f, 0.08f, 0.1f), Color.white, 2.5f, 1.2f, 96f, 0f, 1f);
        nudo.AddComponent<MeshRenderer>().sharedMaterial = matNudo;
        nudo.transform.localScale = Vector3.one * 0.2f;
        nudo.AddComponent<Rotador>();

        // ---- obras interactivas
        var matParticula = Custom("Particula", "Museo/Particula");
        var campana = Campana();
        var obras = Hijo(raiz, "Obras");
        int ok = 0;
        ok += Estacion(obras, 1, PrimitiveType.Sphere, "Orbe Aureo", -2.5f, 1.3f, Vector3.one * 0.36f, 0f,
            Obra("Obra Orbe", new Color(1f, 0.74f, 0.26f), new Color(1f, 0.55f, 0.2f), 3.5f, 1.4f, 128f, 0f, 0f),
            new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.85f, 1f),
            "Obra 1  ·  Orbe Áureo", "Shader propio con brillo especular Blinn-Phong y borde Fresnel cálido.",
            marmol, oroMate, grafito, matParticula, campana) ? 1 : 0;
        ok += Estacion(obras, 2, PrimitiveType.Cube, "Cubo Carmesi", 0f, 1.25f, Vector3.one * 0.3f, 45f,
            Obra("Obra Cubo", new Color(0.8f, 0.08f, 0.12f), new Color(1f, 0.35f, 0.6f), 2.5f, 0.9f, 64f, 0f, 0f),
            new Color(1f, 0.25f, 0.45f), new Color(0.2f, 1f, 0.6f),
            "Obra 2  ·  Cubo Carmesí", "Borde Fresnel rosado y resplandor animado desde C#.",
            marmol, oroMate, grafito, matParticula, campana) ? 1 : 0;
        ok += Estacion(obras, 3, PrimitiveType.Capsule, "Capsula Holografica", 2.5f, 1.33f, Vector3.one * 0.24f, 0f,
            Obra("Obra Capsula", new Color(0.1f, 0.35f, 0.75f), new Color(0.3f, 0.95f, 1f), 1.8f, 0.7f, 48f, 1f, 0.3f),
            new Color(0.3f, 0.9f, 1f), new Color(1f, 0.5f, 0.15f),
            "Obra 3  ·  Cápsula Holográfica", "Líneas holográficas e iridiscencia calculadas en el fragment shader.",
            marmol, oroMate, grafito, matParticula, campana) ? 1 : 0;

        // ---- iluminacion y probes
        Iluminacion(raiz);
        Polvo(raiz, matParticula);

        var escena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("[Museo] Museo mejorado construido | obras conectadas: " + ok + "/3");
    }

    [MenuItem("Museo/9 Hornear iluminacion")]
    public static void Hornear()
    {
        if (SceneManager.GetActiveScene().path != Escena) EditorSceneManager.OpenScene(Escena);
        string ruta = Base + "/IluminacionMuseo.lighting";
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(ruta);
        if (ls == null) { ls = new LightingSettings { name = "IluminacionMuseo" }; AssetDatabase.CreateAsset(ls, ruta); }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.lightmapResolution = 18;
        ls.lightmapPadding = 3;
        ls.lightmapMaxSize = 1024;
        ls.directSampleCount = 32;
        ls.indirectSampleCount = 256;
        ls.environmentSampleCount = 128;
        ls.maxBounces = 3;
        ls.directionalityMode = LightmapsMode.NonDirectional;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapCompression = LightmapCompression.NormalQuality;
        ls.ao = true;
        ls.aoMaxDistance = 0.8f;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;

        Lightmapping.bakeCompleted -= AlTerminar;
        Lightmapping.bakeCompleted += AlTerminar;
        bool inicio = Lightmapping.BakeAsync();
        Debug.Log("[Museo] Horneado iniciado: " + inicio);
    }

    static void AlTerminar()
    {
        Lightmapping.bakeCompleted -= AlTerminar;
        var escena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[Museo] Horneado terminado | lightmaps: " + LightmapSettings.lightmaps.Length);
    }

    // ---------------------------------------------------------------- partes

    static bool Estacion(GameObject padre, int n, PrimitiveType tipo, string nombre, float x, float y, Vector3 escala, float giro,
        Material matObra, Color colorAnillo, Color colorActivo, string tituloCedula, string textoCedula,
        Material marmol, Material oro, Material grafito, Material matParticula, AudioClip campana)
    {
        var est = Hijo(padre, "Estacion " + n);
        const float z = 2f;
        Estatico(Malla(mCilindro, "Base", est, new Vector3(x, 0.03f, z), new Vector3(0.72f, 0.03f, 0.72f), grafito));
        Estatico(Malla(mCilindro, "Pedestal", est, new Vector3(x, 0.5f, z), new Vector3(0.55f, 0.47f, 0.55f), marmol));
        Estatico(Malla(mCilindro, "Remate", est, new Vector3(x, 0.985f, z), new Vector3(0.66f, 0.015f, 0.66f), oro));

        var anillo = Malla(mQuad, "Anillo de energia", est, new Vector3(x, 1.004f, z), Vector3.one * 0.64f, null);
        anillo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var matAnillo = Custom("Anillo " + n, "Museo/AnilloEnergia");
        matAnillo.SetColor("_Color", colorAnillo);
        matAnillo.SetFloat("_Intensidad", 1.2f);
        anillo.GetComponent<Renderer>().sharedMaterial = matAnillo;
        anillo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // cedula en atril
        var atril = Hijo(est, "Cedula");
        Estatico(Malla(mCubo, "Poste", atril, new Vector3(x, 0.45f, 1.45f), new Vector3(0.05f, 0.9f, 0.05f), grafito));
        var rot = Quaternion.Euler(45f, 0f, 0f);
        var tabla = Malla(mCubo, "Tabla", atril, new Vector3(x, 0.93f, 1.45f), new Vector3(0.46f, 0.28f, 0.015f), grafito);
        tabla.transform.rotation = rot;
        Estatico(tabla);
        var frente = new Vector3(x, 0.93f, 1.45f) + rot * new Vector3(0, 0, -0.009f);
        var t1 = Texto("Titulo", atril, Vector3.zero, tituloCedula, 0.36f, new Color(1f, 0.85f, 0.55f), 0.42f, FontStyles.Bold, 0f);
        t1.transform.SetPositionAndRotation(frente + rot * new Vector3(0, 0.075f, 0), rot);
        var t2 = Texto("Texto", atril, Vector3.zero, textoCedula + "\n<size=80%><color=#9fd8ff>Apunta con la mano o el control y selecciona.</color></size>",
            0.24f, new Color(0.92f, 0.92f, 0.92f), 0.42f, FontStyles.Normal, 0f);
        t2.transform.SetPositionAndRotation(frente + rot * new Vector3(0, -0.04f, 0), rot);

        // obra
        var obj = GameObject.CreatePrimitive(tipo);
        obj.name = nombre;
        obj.transform.SetParent(est.transform);
        obj.transform.position = new Vector3(x, y, z);
        obj.transform.rotation = Quaternion.Euler(0f, giro, 0f);
        obj.transform.localScale = escala;
        var rend = obj.GetComponent<Renderer>();
        rend.sharedMaterial = matObra;
        rend.shadowCastingMode = ShadowCastingMode.Off;

        var audio = obj.AddComponent<AudioSource>();
        audio.clip = campana;
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 1f;
        audio.maxDistance = 12f;
        audio.volume = 0.7f;

        var chispas = Chispas(est, new Vector3(x, y, z), colorActivo, matParticula);

        var script = obj.AddComponent<ObjetoInteractivo>();
        var so = new SerializedObject(script);
        so.FindProperty("sonido").objectReferenceValue = audio;
        so.FindProperty("chispas").objectReferenceValue = chispas;
        so.FindProperty("anillo").objectReferenceValue = anillo.GetComponent<Renderer>();
        so.FindProperty("colorActivo").colorValue = colorActivo;
        so.ApplyModifiedPropertiesWithoutUndo();

        var superficie = obj.AddComponent<ColliderSurface>();
        if (!Asignar(superficie, "_collider", obj.GetComponent<Collider>())) return false;
        var rayo = obj.AddComponent<RayInteractable>();
        if (!Asignar(rayo, "_surface", superficie)) return false;
        var eventos = obj.AddComponent<InteractableUnityEventWrapper>();
        if (!Asignar(eventos, "_interactableView", rayo)) return false;
        UnityEventTools.AddPersistentListener(eventos.WhenSelect, script.Activar);
        UnityEventTools.AddPersistentListener(eventos.WhenHover, script.Resaltar);
        UnityEventTools.AddPersistentListener(eventos.WhenUnhover, script.QuitarResalte);
        EditorUtility.SetDirty(eventos);

        // luz cenital horneada sobre la obra
        var spot = new GameObject("Luz cenital").AddComponent<Light>();
        spot.transform.SetParent(est.transform);
        spot.transform.SetPositionAndRotation(new Vector3(x, 2.95f, z), Quaternion.Euler(90f, 0f, 0f));
        spot.type = LightType.Spot;
        spot.spotAngle = 42f;
        spot.innerSpotAngle = 18f;
        spot.range = 4.5f;
        spot.intensity = 7f;
        spot.color = new Color(1f, 0.9f, 0.76f);
        spot.lightmapBakeType = LightmapBakeType.Baked;
        spot.shadows = LightShadows.Soft;
        return true;
    }

    static void Cartel(GameObject raiz, Material tabla, Material marco)
    {
        var cartel = Hijo(raiz, "Cartel de bienvenida");
        var pos = new Vector3(-1.9f, 0f, -2.2f);
        var dir = pos - new Vector3(PosJugador.x, 0, PosJugador.z);
        cartel.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir.normalized));
        LocalEstatico(cartel, mCubo, "Poste", new Vector3(0, 0.62f, 0.03f), new Vector3(0.06f, 1.24f, 0.06f), marco);
        LocalEstatico(cartel, mCubo, "Tabla", new Vector3(0, 1.5f, 0), new Vector3(1.25f, 0.9f, 0.03f), tabla);
        LocalEstatico(cartel, mCubo, "Filo", new Vector3(0, 1.96f, 0), new Vector3(1.27f, 0.02f, 0.035f), marco);
        var t = Texto("Bienvenida", cartel, new Vector3(0, 1.8f, -0.02f), "Bienvenido", 0.75f, new Color(1f, 0.82f, 0.45f), 1.15f, FontStyles.Bold, 2f);
        t.transform.localRotation = Quaternion.identity;
        var cuerpo = Texto("Instrucciones", cartel, new Vector3(0, 1.43f, -0.02f),
            "<b>Con las manos</b>\nToca el costado del índice con el pulgar para mostrar el arco, apunta a un círculo y vuelve a tocar para teletransportarte.\nApunta a una obra y pellizca para activarla.\n\n<b>Con controles</b>\nJoystick hacia adelante para teletransportarte y gatillo para activar las obras.",
            0.46f, new Color(0.93f, 0.93f, 0.93f), 1.1f, FontStyles.Normal, 0f);
        cuerpo.alignment = TextAlignmentOptions.TopLeft;
        cuerpo.rectTransform.sizeDelta = new Vector2(1.1f, 0.68f);
        cuerpo.transform.localPosition = new Vector3(0, 1.33f, -0.02f);
        cuerpo.transform.localRotation = Quaternion.identity;
    }

    static void Cuadro(GameObject padre, string titulo, int modo, Color a, Color b, Color c, Vector3 pos, float rotY, Material marco, Material oro, float fase = 0f)
    {
        var cuadro = Hijo(padre, "Cuadro " + titulo);
        cuadro.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
        const float w = 1.7f, h = 1.15f, g = 0.07f;
        var lienzo = new GameObject("Lienzo");
        lienzo.transform.SetParent(cuadro.transform, false);
        lienzo.transform.localPosition = new Vector3(0, 0, -0.012f);
        lienzo.transform.localScale = new Vector3(w, h, 1f);
        lienzo.AddComponent<MeshFilter>().sharedMesh = mQuad;
        var m = Custom("Arte " + titulo, "Museo/ArteGenerativo");
        m.SetColor("_ColorA", a); m.SetColor("_ColorB", b); m.SetColor("_ColorC", c);
        m.SetFloat("_Modo", modo); m.SetFloat("_Velocidad", 0.5f); m.SetFloat("_Fase", fase);
        var r = lienzo.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;

        var luzCuadro = new GameObject("Luz de galeria").AddComponent<Light>();
        luzCuadro.transform.SetParent(cuadro.transform, false);
        luzCuadro.transform.localPosition = new Vector3(0, 1.25f, -0.9f);
        luzCuadro.transform.LookAt(cuadro.transform.position);
        luzCuadro.type = LightType.Spot;
        luzCuadro.spotAngle = 62f;
        luzCuadro.innerSpotAngle = 30f;
        luzCuadro.range = 3.5f;
        luzCuadro.intensity = 4f;
        luzCuadro.color = new Color(1f, 0.92f, 0.8f);
        luzCuadro.lightmapBakeType = LightmapBakeType.Baked;
        luzCuadro.shadows = LightShadows.Soft;

        LocalEstatico(cuadro, mCubo, "Marco sup", new Vector3(0, h / 2 + g / 2, -0.02f), new Vector3(w + 2 * g, g, 0.05f), marco);
        LocalEstatico(cuadro, mCubo, "Marco inf", new Vector3(0, -h / 2 - g / 2, -0.02f), new Vector3(w + 2 * g, g, 0.05f), marco);
        LocalEstatico(cuadro, mCubo, "Marco izq", new Vector3(-w / 2 - g / 2, 0, -0.02f), new Vector3(g, h, 0.05f), marco);
        LocalEstatico(cuadro, mCubo, "Marco der", new Vector3(w / 2 + g / 2, 0, -0.02f), new Vector3(g, h, 0.05f), marco);
        LocalEstatico(cuadro, mCubo, "Placa", new Vector3(0, -h / 2 - 0.25f, -0.008f), new Vector3(0.82f, 0.2f, 0.012f), oro);
        Texto("Titulo", cuadro, new Vector3(0, -h / 2 - 0.215f, -0.016f), titulo, 0.5f, new Color(0.12f, 0.08f, 0.05f), 0.8f, FontStyles.Bold, 0f);
        Texto("Tecnica", cuadro, new Vector3(0, -h / 2 - 0.29f, -0.016f), "Shader procedural HLSL en tiempo real", 0.27f, new Color(0.18f, 0.12f, 0.08f), 0.8f, FontStyles.Normal, 0f);
    }

    static void Iluminacion(GameObject raiz)
    {
        var luces = Hijo(raiz, "Iluminacion");

        var sol = new GameObject("Luz principal (tiempo real)").AddComponent<Light>();
        sol.transform.SetParent(luces.transform);
        sol.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
        sol.type = LightType.Directional;
        sol.intensity = 0.35f;
        sol.color = new Color(1f, 0.95f, 0.88f);
        sol.shadows = LightShadows.None;
        sol.lightmapBakeType = LightmapBakeType.Realtime;

        foreach (float z in new[] { -3.5f, 0f, 3.5f })
        {
            var area = new GameObject("Luz de panel").AddComponent<Light>();
            area.transform.SetParent(luces.transform);
            area.transform.SetPositionAndRotation(new Vector3(0, 2.95f, z), Quaternion.Euler(90f, 0f, 0f));
            area.type = LightType.Rectangle;
            area.areaSize = new Vector2(2.4f, 0.9f);
            area.intensity = 2.4f;
            area.color = new Color(1f, 0.96f, 0.9f);
            area.lightmapBakeType = LightmapBakeType.Baked;
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.21f, 0.22f);
        RenderSettings.fog = false;

        var probe = new GameObject("Reflejos").AddComponent<ReflectionProbe>();
        probe.transform.SetParent(luces.transform);
        probe.transform.position = new Vector3(0, 1.5f, 0);
        probe.mode = ReflectionProbeMode.Baked;
        probe.size = new Vector3(11.8f, 3f, 11.8f);
        probe.boxProjection = true;
        probe.resolution = 128;

        var grupo = new GameObject("Light Probes").AddComponent<LightProbeGroup>();
        grupo.transform.SetParent(luces.transform);
        var puntos = new System.Collections.Generic.List<Vector3>();
        for (float x = -5f; x <= 5.01f; x += 2.5f)
            for (float zz = -5f; zz <= 5.01f; zz += 2.5f)
                foreach (float y in new[] { 0.3f, 1.3f, 2.6f })
                    puntos.Add(new Vector3(x, y, zz));
        foreach (float x in new[] { -2.5f, 0f, 2.5f })
            foreach (float y in new[] { 1.15f, 1.5f })
                puntos.Add(new Vector3(x, y, 2f));
        grupo.probePositions = puntos.ToArray();
    }

    static void Polvo(GameObject raiz, Material mat)
    {
        var go = new GameObject("Polvo ambiental");
        go.transform.SetParent(raiz.transform);
        go.transform.position = new Vector3(0, 1.5f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.startLifetime = 10f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.01f, 0.05f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.022f);
        main.startColor = new Color(1f, 0.92f, 0.75f, 0.35f);
        main.maxParticles = 90;
        var em = ps.emission;
        em.rateOverTime = 9f;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(11f, 2.6f, 11f);
        sh.randomDirectionAmount = 1f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static ParticleSystem Chispas(GameObject padre, Vector3 pos, Color color, Material mat)
    {
        var go = new GameObject("Chispas");
        go.transform.SetParent(padre.transform);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.6f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.gravityModifier = 0.35f;
        main.maxParticles = 80;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 55) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.12f;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return ps;
    }

    // ---------------------------------------------------------------- utilidades

    static GameObject Hijo(GameObject padre, string nombre)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre.transform, false);
        return go;
    }

    static GameObject Malla(Mesh malla, string nombre, GameObject padre, Vector3 pos, Vector3 escala, Material mat)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre.transform);
        go.transform.position = pos;
        go.transform.localScale = escala;
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        var r = go.AddComponent<MeshRenderer>();
        if (mat != null) r.sharedMaterial = mat;
        return go;
    }

    static void LocalEstatico(GameObject padre, Mesh malla, string nombre, Vector3 posLocal, Vector3 escala, Material mat)
    {
        var go = Malla(malla, nombre, padre, Vector3.zero, escala, mat);
        go.transform.localPosition = posLocal;
        go.transform.localRotation = Quaternion.identity;
        Estatico(go);
    }

    static GameObject Estatico(GameObject go)
    {
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic
            | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static TextMeshPro Texto(string nombre, GameObject padre, Vector3 posLocal, string texto, float tam, Color color, float ancho, FontStyles estilo, float espaciado)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre.transform, false);
        go.transform.localPosition = posLocal;
        var t = go.AddComponent<TextMeshPro>();
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.fontStyle = estilo;
        t.characterSpacing = espaciado;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.rectTransform.sizeDelta = new Vector2(ancho, tam * 0.5f);
        return t;
    }

    static bool Asignar(Object componente, string campo, Object valor)
    {
        var so = new SerializedObject(componente);
        var prop = so.FindProperty(campo);
        if (prop == null) { Debug.LogError("[Museo] No existe " + campo + " en " + componente.GetType().Name); return false; }
        prop.objectReferenceValue = valor;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    // ---------------------------------------------------------------- materiales

    static Material Cargar(string nombre, string shader)
    {
        string ruta = Mat + "/" + nombre + ".mat";
        var sh = Shader.Find(shader);
        if (sh == null) Debug.LogError("[Museo] No encontre el shader " + shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, ruta); }
        else m.shader = sh;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Custom(string nombre, string shader) => Cargar(nombre, shader);

    static Material Lit(string nombre, Color color, float metal, float suave, Texture2D tex = null, Vector2? tiling = null, Color? emision = null)
    {
        var m = Cargar(nombre, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", suave);
        m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
        if (emision.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        return m;
    }

    static Material Obra(string nombre, Color baseCol, Color borde, float potencia, float spec, float dureza, float scan, float iri)
    {
        var m = Cargar(nombre, "Museo/ObraInteractiva");
        m.SetColor("_BaseColor", baseCol);
        m.SetColor("_RimColor", borde);
        m.SetFloat("_RimPower", potencia);
        m.SetFloat("_Specular", spec);
        m.SetFloat("_Gloss", dureza);
        m.SetFloat("_Scan", scan);
        m.SetFloat("_Iridiscencia", iri);
        return m;
    }

    // ---------------------------------------------------------------- mallas

    static void PrepararMallas()
    {
        mCubo = MallaLM(PrimitiveType.Cube, "Cubo");
        mCilindro = MallaLM(PrimitiveType.Cylinder, "Cilindro");
        mPlano = MallaLM(PrimitiveType.Plane, "Plano");
        mQuad = MallaLM(PrimitiveType.Quad, "Quad");
    }

    // Copia la primitiva y le genera UVs de lightmap para que el horneado no tenga artefactos.
    static Mesh MallaLM(PrimitiveType tipo, string nombre)
    {
        string ruta = Mallas + "/" + nombre + "_LM.asset";
        var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (existente != null) return existente;
        var temp = GameObject.CreatePrimitive(tipo);
        var m = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
        Object.DestroyImmediate(temp);
        m.name = nombre + "_LM";
        Unwrapping.GenerateSecondaryUVSet(m);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    static Mesh NudoToroidal()
    {
        string ruta = Mallas + "/NudoToroidal.asset";
        var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (existente != null) return existente;
        const int p = 2, q = 3, segs = 260, lados = 18;
        const float R = 1f, r = 0.45f, tubo = 0.17f;
        var v = new Vector3[(segs + 1) * (lados + 1)];
        var nrm = new Vector3[v.Length];
        var uv = new Vector2[v.Length];
        var tri = new int[segs * lados * 6];
        System.Func<float, Vector3> C = t => new Vector3((R + r * Mathf.Cos(q * t)) * Mathf.Cos(p * t), (R + r * Mathf.Cos(q * t)) * Mathf.Sin(p * t), r * Mathf.Sin(q * t));
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs * Mathf.PI * 2f;
            Vector3 c = C(t);
            Vector3 T = (C(t + 0.001f) - C(t - 0.001f)).normalized;
            Vector3 nucleo = new Vector3(R * Mathf.Cos(p * t), R * Mathf.Sin(p * t), 0f);
            Vector3 N = (c - nucleo);
            N = (N - T * Vector3.Dot(N, T)).normalized;
            Vector3 B = Vector3.Cross(T, N);
            for (int j = 0; j <= lados; j++)
            {
                float a = j / (float)lados * Mathf.PI * 2f;
                Vector3 n = N * Mathf.Cos(a) + B * Mathf.Sin(a);
                int k = i * (lados + 1) + j;
                v[k] = c + n * tubo;
                nrm[k] = n;
                uv[k] = new Vector2(i / (float)segs, j / (float)lados);
            }
        }
        int w = 0;
        for (int i = 0; i < segs; i++)
            for (int j = 0; j < lados; j++)
            {
                int a = i * (lados + 1) + j, b = a + lados + 1;
                tri[w++] = a; tri[w++] = a + 1; tri[w++] = b;
                tri[w++] = b; tri[w++] = a + 1; tri[w++] = b + 1;
            }
        var m = new Mesh { name = "NudoToroidal" };
        m.vertices = v; m.normals = nrm; m.uv = uv; m.triangles = tri;
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // ---------------------------------------------------------------- texturas procedurales

    static Texture2D Textura(string nombre, int tam, System.Func<float, float, Color> f)
    {
        string ruta = Tex + "/" + nombre + ".png";
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        var px = new Color[tam * tam];
        for (int y = 0; y < tam; y++)
            for (int x = 0; x < tam; x++)
                px[y * tam + x] = f(x / (float)tam, y / (float)tam);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.anisoLevel = 4;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    // ruido de Perlin repetible (sin costuras) en el rango 0..1
    static float Ruido(float u, float v, float escala, float semilla)
    {
        float x = u * escala, y = v * escala, w = escala;
        float a = Mathf.PerlinNoise(x + semilla, y + semilla);
        float b = Mathf.PerlinNoise(x - w + semilla + 500f, y + semilla);
        float c = Mathf.PerlinNoise(x - w + semilla + 500f, y - w + semilla + 500f);
        float d = Mathf.PerlinNoise(x + semilla, y - w + semilla + 500f);
        return (a * (w - x) * (w - y) + b * x * (w - y) + c * x * y + d * (w - x) * y) / (w * w);
    }

    static float Fbm(float u, float v, float escala, float s) =>
        Ruido(u, v, escala, s) * 0.55f + Ruido(u, v, escala * 2f, s + 31f) * 0.3f + Ruido(u, v, escala * 4f, s + 77f) * 0.15f;

    static Color TexPiso(float u, float v)
    {
        // 2x2 losas por textura, juntas finas y variacion por losa
        float fu = (u * 2f) % 1f, fv = (v * 2f) % 1f;
        int id = (int)(u * 2f) + 2 * (int)(v * 2f);
        float junta = (fu < 0.006f || fu > 0.994f || fv < 0.006f || fv > 0.994f) ? 0.55f : 1f;
        float n = Fbm(u, v, 8f, 3f);
        float losa = 0.94f + 0.06f * Mathf.Sin(id * 12.9898f);
        float g = (0.82f + 0.25f * n) * losa * junta;
        return new Color(g, g * 0.99f, g * 0.97f, 1f);
    }

    static Color TexPared(float u, float v)
    {
        float g = 0.9f + 0.1f * Fbm(u, v, 12f, 9f);
        return new Color(g, g, g, 1f);
    }

    static Color TexMadera(float u, float v)
    {
        float n = Fbm(u, v, 4f, 15f);
        float veta = 0.5f + 0.5f * Mathf.Sin((u * 24f + n * 3f) * Mathf.PI * 2f);
        float g = Mathf.Lerp(0.72f, 1f, Mathf.Pow(veta, 3f)) * (0.9f + 0.1f * Ruido(u, v, 32f, 5f));
        return new Color(g, g * 0.93f, g * 0.86f, 1f);
    }

    static Color TexMarmol(float u, float v)
    {
        float n = Fbm(u, v, 5f, 21f);
        float vena = Mathf.Abs(Mathf.Sin(((u + v) * 3f + n * 2.2f) * Mathf.PI));
        float g = 0.82f + 0.18f * Mathf.Pow(vena, 0.35f);
        return new Color(g, g, g * 1.01f, 1f);
    }

    static AudioClip Campana()
    {
        string ruta = Audio + "/Campana.wav";
        if (!File.Exists(ruta))
        {
            const int sr = 44100;
            int n = (int)(sr * 1.6f);
            using (var bw = new BinaryWriter(File.Create(ruta)))
            {
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); bw.Write(36 + n * 2);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); bw.Write(16); bw.Write((short)1); bw.Write((short)1);
                bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data")); bw.Write(n * 2);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)sr;
                    float env = Mathf.Exp(-t * 3f) * Mathf.Min(1f, t * 300f);
                    float s = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.5f
                            + Mathf.Sin(2f * Mathf.PI * 1318.5f * t) * 0.28f
                            + Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.14f * Mathf.Exp(-t * 4f)
                            + Mathf.Sin(2f * Mathf.PI * 2637f * t) * 0.08f * Mathf.Exp(-t * 7f);
                    bw.Write((short)(Mathf.Clamp(s * env * 0.75f, -1f, 1f) * 32767f));
                }
            }
            AssetDatabase.ImportAsset(ruta);
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
    }
}
