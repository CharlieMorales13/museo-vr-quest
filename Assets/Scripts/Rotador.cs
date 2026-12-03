using UnityEngine;

// Rotacion continua para la escultura suspendida.
public class Rotador : MonoBehaviour
{
    [SerializeField] private Vector3 velocidad = new Vector3(0f, 14f, 6f);

    private void Update()
    {
        transform.Rotate(velocidad * Time.deltaTime, Space.Self);
    }
}
