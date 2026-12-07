using UnityEngine;
using UnityEngine.Events;

// Boton 3D que se acciona con el rayo de la mano o del control.
// Se ilumina al apuntarle y hace una pequena animacion al pulsarse.
public class BotonVR : MonoBehaviour
{
    [SerializeField] private UnityEvent alPulsar = new UnityEvent();
    [SerializeField] private Renderer cuerpo;
    [SerializeField] private Color colorNormal = new Color(0.55f, 0.2f, 0.12f);
    [SerializeField] private Color colorResalte = new Color(0.85f, 0.4f, 0.2f);

    private const float Espera = 0.4f;
    private float ultimoPulso = -10f;
    private float presion;
    private Vector3 escalaOriginal;
    private Material material;

    private void Awake()
    {
        escalaOriginal = transform.localScale;
        if (cuerpo != null) material = cuerpo.material;
        Pintar(colorNormal);
    }

    private void Update()
    {
        presion = Mathf.MoveTowards(presion, 0f, Time.deltaTime * 5f);
        transform.localScale = new Vector3(escalaOriginal.x, escalaOriginal.y, escalaOriginal.z * (1f - 0.5f * presion));
    }

    public void Pulsar()
    {
        if (Time.time - ultimoPulso < Espera) return;   // evita dobles pulsos (mano + control)
        ultimoPulso = Time.time;
        presion = 1f;
        alPulsar.Invoke();
    }

    public void Resaltar() { Pintar(colorResalte); }
    public void QuitarResalte() { Pintar(colorNormal); }

    private void Pintar(Color c)
    {
        if (material == null) return;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
        if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", c * 0.35f);
    }
}
