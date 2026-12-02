using UnityEngine;

// Zona de escalera: ponla sobre una escalera dibujada del fondo.
// Necesita un Collider2D con "Is Trigger" marcado (el menú GameObject > 2D Object > Escalera lo crea ya listo).
[RequireComponent(typeof(Collider2D))]
public class Escalera : MonoBehaviour
{
    private Collider2D zona;

    private const float SobreElPiso = 0.1f; // Cuánto sobresale la escalera por encima del piso al que lleva

    private void Awake()
    {
        zona = GetComponent<Collider2D>();
    }

    private void Start()
    {
        AjustarAlPisoDeArriba();
    }

    public float CentroX => zona.bounds.center.x;
    public float CentroY => zona.bounds.center.y;
    public float Arriba => zona.bounds.max.y; // Límite superior de la escalera

    // Si la escalera termina al ras del piso al que lleva (o por debajo), al llegar arriba el personaje queda
    // metido dentro de la plataforma y la atraviesa (se cae). En ese caso se alarga hasta un poco por encima de ese piso.
    private void AjustarAlPisoDeArriba()
    {
        BoxCollider2D caja = zona as BoxCollider2D;
        if (caja == null || !caja.isTrigger)
            return;

        // Solo escaleras derechas (sin girar)
        if (Quaternion.Angle(transform.rotation, Quaternion.identity) > 0.5f || Mathf.Approximately(transform.lossyScale.y, 0f))
            return;

        Bounds b = zona.bounds;
        float arriba = b.max.y;
        float mitad = Mathf.Max(0.3f, b.size.y * 0.5f);   // Se busca piso en la mitad de arriba de la escalera...
        float maxSubida = Mathf.Max(1f, b.size.y);        // ...y, si no hay, hasta esta distancia por encima

        float origen = arriba + maxSubida;
        RaycastHit2D[] golpes = Physics2D.RaycastAll(new Vector2(b.center.x, origen), Vector2.down, maxSubida + mitad);

        float pisoEncima = float.PositiveInfinity;
        foreach (RaycastHit2D golpe in golpes)
        {
            if (!EsSuperficie(golpe))
                continue;

            // Ya hay un piso dentro de la parte de arriba de la escalera: está bien como está
            if (golpe.point.y <= arriba - 0.02f)
                return;

            pisoEncima = Mathf.Min(pisoEncima, golpe.point.y);
        }

        if (float.IsPositiveInfinity(pisoEncima))
            return;

        float nuevoArriba = pisoEncima + SobreElPiso;
        float abajo = b.min.y;
        float escalaY = transform.lossyScale.y;

        Vector2 tamano = caja.size;
        tamano.y = (nuevoArriba - abajo) / Mathf.Abs(escalaY);
        caja.size = tamano;

        Vector2 desplazamiento = caja.offset;
        desplazamiento.y = ((nuevoArriba + abajo) / 2f - transform.position.y) / escalaY;
        caja.offset = desplazamiento;

        Debug.Log($"Escalera '{name}' (x {b.center.x:F2}) alargada {nuevoArriba - arriba:F2} hasta el piso de arriba.", this);
    }

    private static bool EsSuperficie(RaycastHit2D golpe)
    {
        if (golpe.collider == null || golpe.collider.isTrigger)
            return false;

        // Personaje, enemigos u otros cuerpos que se mueven no son piso
        Rigidbody2D cuerpo = golpe.collider.attachedRigidbody;
        if (cuerpo != null && cuerpo.bodyType == RigidbodyType2D.Dynamic)
            return false;

        return golpe.distance > 0f && golpe.normal.y > 0.5f;
    }

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
