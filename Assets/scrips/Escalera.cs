using UnityEngine;

// Zona de escalera: ponla sobre una escalera dibujada del fondo.
// Necesita un Collider2D con "Is Trigger" marcado (el menú GameObject > 2D Object > Escalera lo crea ya listo).
[RequireComponent(typeof(Collider2D))]
public class Escalera : MonoBehaviour
{
    private Collider2D zona;

    private void Awake()
    {
        zona = GetComponent<Collider2D>();
    }

    public float CentroX => zona.bounds.center.x;
    public float CentroY => zona.bounds.center.y;

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
