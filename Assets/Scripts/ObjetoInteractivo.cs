using System.Collections;
using UnityEngine;

// Obra interactiva del museo.
// En reposo flota y gira despacio. Al pasar el rayo encima se ilumina (hover).
// Al seleccionarla gira 360 grados, hace un pulso de escala, cambia de color,
// suena una campana, suelta chispas y su anillo de energia se intensifica.
public class ObjetoInteractivo : MonoBehaviour
{
    [Header("Animacion")]
    [SerializeField] private float duracion = 0.9f;
    [SerializeField] private float escalaMaxima = 1.3f;
    [SerializeField] private float giroReposo = 18f;
    [SerializeField] private float flotacion = 0.03f;

    [Header("Apariencia")]
    [SerializeField] private Color colorActivo = new Color(1f, 0.46f, 0.14f);

    [Header("Efectos")]
    [SerializeField] private AudioSource sonido;
    [SerializeField] private ParticleSystem chispas;
    [SerializeField] private Renderer anillo;

    private static readonly int IdColor = Shader.PropertyToID("_BaseColor");
    private static readonly int IdGlow = Shader.PropertyToID("_Glow");
    private static readonly int IdFlash = Shader.PropertyToID("_Flash");
    private static readonly int IdIntensidad = Shader.PropertyToID("_Intensidad");

    private Vector3 escalaOriginal;
    private Vector3 posicionOriginal;
    private Material material;
    private Material materialAnillo;
    private Color colorOriginal;
    private float intensidadAnillo = 1f;
    private float resalte, resalteObjetivo, destello, fase;
    private bool encendido, animando;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
        posicionOriginal = transform.localPosition;
        var render = GetComponent<Renderer>();
        if (render != null)
        {
            material = render.material;
            colorOriginal = material.HasProperty(IdColor) ? material.GetColor(IdColor) : Color.white;
        }
        if (anillo != null)
        {
            materialAnillo = anillo.material;
            intensidadAnillo = materialAnillo.GetFloat(IdIntensidad);
        }
        fase = Random.value * 6.28f;
    }

    private void Update()
    {
        transform.Rotate(0f, giroReposo * Time.deltaTime, 0f, Space.World);
        transform.localPosition = posicionOriginal + Vector3.up * (Mathf.Sin(Time.time * 1.6f + fase) * flotacion);

        resalte = Mathf.MoveTowards(resalte, resalteObjetivo, Time.deltaTime * 4f);
        destello = Mathf.MoveTowards(destello, 0f, Time.deltaTime * 2.5f);

        if (material != null)
        {
            material.SetFloat(IdGlow, resalte + (encendido ? 0.5f : 0f));
            material.SetFloat(IdFlash, destello);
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
        if (material != null) material.SetColor(IdColor, encendido ? colorActivo : colorOriginal);
        destello = 0.8f;
        if (sonido != null)
        {
            sonido.pitch = encendido ? 1.12f : 0.89f;
            sonido.Play();
        }
        if (chispas != null) chispas.Play();
        StartCoroutine(Animar());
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
