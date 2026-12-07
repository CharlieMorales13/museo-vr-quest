using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Pieza interactiva del museo.
// En reposo flota y gira despacio. Al pasar el rayo encima se ilumina (hover).
// Al seleccionarla gira 360 grados, hace un pulso de escala, cambia de tono,
// suena una campana, suelta chispas y su anillo de energia se intensifica.
// La primera vez que se descubre, muestra su ficha y se registra en el GestorRecorrido.
// Funciona con piezas de una sola malla o compuestas por varias (por ejemplo la lupa).
public class ObjetoInteractivo : MonoBehaviour
{
    [Header("Ficha")]
    [SerializeField] private string id = "pieza";
    [SerializeField] private string nombre = "Pieza";
    [SerializeField] private GameObject ficha;

    public string Id => id;
    public string Nombre => nombre;

    [Header("Animacion")]
    [SerializeField] private float duracion = 0.9f;
    [SerializeField] private float escalaMaxima = 1.3f;
    [SerializeField] private float giroReposo = 18f;
    [SerializeField] private float flotacion = 0.03f;

    [Header("Apariencia")]
    [SerializeField] private Color colorActivo = new Color(1f, 0.46f, 0.14f);
    [SerializeField, Range(0f, 1f)] private float mezclaColor = 1f;

    [Header("Efectos")]
    [SerializeField] private AudioSource sonido;
    [SerializeField] private ParticleSystem chispas;
    [SerializeField] private Renderer anillo;

    private const string ShaderObra = "Museo/ObraInteractiva";
    private static readonly int IdColor = Shader.PropertyToID("_BaseColor");
    private static readonly int IdGlow = Shader.PropertyToID("_Glow");
    private static readonly int IdFlash = Shader.PropertyToID("_Flash");
    private static readonly int IdIntensidad = Shader.PropertyToID("_Intensidad");

    private readonly List<Material> materiales = new List<Material>();
    private readonly List<Color> coloresOriginales = new List<Color>();
    private Vector3 escalaOriginal;
    private Vector3 posicionOriginal;
    private Material materialAnillo;
    private float intensidadAnillo = 1f;
    private float resalte, resalteObjetivo, destello, fase;
    private bool encendido, animando;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
        posicionOriginal = transform.localPosition;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            // solo los materiales con el shader de obra (se ignoran textos y particulas)
            if (r.sharedMaterial == null || r.sharedMaterial.shader.name != ShaderObra) continue;
            var m = r.material;
            materiales.Add(m);
            coloresOriginales.Add(m.GetColor(IdColor));
        }
        if (anillo != null)
        {
            materialAnillo = anillo.material;
            intensidadAnillo = materialAnillo.GetFloat(IdIntensidad);
        }
        fase = Random.value * 6.28f;
        if (ficha != null) ficha.SetActive(false);
    }

    private void Update()
    {
        transform.Rotate(0f, giroReposo * Time.deltaTime, 0f, Space.World);
        transform.localPosition = posicionOriginal + Vector3.up * (Mathf.Sin(Time.time * 1.6f + fase) * flotacion);

        resalte = Mathf.MoveTowards(resalte, resalteObjetivo, Time.deltaTime * 4f);
        destello = Mathf.MoveTowards(destello, 0f, Time.deltaTime * 2.5f);

        foreach (var m in materiales)
        {
            m.SetFloat(IdGlow, resalte + (encendido ? 0.5f : 0f));
            m.SetFloat(IdFlash, destello);
        }
        if (materialAnillo != null)
        {
            float extra = 1f + resalte * 1.5f + (encendido ? 1.2f : 0f) + destello * 3f;
            materialAnillo.SetFloat(IdIntensidad, intensidadAnillo * extra);
        }
    }

    public void Resaltar() { resalteObjetivo = 1f; }
    public void QuitarResalte() { resalteObjetivo = 0f; }

    public void Activar()
    {
        if (animando) return;
        encendido = !encendido;
        for (int i = 0; i < materiales.Count; i++)
        {
            var objetivo = Color.Lerp(coloresOriginales[i], colorActivo, mezclaColor);
            materiales[i].SetColor(IdColor, encendido ? objetivo : coloresOriginales[i]);
        }
        destello = 0.8f;
        if (sonido != null)
        {
            sonido.pitch = encendido ? 1.12f : 0.89f;
            sonido.Play();
        }
        if (chispas != null) chispas.Play();
        if (ficha != null) ficha.SetActive(true);
        if (GestorRecorrido.Instancia != null) GestorRecorrido.Instancia.Registrar(this);
        StartCoroutine(Animar());
    }

    // Regresa la pieza a su estado inicial (la usa el boton de reinicio)
    public void Reiniciar()
    {
        StopAllCoroutines();
        animando = false;
        encendido = false;
        destello = 0f;
        transform.localScale = escalaOriginal;
        for (int i = 0; i < materiales.Count; i++) materiales[i].SetColor(IdColor, coloresOriginales[i]);
        if (ficha != null) ficha.SetActive(false);
    }

    private IEnumerator Animar()
    {
        animando = true;
        float t = 0f, giroPrevio = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracion);
            float suave = 1f - Mathf.Pow(1f - p, 3f);           // ease-out cubico
            float giro = 360f * suave;
            transform.Rotate(0f, giro - giroPrevio, 0f, Space.World);
            giroPrevio = giro;
            float pulso = Mathf.Sin(p * Mathf.PI);
            transform.localScale = escalaOriginal * Mathf.Lerp(1f, escalaMaxima, pulso);
            yield return null;
        }
        transform.localScale = escalaOriginal;
        animando = false;
    }
}
