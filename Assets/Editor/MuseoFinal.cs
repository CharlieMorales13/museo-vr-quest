using System.IO;
using System.Reflection;
using Oculus.Interaction;
using Oculus.Interaction.Surfaces;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Version final del Museo de Filatelia (inspirado en el MUFI, Oaxaca).
// Recorrido sin desplazamiento: las tres piezas quedan al alcance del rayo desde el punto de inicio.
// Cada pieza muestra su ficha al descubrirla, un panel lleva el progreso sin duplicados (HashSet),
// al completar las tres aparece el cierre con boton de reinicio, y hay sonido ambiente con silencio.
public static class MuseoFinal
{
    const string Escena = "Assets/Scenes/Museo.unity";
    const string Base = "Assets/Museo";
    const string Tex = Base + "/Texturas";
    const string Mat = Base + "/Materiales";
    const string Mallas = Base + "/Mallas";
    const string Audio = Base + "/Audio";
    const string Modelos = Base + "/Modelos";

    const string Autor = "Carlos Antonio Gomez Morales";

    static readonly Vector3 PosJugador = new Vector3(0f, 1.6f, -0.6f);
    static Mesh mCubo, mCilindro, mPlano, mQuad;

    static readonly Color Terracota = new Color(0.62f, 0.27f, 0.18f);
    static readonly Color Crema = new Color(0.93f, 0.88f, 0.76f);
    static readonly Color Papel = new Color(0.97f, 0.95f, 0.9f);
    static readonly Color Dorado = new Color(1f, 0.82f, 0.45f);

    static AddRequest solicitud;

    [MenuItem("Museo/1c Instalar glTFast (modelos .glb)")]
    public static void InstalarGltf()
    {
        solicitud = Client.Add("com.unity.cloud.gltfast");
        Debug.Log("[Museo] Instalando glTFast...");
        EditorApplication.update += RevisarGltf;
    }

    static void RevisarGltf()
    {
        if (solicitud == null || !solicitud.IsCompleted) return;
        EditorApplication.update -= RevisarGltf;
        if (solicitud.Status == StatusCode.Success) Debug.Log("[Museo] glTFast instalado: " + solicitud.Result.version);
        else Debug.LogError("[Museo] Fallo glTFast: " + solicitud.Error.message);
    }

