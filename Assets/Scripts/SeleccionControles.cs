using UnityEngine;

// Respaldo de seleccion con controles: un rayo desde cada control y el gatillo activa
// la pieza o el boton al que apunta. Funciona aunque el rayo del Interaction SDK no responda.
// Si los dos sistemas disparan en el mismo cuadro, la pieza y el boton ignoran el segundo pulso.
public class SeleccionControles : MonoBehaviour
{
    [SerializeField] private float alcance = 8f;
    private Transform derecho, izquierdo;
    private float siguienteBusqueda;

    private void Update()
    {
        if ((derecho == null || izquierdo == null) && Time.time > siguienteBusqueda)
        {
            siguienteBusqueda = Time.time + 1f;
            derecho = Buscar("RightControllerAnchor");
            izquierdo = Buscar("LeftControllerAnchor");
        }
        Revisar(derecho, OVRInput.Controller.RTouch);
        Revisar(izquierdo, OVRInput.Controller.LTouch);
    }

    private void Revisar(Transform origen, OVRInput.Controller control)
    {
        if (origen == null || !OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, control)) return;
        if (!Physics.Raycast(origen.position, origen.forward, out var impacto, alcance)) return;
        var pieza = impacto.collider.GetComponentInParent<ObjetoInteractivo>();
        if (pieza != null) { pieza.Activar(); return; }
        var boton = impacto.collider.GetComponentInParent<BotonVR>();
        if (boton != null) boton.Pulsar();
    }

    private static Transform Buscar(string nombre)
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == nombre) return t;
        return null;
    }
}
