using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Lleva el recorrido del museo: que piezas ya se descubrieron (sin duplicados, con HashSet),
// el panel de progreso, el mensaje de cierre, el reinicio y el sonido ambiente con silencio.
public class GestorRecorrido : MonoBehaviour
{
    public static GestorRecorrido Instancia { get; private set; }

    [Header("Piezas del recorrido")]
    [SerializeField] private ObjetoInteractivo[] piezas;

    [Header("Interfaz")]
    [SerializeField] private TMP_Text textoProgreso;
    [SerializeField] private TMP_Text textoLista;
    [SerializeField] private GameObject panelCierre;
    [SerializeField] private TMP_Text etiquetaSonido;
    [SerializeField] private ParticleSystem celebracion;

    [Header("Audio")]
    [SerializeField] private AudioSource ambiente;
    [SerializeField] private AudioSource efectos;
    [SerializeField] private AudioClip sonidoCierre;
    [SerializeField] private AudioClip sonidoClic;

    // HashSet: si una pieza se selecciona dos veces, Add regresa false y no cuenta doble
    private readonly HashSet<string> descubiertas = new HashSet<string>();
    private bool silencio;

    public int Total => piezas != null ? piezas.Length : 0;
    public int Descubiertas => descubiertas.Count;

    private void Awake()
    {
        Instancia = this;
    }

    private void Start()
    {
        if (panelCierre != null) panelCierre.SetActive(false);
        AudioListener.volume = 1f;
        ActualizarInterfaz();
    }

    public void Registrar(ObjetoInteractivo pieza)
    {
        if (pieza == null || !descubiertas.Add(pieza.Id)) return;
        ActualizarInterfaz();
        if (descubiertas.Count == Total) MostrarCierre();
    }

    public void Reiniciar()
    {
        Clic();
        descubiertas.Clear();
        foreach (var p in piezas) if (p != null) p.Reiniciar();
        if (panelCierre != null) panelCierre.SetActive(false);
        ActualizarInterfaz();
    }

    public void AlternarSonido()
    {
        if (!silencio) Clic();
        silencio = !silencio;
        AudioListener.volume = silencio ? 0f : 1f;
        if (etiquetaSonido != null) etiquetaSonido.text = silencio ? "Sonido: apagado" : "Sonido: encendido";
        if (silencio == false) Clic();
    }

    private void MostrarCierre()
    {
        if (panelCierre != null) panelCierre.SetActive(true);
        if (efectos != null && sonidoCierre != null) efectos.PlayOneShot(sonidoCierre);
        if (celebracion != null) celebracion.Play();
    }

    private void ActualizarInterfaz()
    {
        if (textoProgreso != null) textoProgreso.text = "Piezas descubiertas: " + Descubiertas + " / " + Total;
        if (textoLista == null) return;
        var sb = new StringBuilder();
        foreach (var p in piezas)
        {
            if (p == null) continue;
            bool vista = descubiertas.Contains(p.Id);
            sb.AppendLine(vista
                ? "<color=#f0c46e>•  " + p.Nombre + "</color>"
                : "<color=#8a8a8a>•  Pieza por descubrir</color>");
        }
        textoLista.text = sb.ToString();
    }

    private void Clic()
    {
        if (efectos != null && sonidoClic != null) efectos.PlayOneShot(sonidoClic, 0.6f);
    }
}