    [MenuItem("Museo/10 Construir museo final")]
    public static void Construir()
    {
        if (TMP_Settings.defaultFontAsset == null) { Debug.LogError("[Museo] Falta importar TMP (paso 7)"); return; }
        if (SceneManager.GetActiveScene().path != Escena) EditorSceneManager.OpenScene(Escena);

        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name == "Museo" || go.name == "Directional Light" || go.name.StartsWith("Teleport Hotspot"))
                Object.DestroyImmediate(go);
            else if (go.name.Contains("Camera Rig"))
                go.transform.SetPositionAndRotation(new Vector3(PosJugador.x, 0f, PosJugador.z), Quaternion.identity);
        }

        foreach (var c in new[] { "Texturas", "Materiales", "Mallas", "Audio", "Modelos" })
            if (!AssetDatabase.IsValidFolder(Base + "/" + c)) AssetDatabase.CreateFolder(Base, c);

        PrepararMallas();

        // ---- texturas procedurales
        var tPiso = Textura("Piso", 1024, TexPiso);
        var tPared = Textura("Pared", 512, TexPared);
        var tMadera = Textura("Madera", 512, TexMadera);
        var tMarmol = Textura("Marmol", 512, TexMarmol);
        var tGreca = TexturaRect("Greca", 512, 128, TexGreca, false);
        var tTimbre = TexturaRect("Timbre", 400, 500, TexTimbre, true);
        var tSobre = TexturaRect("Sobre", 840, 520, TexSobre, true);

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
        var friso = Lit("FrisoGreca", Color.white, 0f, 0.2f, tGreca, new Vector2(19f, 1f));
        var sobreLit = Lit("SobreVuelo", Color.white, 0f, 0.15f, tSobre, Vector2.one);
        sobreLit.SetFloat("_Cull", 0f);
        sobreLit.doubleSidedGI = true;

        var botonMat = Lit("Boton", new Color(0.55f, 0.2f, 0.12f), 0f, 0.4f, null, null, new Color(0.2f, 0.07f, 0.04f));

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
        Estatico(Malla(mCubo, "Zoclo N", arq, new Vector3(0, 0.06f, 5.88f), new Vector3(11.8f, 0.12f, 0.04f), maderaOscura));
        Estatico(Malla(mCubo, "Zoclo S", arq, new Vector3(0, 0.06f, -5.88f), new Vector3(11.8f, 0.12f, 0.04f), maderaOscura));
        Estatico(Malla(mCubo, "Zoclo E", arq, new Vector3(5.88f, 0.06f, 0), new Vector3(0.04f, 0.12f, 11.8f), maderaOscura));
        Estatico(Malla(mCubo, "Zoclo O", arq, new Vector3(-5.88f, 0.06f, 0), new Vector3(0.04f, 0.12f, 11.8f), maderaOscura));
        // friso de grecas escalonadas en la parte alta de los muros
        Estatico(Malla(mCubo, "Friso S", arq, new Vector3(0, 2.72f, -5.89f), new Vector3(11.8f, 0.16f, 0.02f), friso));
        Estatico(Malla(mCubo, "Friso E", arq, new Vector3(5.89f, 2.72f, 0), new Vector3(0.02f, 0.16f, 11.8f), friso));
        Estatico(Malla(mCubo, "Friso O", arq, new Vector3(-5.89f, 2.72f, 0), new Vector3(0.02f, 0.16f, 11.8f), friso));
        foreach (float z in new[] { -3.5f, 0f, 3.5f })
            Estatico(Malla(mCubo, "Panel de luz", arq, new Vector3(0, 2.985f, z), new Vector3(2.4f, 0.03f, 0.9f), panelLuz));

        // ---- muro de titulo con creditos
        var titulo = Hijo(raiz, "Titulo");
        titulo.transform.position = new Vector3(0, 0, 5.885f);
        Texto("Titulo", titulo, new Vector3(0, 2.66f, 0), "MUSEO DE FILATELIA", 3.6f, new Color(1f, 0.82f, 0.45f), 10f, FontStyles.Bold, 8f);
        Estatico(Malla(mCubo, "Linea", titulo, new Vector3(0, 2.42f, 5.88f), new Vector3(4.2f, 0.012f, 0.01f), lineaOro));
        Texto("Subtitulo", titulo, new Vector3(0, 2.28f, 0), "Recorrido virtual inspirado en el Museo de la Filatelia de Oaxaca", 1.25f, new Color(1f, 0.9f, 0.75f), 10f, FontStyles.Normal, 1f);
        Texto("Autor", titulo, new Vector3(0, 2.04f, 0), Autor, 2.1f, Color.white, 9f, FontStyles.Normal, 4f);
        Texto("Materia", titulo, new Vector3(0, 1.8f, 0),
            "Realidad Virtual y Realidad Aumentada\nIngeniería en Tecnologías de la Información y Negocios Digitales\nUniversidad Anáhuac Oaxaca  ·  2026",
            0.95f, new Color(1f, 0.92f, 0.85f), 9f, FontStyles.Normal, 2f);

        // ---- hojas de timbres en los muros laterales
        var hojas = Hijo(raiz, "Hojas de timbres");
        Hoja(hojas, "Grecas de Mitla", 0, new Color(0.62f, 0.24f, 0.16f), new Color(0.12f, 0.3f, 0.42f), new Color(1f, 0.85f, 0.45f),
            new Vector3(5.885f, 1.65f, 2.2f), 90f, maderaOscura, oroMate);
        Hoja(hojas, "Sol de los Valles", 1, new Color(0.1f, 0.2f, 0.45f), new Color(0.5f, 0.12f, 0.3f), new Color(1f, 0.78f, 0.25f),
            new Vector3(5.885f, 1.65f, -2.2f), 90f, maderaOscura, oroMate);
        Hoja(hojas, "Hongos  ·  filatelia temática", 2, new Color(0.2f, 0.35f, 0.2f), new Color(0.35f, 0.25f, 0.15f), new Color(0.9f, 0.25f, 0.18f),
            new Vector3(-5.885f, 1.65f, 2.2f), -90f, maderaOscura, oroMate);
        Hoja(hojas, "Flora oaxaqueña", 3, new Color(0.08f, 0.4f, 0.42f), new Color(0.55f, 0.1f, 0.35f), new Color(1f, 0.9f, 0.6f),
            new Vector3(-5.885f, 1.65f, -2.2f), -90f, maderaOscura, oroMate);

        // ---- vitrinas
        Vitrina(raiz, 4.3f, 1, new Color(0.45f, 0.1f, 0.12f), new Color(0.1f, 0.3f, 0.35f), madera, oroMate);
        Vitrina(raiz, -4.3f, 0, new Color(0.2f, 0.2f, 0.45f), new Color(0.6f, 0.3f, 0.12f), madera, oroMate);

        // ---- escultura: correo en vuelo
        var vuelo = Hijo(raiz, "Correo en vuelo");
        vuelo.transform.position = new Vector3(0, 2.62f, 3.4f);
        for (int k = 0; k < 7; k++)
        {
            float a = k / 7f * Mathf.PI * 2f;
            var s = Malla(mCubo, "Sobre " + (k + 1), vuelo, Vector3.zero, new Vector3(0.3f, 0.185f, 0.004f), sobreLit);
            s.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.85f, Mathf.Sin(a * 2f) * 0.12f, Mathf.Sin(a) * 0.85f);
            s.transform.localRotation = Quaternion.Euler(Mathf.Sin(a * 3f) * 15f, -a * Mathf.Rad2Deg, 192f);
            s.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        var rot = vuelo.AddComponent<Rotador>();
        var sor = new SerializedObject(rot);
        sor.FindProperty("velocidad").vector3Value = new Vector3(0f, 10f, 0f);
        sor.ApplyModifiedPropertiesWithoutUndo();

        // ---- modelo .glb importado (buzon postal hecho para este proyecto)
        var buzonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Modelos + "/Buzon.glb");
        if (buzonPrefab != null)
        {
            var pos = new Vector3(3.3f, 0f, 2.6f);
            var buzon = (GameObject)PrefabUtility.InstantiatePrefab(buzonPrefab);
            buzon.name = "Buzon postal (glb)";
            buzon.transform.SetParent(raiz.transform);
            buzon.transform.SetPositionAndRotation(pos, MirandoAlJugador(pos) * Quaternion.Euler(0f, 180f, 0f));
            var etiqueta = new GameObject("Etiqueta buzon");
            etiqueta.transform.SetParent(raiz.transform);
            etiqueta.transform.SetPositionAndRotation(new Vector3(pos.x, 1.48f, pos.z), MirandoAlJugador(pos));
            Texto("Nombre", etiqueta, Vector3.zero, "Buzón postal", 0.6f, Dorado, 1.0f, FontStyles.Bold, 1f);
            Texto("Nota", etiqueta, new Vector3(0, -0.08f, 0), "Modelo .glb propio importado con glTFast", 0.28f, new Color(0.85f, 0.85f, 0.85f), 1.0f, FontStyles.Normal, 0f);
        }
        else Debug.LogWarning("[Museo] No encontre " + Modelos + "/Buzon.glb (instala glTFast con el paso 1c)");

        // ---- piezas interactivas
        var matParticula = Custom("Particula", "Museo/Particula");
        var campana = Campana();
        var obras = Hijo(raiz, "Obras");
        var piezas = new ObjetoInteractivo[3];
        piezas[0] = Estacion(obras, 1, -1.35f, CrearTimbre(tTimbre), new Color(1f, 0.7f, 0.3f), new Color(1f, 0.72f, 0.3f), 0.45f,
            "timbre", "Timbre monumental",
            "Un timbre a escala gigante. El dentado (la perforación de la orilla) servía para separarlos a mano de la hoja, y el valor facial indica cuánto costaba el envío.",
            marmol, oroMate, grafito, matParticula, campana);
        piezas[1] = Estacion(obras, 2, 0f, CrearSobre(tSobre), new Color(0.35f, 0.65f, 1f), new Color(0.5f, 0.8f, 1f), 0.4f,
            "carta", "Carta por avión",
            "Las franjas rojas y azules marcaban el correo aéreo. Homenaje a «Querido Doctorcito», las cartas de Frida Kahlo a su médico Leo Eloesser que resguarda el MUFI.",
            marmol, oroMate, grafito, matParticula, campana);
        piezas[2] = Estacion(obras, 3, 1.35f, CrearLupa(), new Color(0.3f, 0.95f, 0.8f), new Color(1f, 0.5f, 0.15f), 0.6f,
            "lupa", "Lupa de filatelista",
            "La herramienta básica del coleccionista: con ella se revisan el dentado, el papel, la impresión y los matasellos para saber si un timbre es auténtico.",
            marmol, oroMate, grafito, matParticula, campana);

        // ---- recorrido: progreso, cierre, reinicio y sonido
        var recorrido = new GameObject("Recorrido");
        recorrido.transform.SetParent(raiz.transform);
        var gestor = recorrido.AddComponent<GestorRecorrido>();
        recorrido.AddComponent<SeleccionControles>();
        var ambiente = recorrido.AddComponent<AudioSource>();
        ambiente.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "/Ambiente.wav");
        ambiente.loop = true;
        ambiente.playOnAwake = true;
        ambiente.spatialBlend = 0f;
        ambiente.volume = 0.35f;
        var efectos = recorrido.AddComponent<AudioSource>();
        efectos.playOnAwake = false;
        efectos.spatialBlend = 0f;

        var control = PanelControl(raiz, grafito, oroMate, botonMat, gestor, out var textoProgreso, out var textoLista, out var etiquetaSonido);
        var cierre = PanelCierre(raiz, grafito, oroMate, botonMat, gestor, matParticula, out var confeti);
        PanelInfo(raiz, grafito, oroMate);

        var sg = new SerializedObject(gestor);
        var arr = sg.FindProperty("piezas");
        arr.arraySize = piezas.Length;
        for (int i = 0; i < piezas.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = piezas[i];
        sg.FindProperty("textoProgreso").objectReferenceValue = textoProgreso;
        sg.FindProperty("textoLista").objectReferenceValue = textoLista;
        sg.FindProperty("panelCierre").objectReferenceValue = cierre;
        sg.FindProperty("etiquetaSonido").objectReferenceValue = etiquetaSonido;
        sg.FindProperty("celebracion").objectReferenceValue = confeti;
        sg.FindProperty("ambiente").objectReferenceValue = ambiente;
        sg.FindProperty("efectos").objectReferenceValue = efectos;
        sg.FindProperty("sonidoCierre").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "/Cierre.wav");
        sg.FindProperty("sonidoClic").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + "/Clic.wav");
        sg.ApplyModifiedPropertiesWithoutUndo();

        Iluminacion(raiz);
        Polvo(raiz, matParticula);

        var escena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        int ok = 0; foreach (var p in piezas) if (p != null) ok++;
        Debug.Log("[Museo] Museo final construido | piezas: " + ok + "/3 | buzon glb: " + (buzonPrefab != null));
    }

    static Quaternion MirandoAlJugador(Vector3 pos)
    {
        var d = new Vector3(pos.x - PosJugador.x, 0f, pos.z - PosJugador.z);
        return Quaternion.LookRotation(d.sqrMagnitude < 0.0001f ? Vector3.forward : d.normalized);
    }

    static void ConectarRayo(GameObject go, Collider col, UnityAction alSeleccionar, UnityAction alResaltar, UnityAction alQuitar)
    {
        var superficie = go.AddComponent<ColliderSurface>();
        Asignar(superficie, "_collider", col);
        var rayo = go.AddComponent<RayInteractable>();
        Asignar(rayo, "_surface", superficie);
        var eventos = go.AddComponent<InteractableUnityEventWrapper>();
        Asignar(eventos, "_interactableView", rayo);
        UnityEventTools.AddPersistentListener(eventos.WhenSelect, alSeleccionar);
        if (alResaltar != null) UnityEventTools.AddPersistentListener(eventos.WhenHover, alResaltar);
        if (alQuitar != null) UnityEventTools.AddPersistentListener(eventos.WhenUnhover, alQuitar);
        EditorUtility.SetDirty(eventos);
    }

    static TextMeshPro Boton(GameObject padre, string nombre, Vector3 posLocal, float ancho, string texto, Material mat, UnityAction accion)
    {
        var root = new GameObject("Boton " + nombre);
        root.transform.SetParent(padre.transform, false);
        root.transform.localPosition = posLocal;
        var col = root.AddComponent<BoxCollider>();
        col.size = new Vector3(ancho, 0.11f, 0.05f);
        var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
        cuerpo.name = "Cuerpo";
        cuerpo.transform.SetParent(root.transform, false);
        cuerpo.transform.localScale = new Vector3(ancho, 0.1f, 0.035f);
        cuerpo.GetComponent<Renderer>().sharedMaterial = mat;
        var etiqueta = Texto("Etiqueta", root, new Vector3(0, 0, -0.02f), texto, 0.3f, Color.white, ancho - 0.02f, FontStyles.Bold, 0f);
        var boton = root.AddComponent<BotonVR>();
        var so = new SerializedObject(boton);
        so.FindProperty("cuerpo").objectReferenceValue = cuerpo.GetComponent<Renderer>();
        so.ApplyModifiedPropertiesWithoutUndo();
        var evento = (UnityEvent)typeof(BotonVR).GetField("alPulsar", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(boton);
        UnityEventTools.AddPersistentListener(evento, accion);
        EditorUtility.SetDirty(boton);
        ConectarRayo(root, col, boton.Pulsar, boton.Resaltar, boton.QuitarResalte);
        return etiqueta;
    }

    static GameObject Tablero(string nombre, GameObject padre, Vector3 pos, float ancho, float alto, Material tabla, Material marco, bool conPoste)
    {
        var root = Hijo(padre, nombre);
        root.transform.SetPositionAndRotation(pos, MirandoAlJugador(pos));
        float yc = 1.45f;
        if (conPoste) LocalEstatico(root, mCubo, "Poste", new Vector3(0, (yc - alto / 2f) / 2f, 0.03f), new Vector3(0.06f, yc - alto / 2f, 0.06f), marco);
        var t = Malla(mCubo, "Tabla", root, Vector3.zero, new Vector3(ancho, alto, 0.03f), tabla);
        t.transform.localPosition = new Vector3(0, yc, 0);
        t.transform.localRotation = Quaternion.identity;
        var f = Malla(mCubo, "Filo", root, Vector3.zero, new Vector3(ancho + 0.02f, 0.02f, 0.035f), marco);
        f.transform.localPosition = new Vector3(0, yc + alto / 2f + 0.01f, 0);
        f.transform.localRotation = Quaternion.identity;
        if (conPoste) { Estatico(t); Estatico(f); }
        return root;
    }

    static GameObject PanelControl(GameObject raiz, Material tabla, Material marco, Material botonMat, GestorRecorrido gestor,
        out TextMeshPro progreso, out TextMeshPro lista, out TextMeshPro etiquetaSonido)
    {
        var p = Tablero("Panel de recorrido", raiz, new Vector3(-2.2f, 0f, 0f), 1.0f, 0.95f, tabla, marco, true);
        Texto("Titulo", p, new Vector3(0, 1.8f, -0.02f), "Tu recorrido", 0.5f, Dorado, 0.9f, FontStyles.Bold, 1f);
        progreso = Texto("Progreso", p, new Vector3(0, 1.66f, -0.02f), "Piezas descubiertas: 0 / 3", 0.36f, Color.white, 0.9f, FontStyles.Bold, 0f);
        lista = Texto("Lista", p, new Vector3(0.02f, 1.47f, -0.02f), "", 0.3f, Color.white, 0.8f, FontStyles.Normal, 0f);
        lista.alignment = TextAlignmentOptions.TopLeft;
        lista.rectTransform.sizeDelta = new Vector2(0.8f, 0.24f);
        lista.transform.localPosition = new Vector3(0.02f, 1.46f, -0.02f);
        Texto("Ayuda", p, new Vector3(0, 1.27f, -0.02f), "Apunta a cada pieza y pellizca (mano) o presiona el gatillo (control).", 0.2f, new Color(0.62f, 0.85f, 1f), 0.9f, FontStyles.Normal, 0f);
        Boton(p, "Reiniciar", new Vector3(-0.25f, 1.08f, -0.035f), 0.38f, "Reiniciar", botonMat, gestor.Reiniciar);
        etiquetaSonido = Boton(p, "Sonido", new Vector3(0.22f, 1.08f, -0.035f), 0.44f, "Sonido: encendido", botonMat, gestor.AlternarSonido);
        return p;
    }

    static GameObject PanelCierre(GameObject raiz, Material tabla, Material marco, Material botonMat, GestorRecorrido gestor, Material matParticula, out ParticleSystem confeti)
    {
        var p = Tablero("Cierre", raiz, new Vector3(0f, 0f, 0.25f), 1.2f, 0.62f, tabla, marco, false);
        Texto("Titulo", p, new Vector3(0, 1.66f, -0.02f), "¡Recorrido completo!", 0.6f, Dorado, 1.1f, FontStyles.Bold, 1f);
        Texto("Mensaje", p, new Vector3(0, 1.48f, -0.02f),
            "Descubriste las 3 piezas del Museo de Filatelia.\nGracias por tu visita.", 0.32f, Color.white, 1.1f, FontStyles.Normal, 0f);
        Boton(p, "Volver a empezar", new Vector3(0, 1.29f, -0.035f), 0.5f, "Volver a empezar", botonMat, gestor.Reiniciar);

        var go = new GameObject("Confeti");
        go.transform.SetParent(p.transform, false);
        go.transform.localPosition = new Vector3(0, 1.85f, 0);
        confeti = go.AddComponent<ParticleSystem>();
        confeti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = confeti.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.75f, 0.3f), 0f), new GradientColorKey(new Color(0.3f, 0.7f, 1f), 0.5f), new GradientColorKey(new Color(1f, 0.3f, 0.35f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = 0.45f;
        main.maxParticles = 160;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = confeti.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 140) });
        var sh = confeti.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 35f;
        sh.radius = 0.2f;
        sh.rotation = new Vector3(-90f, 0f, 0f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = matParticula;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return p;
    }

    static void PanelInfo(GameObject raiz, Material tabla, Material marco)
    {
        var p = Tablero("Panel de bienvenida", raiz, new Vector3(2.2f, 0f, 0f), 1.0f, 0.95f, tabla, marco, true);
        Texto("Titulo", p, new Vector3(0, 1.8f, -0.02f), "Bienvenido", 0.5f, Dorado, 0.9f, FontStyles.Bold, 1f);
        var c = Texto("Cuerpo", p, new Vector3(0, 1.4f, -0.02f),
            "<b>¿Qué es la filatelia?</b> El coleccionismo y estudio de timbres postales, sobres y documentos de correo.\n\n" +
            "<b>Cómo se recorre:</b> desde aquí alcanzas las tres piezas. Apunta a una y pellizca o presiona el gatillo para ver su ficha.\n\n" +
            "<b>Sobre el MUFI:</b> el Museo de la Filatelia de Oaxaca abrió en 1998 con la colección que donó Alfredo Harp Helú.\n\n" +
            "<size=85%><color=#bdbdbd>Homenaje virtual hecho como proyecto escolar, no es un recorrido oficial del museo.</color></size>",
            0.3f, new Color(0.93f, 0.93f, 0.93f), 0.9f, FontStyles.Normal, 0f);
        c.alignment = TextAlignmentOptions.TopLeft;
        c.enableAutoSizing = true;
        c.fontSizeMin = 0.16f;
        c.fontSizeMax = 0.3f;
        c.rectTransform.sizeDelta = new Vector2(0.9f, 0.68f);
        c.transform.localPosition = new Vector3(0, 1.38f, -0.02f);
    }

    static ObjetoInteractivo Estacion(GameObject padre, int n, float x, GameObject obra, Color colorAnillo, Color colorActivo, float mezcla,
        string id, string nombre, string textoFicha, Material marmol, Material oro, Material grafito, Material matParticula, AudioClip campana)
    {
        var est = Hijo(padre, "Estacion " + n);
        const float z = 0.9f, y = 1.33f;
        Estatico(Malla(mCilindro, "Base", est, new Vector3(x, 0.03f, z), new Vector3(0.72f, 0.03f, 0.72f), grafito));
        Estatico(Malla(mCilindro, "Pedestal", est, new Vector3(x, 0.5f, z), new Vector3(0.55f, 0.47f, 0.55f), marmol));
        Estatico(Malla(mCilindro, "Remate", est, new Vector3(x, 0.985f, z), new Vector3(0.66f, 0.015f, 0.66f), oro));

        // etiqueta en el frente del pedestal
        var etq = new GameObject("Etiqueta");
        etq.transform.SetParent(est.transform);
        var dir = MirandoAlJugador(new Vector3(x, 0, z));
        etq.transform.SetPositionAndRotation(new Vector3(x, 0.72f, z) + dir * new Vector3(0, 0, -0.29f), dir);
        Texto("Numero", etq, Vector3.zero, "Pieza " + n, 0.42f, new Color(0.25f, 0.2f, 0.18f), 0.5f, FontStyles.Bold, 2f);

        var anillo = Malla(mQuad, "Anillo de energia", est, new Vector3(x, 1.004f, z), Vector3.one * 0.64f, null);
        anillo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var matAnillo = Custom("Anillo " + n, "Museo/AnilloEnergia");
        matAnillo.SetColor("_Color", colorAnillo);
        matAnillo.SetFloat("_Intensidad", 1.2f);
        anillo.GetComponent<Renderer>().sharedMaterial = matAnillo;
        anillo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // ficha: aparece arriba de la pieza la primera vez que se descubre
        var ficha = new GameObject("Ficha");
        ficha.transform.SetParent(est.transform);
        ficha.transform.SetPositionAndRotation(new Vector3(x, 1.98f, z), dir);
        var tabla = Malla(mCubo, "Tabla", ficha, Vector3.zero, new Vector3(0.66f, 0.44f, 0.012f), grafito);
        tabla.transform.localPosition = Vector3.zero;
        tabla.transform.localRotation = Quaternion.identity;
        var filo = Malla(mCubo, "Filo", ficha, Vector3.zero, new Vector3(0.68f, 0.012f, 0.016f), oro);
        filo.transform.localPosition = new Vector3(0, 0.226f, 0);
        filo.transform.localRotation = Quaternion.identity;
        Texto("Titulo", ficha, new Vector3(0, 0.15f, -0.008f), nombre, 0.38f, Dorado, 0.6f, FontStyles.Bold, 0f);
        var cuerpo = Texto("Texto", ficha, new Vector3(0, -0.04f, -0.008f), textoFicha, 0.24f, new Color(0.93f, 0.93f, 0.93f), 0.6f, FontStyles.Normal, 0f);
        cuerpo.enableAutoSizing = true;
        cuerpo.fontSizeMin = 0.14f;
        cuerpo.fontSizeMax = 0.24f;
        cuerpo.rectTransform.sizeDelta = new Vector2(0.6f, 0.28f);

        obra.transform.SetParent(est.transform);
        obra.transform.SetPositionAndRotation(new Vector3(x, y, z), dir);

        var audio = obra.AddComponent<AudioSource>();
        audio.clip = campana;
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.minDistance = 1f;
        audio.maxDistance = 12f;
        audio.volume = 0.7f;

        var chispas = Chispas(est, new Vector3(x, y, z), colorActivo, matParticula);

        var script = obra.AddComponent<ObjetoInteractivo>();
        var so = new SerializedObject(script);
        so.FindProperty("id").stringValue = id;
        so.FindProperty("nombre").stringValue = nombre;
        so.FindProperty("ficha").objectReferenceValue = ficha;
        so.FindProperty("sonido").objectReferenceValue = audio;
        so.FindProperty("chispas").objectReferenceValue = chispas;
        so.FindProperty("anillo").objectReferenceValue = anillo.GetComponent<Renderer>();
        so.FindProperty("colorActivo").colorValue = colorActivo;
        so.FindProperty("mezclaColor").floatValue = mezcla;
        so.FindProperty("escalaMaxima").floatValue = 1.2f;
        so.ApplyModifiedPropertiesWithoutUndo();

        ConectarRayo(obra, obra.GetComponent<Collider>(), script.Activar, script.Resaltar, script.QuitarResalte);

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
        return script;
    }

    static GameObject Raiz(string nombre, float ancho, float alto, float fondo, Vector3 centro)
    {
        var go = new GameObject(nombre);
        var col = go.AddComponent<BoxCollider>();
        col.size = new Vector3(ancho, alto, fondo);
        col.center = centro;
        return go;
    }

    static GameObject Pieza(PrimitiveType tipo, string nombre, GameObject padre, Vector3 pos, Vector3 escala, Quaternion rot, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = nombre;
        go.transform.SetParent(padre.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = escala;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static GameObject CrearTimbre(Texture2D tex)
    {
        var root = Raiz("Timbre monumental", 0.3f, 0.375f, 0.03f, Vector3.zero);
        var m = Obra("Obra Timbre", Color.white, new Color(1f, 0.8f, 0.45f), 3f, 0.3f, 32f, 0f, 0f);
        m.SetTexture("_MainTex", tex);
        Pieza(PrimitiveType.Cube, "Papel", root, Vector3.zero, new Vector3(0.3f, 0.375f, 0.006f), Quaternion.Euler(0f, 0f, 180f), m);
        var z = -0.0035f;
        Texto("Oaxaca", root, new Vector3(0, 0.122f, z), "OAXACA", 0.42f, Color.white, 0.26f, FontStyles.Bold, 6f);
        Texto("Valor", root, new Vector3(-0.08f, 0.07f, z), "$5", 0.5f, new Color(1f, 0.85f, 0.4f), 0.12f, FontStyles.Bold, 0f);
        Texto("Correos", root, new Vector3(0, -0.168f, z), "CORREOS  ·  MÉXICO", 0.13f, new Color(0.35f, 0.2f, 0.15f), 0.28f, FontStyles.Bold, 4f);
        return root;
    }

    static GameObject CrearSobre(Texture2D tex)
    {
        var root = Raiz("Carta por avion", 0.42f, 0.26f, 0.03f, Vector3.zero);
        var m = Obra("Obra Sobre", Color.white, new Color(0.6f, 0.8f, 1f), 3f, 0.25f, 24f, 0f, 0f);
        m.SetTexture("_MainTex", tex);
        Pieza(PrimitiveType.Cube, "Papel", root, Vector3.zero, new Vector3(0.42f, 0.26f, 0.005f), Quaternion.Euler(0f, 0f, 180f), m);
        var z = -0.003f;
        Texto("Por avion", root, new Vector3(-0.142f, 0.088f, z), "POR AVIÓN", 0.15f, Color.white, 0.1f, FontStyles.Bold, 2f);
        var dir = Texto("Destinatario", root, new Vector3(-0.015f, -0.05f, z), "Dr. Leo Eloesser\nSan Francisco, California", 0.21f, new Color(0.12f, 0.15f, 0.4f), 0.24f, FontStyles.Normal, 0f);
        dir.alignment = TextAlignmentOptions.Left;
        return root;
    }

    static GameObject CrearLupa()
    {
        var root = Raiz("Lupa de filatelista", 0.26f, 0.42f, 0.04f, new Vector3(0, -0.07f, 0));
        var aro = Obra("Obra Lupa Aro", new Color(0.95f, 0.72f, 0.3f), new Color(1f, 0.6f, 0.25f), 2.5f, 1.4f, 128f, 0f, 0f);
        var vidrio = Obra("Obra Lupa Vidrio", new Color(0.55f, 0.72f, 0.82f), Color.white, 1.6f, 1.6f, 160f, 0f, 1f);
        var mango = Obra("Obra Lupa Mango", new Color(0.3f, 0.16f, 0.09f), new Color(1f, 0.6f, 0.3f), 3f, 0.6f, 48f, 0f, 0f);
        var toro = new GameObject("Aro");
        toro.transform.SetParent(root.transform, false);
        toro.transform.localScale = Vector3.one * 0.105f;
        toro.AddComponent<MeshFilter>().sharedMesh = Toro();
        var rt = toro.AddComponent<MeshRenderer>();
        rt.sharedMaterial = aro;
        rt.shadowCastingMode = ShadowCastingMode.Off;
        Pieza(PrimitiveType.Cylinder, "Lente", root, Vector3.zero, new Vector3(0.2f, 0.003f, 0.2f), Quaternion.Euler(90f, 0f, 0f), vidrio);
        Pieza(PrimitiveType.Cylinder, "Virola", root, new Vector3(0, -0.125f, 0), new Vector3(0.042f, 0.012f, 0.042f), Quaternion.identity, aro);
        Pieza(PrimitiveType.Cylinder, "Mango", root, new Vector3(0, -0.215f, 0), new Vector3(0.034f, 0.08f, 0.034f), Quaternion.identity, mango);
        return root;
    }

    static void Hoja(GameObject padre, string titulo, int motivo, Color a, Color b, Color c, Vector3 pos, float rotY, Material marco, Material oro)
    {
        var cuadro = Hijo(padre, "Hoja " + titulo);
        cuadro.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rotY, 0f));
        const float w = 1.7f, h = 1.15f, g = 0.07f;
        var lienzo = new GameObject("Hoja");
        lienzo.transform.SetParent(cuadro.transform, false);
        lienzo.transform.localPosition = new Vector3(0, 0, -0.012f);
        lienzo.transform.localScale = new Vector3(w, h, 1f);
        lienzo.AddComponent<MeshFilter>().sharedMesh = mQuad;
        var m = MatHoja("Hoja " + titulo, motivo, a, b, c, 5f, 3f);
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
        LocalEstatico(cuadro, mCubo, "Placa", new Vector3(0, -h / 2 - 0.25f, -0.008f), new Vector3(0.9f, 0.2f, 0.012f), oro);
        Texto("Titulo", cuadro, new Vector3(0, -h / 2 - 0.215f, -0.016f), titulo, 0.45f, new Color(0.12f, 0.08f, 0.05f), 0.86f, FontStyles.Bold, 0f);
        Texto("Tecnica", cuadro, new Vector3(0, -h / 2 - 0.29f, -0.016f), "Hoja de timbres procedural (HLSL) con fluorescencia UV", 0.22f, new Color(0.18f, 0.12f, 0.08f), 0.86f, FontStyles.Normal, 0f);
    }

    static void Vitrina(GameObject raiz, float x, int motivo, Color a, Color b, Material madera, Material oro)
    {
        var v = Hijo(raiz, "Vitrina " + (x > 0 ? "este" : "oeste"));
        Estatico(Malla(mCubo, "Mueble", v, new Vector3(x, 0.4f, 0), new Vector3(0.55f, 0.8f, 1.7f), madera));
        var incl = Quaternion.Euler(0f, 0f, x > 0 ? 18f : -18f);
        var tapa = Malla(mCubo, "Tapa", v, new Vector3(x, 0.84f, 0), new Vector3(0.62f, 0.04f, 1.8f), oro);
        tapa.transform.rotation = incl;
        Estatico(tapa);
        var hoja = Malla(mQuad, "Hoja", v, Vector3.zero, new Vector3(1.6f, 0.5f, 1f), MatHoja("Vitrina " + (x > 0 ? "este" : "oeste"), motivo, a, b, new Color(1f, 0.85f, 0.45f), 6f, 2f));
        hoja.transform.rotation = incl * Quaternion.Euler(90f, 90f, 0f);
        hoja.transform.position = new Vector3(x, 0.863f, 0) + incl * Vector3.zero;
        hoja.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static Material MatHoja(string nombre, int motivo, Color a, Color b, Color c, float columnas, float filas)
    {
        var m = Custom(nombre, "Museo/HojaSellos");
        m.SetColor("_ColorA", a);
        m.SetColor("_ColorB", b);
        m.SetColor("_ColorC", c);
        m.SetFloat("_Motivo", motivo);
        m.SetFloat("_Columnas", columnas);
        m.SetFloat("_Filas", filas);
        return m;
    }

    static Mesh Toro()
    {
        string ruta = Mallas + "/Toro.asset";
        var existente = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (existente != null) return existente;
        const int segs = 56, lados = 14;
        const float R = 1f, r = 0.12f;
        var v = new Vector3[(segs + 1) * (lados + 1)];
        var n = new Vector3[v.Length];
        var tri = new int[segs * lados * 6];
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs * Mathf.PI * 2f;
            var dir = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f);
            for (int j = 0; j <= lados; j++)
            {
                float a = j / (float)lados * Mathf.PI * 2f;
                var nn = dir * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a);
                int k = i * (lados + 1) + j;
                v[k] = dir * R + nn * r;
                n[k] = nn;
            }
        }
        int w = 0;
        for (int i = 0; i < segs; i++)
            for (int j = 0; j < lados; j++)
            {
                int a = i * (lados + 1) + j, b = a + lados + 1;
                tri[w++] = a; tri[w++] = b; tri[w++] = a + 1;
                tri[w++] = b; tri[w++] = b + 1; tri[w++] = a + 1;
            }
        var m = new Mesh { name = "Toro" };
        m.vertices = v; m.normals = n; m.triangles = tri;
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // ---------------------------------------------------------------- texturas filatelicas

    static Texture2D TexturaRect(string nombre, int ancho, int alto, System.Func<float, float, Color> f, bool recortar)
    {
        string ruta = Tex + "/" + nombre + ".png";
        var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        var px = new Color[ancho * alto];
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++)
                px[y * ancho + x] = f(x / (float)ancho, y / (float)alto);
        tex.SetPixels(px);
        tex.Apply();
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.wrapMode = recortar ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        imp.alphaIsTransparency = recortar;
        imp.anisoLevel = 4;
        imp.mipmapEnabled = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static float Escalon(float u)
    {
        float k = Mathf.Floor(u * 8f) % 8f;
        return (k < 4f ? k + 1f : 8f - k) / 4f;
    }

    static Color TexGreca(float u, float v)
    {
        if (v < 0.07f || v > 0.93f) return new Color(0.22f, 0.12f, 0.08f);
        if (v < 0.12f || v > 0.88f) return Crema;
        float yy = (v - 0.12f) / 0.76f;
        bool abajo = yy < Escalon(u) * 0.62f;
        bool arriba = (1f - yy) < Escalon(u + 0.5f) * 0.32f;
        return (abajo || arriba) ? Terracota : Crema;
    }

    // Timbre en coordenadas fisicas: ancho 0.8, alto 1.0
    static Color TexTimbre(float u, float v)
    {
        float X = u * 0.8f, Y = v;
        const float borde = 0.025f, r = 0.022f, paso = 0.0625f;
        if (X < borde || Y < borde || X > 0.8f - borde || Y > 1f - borde) return new Color(0, 0, 0, 0);
        float dx = Mathf.Min(X - borde, 0.8f - borde - X);
        float dy = Mathf.Min(Y - borde, 1f - borde - Y);
        float cy = Mathf.Abs(Mathf.Repeat(Y - borde, paso) - paso / 2f);
        float cx = Mathf.Abs(Mathf.Repeat(X - borde, paso) - paso / 2f);
        if (new Vector2(dx, cy).magnitude < r || new Vector2(cx, dy).magnitude < r) return new Color(0, 0, 0, 0);

        const float m = 0.075f;
        if (X < m || Y < m || X > 0.8f - m || Y > 1f - m) return Papel;
        float a = (X - m) / (0.8f - 2 * m), b = (Y - m) / (1f - 2 * m);
        float fr = Mathf.Min(Mathf.Min(a, 1 - a), Mathf.Min(b, 1 - b));
        if (fr < 0.012f) return Papel;

        var cielo = Color.Lerp(new Color(0.95f, 0.55f, 0.3f), new Color(0.08f, 0.28f, 0.38f), Mathf.SmoothStep(0.15f, 0.95f, b));
        var col = cielo;
        if (new Vector2(a - 0.7f, b - 0.6f).magnitude < 0.12f) col = new Color(1f, 0.82f, 0.35f);
        // piramide escalonada
        for (int s = 0; s < 4; s++)
        {
            float y0 = 0.2f + s * 0.075f, half = 0.36f - s * 0.075f;
            if (b >= y0 && b < y0 + 0.075f && Mathf.Abs(a - 0.42f) < half)
                col = (b - y0 < 0.012f) ? new Color(0.45f, 0.17f, 0.1f) : Terracota;
        }
        if (b >= 0.5f && b < 0.58f && Mathf.Abs(a - 0.42f) < 0.07f) col = new Color(0.5f, 0.2f, 0.12f);
        // banda de greca al pie
        if (b < 0.2f)
        {
            float yy = b / 0.2f;
            col = yy < Escalon(a * 2f) * 0.8f ? new Color(0.25f, 0.12f, 0.08f) : Crema;
        }
        return col;
    }

    // Sobre en coordenadas fisicas: ancho 1.615, alto 1.0
    static Color TexSobre(float u, float v)
    {
        float X = u * 1.615f, Y = v;
        var col = new Color(0.96f, 0.93f, 0.85f) * (0.97f + 0.03f * Mathf.PerlinNoise(X * 30f, Y * 30f));
        col.a = 1f;
        float d = Mathf.Min(Mathf.Min(X, 1.615f - X), Mathf.Min(Y, 1f - Y));
        if (d < 0.045f)
        {
            float s = Mathf.Repeat((X + Y) * 9f, 1f);
            if (s < 0.3f) return new Color(0.78f, 0.14f, 0.14f);
            if (s < 0.5f) return col;
            if (s < 0.8f) return new Color(0.15f, 0.25f, 0.62f);
            return col;
        }
        // etiqueta "por avion"
        if (X > 0.1f && X < 0.42f && Y > 0.79f && Y < 0.9f) return new Color(0.15f, 0.25f, 0.62f);
        // timbre en la esquina
        if (X > 1.3f && X < 1.52f && Y > 0.6f && Y < 0.9f)
        {
            var t = TexTimbre((X - 1.3f) / 0.22f, (Y - 0.6f) / 0.3f);
            if (t.a > 0.5f) col = t;
        }
        // matasellos: dos anillos y lineas onduladas
        var tinta = new Color(0.18f, 0.2f, 0.32f);
        float rr = new Vector2(X - 1.24f, Y - 0.7f).magnitude;
        bool sello = Mathf.Abs(rr - 0.11f) < 0.006f || Mathf.Abs(rr - 0.082f) < 0.005f;
        for (int k = 0; k < 3; k++)
        {
            float yl = 0.64f + k * 0.04f;
            if (X > 0.8f && X < 1.12f && Mathf.Abs(Y - (yl + 0.012f * Mathf.Sin(X * 40f))) < 0.004f) sello = true;
        }
        if (sello) col = Color.Lerp(col, tinta, 0.75f);
        col.a = 1f;
        return col;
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
