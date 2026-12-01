using UnityEngine;

// Zona peligrosa: el ácido mata al instante y el fuego le baja vida al jugador.
// Necesita un Collider2D con "Is Trigger" marcado.
[RequireComponent(typeof(Collider2D))]
public class Peligro : MonoBehaviour
{
    public enum Tipo { Acido, Fuego }

    [SerializeField] private Tipo tipo = Tipo.Fuego;
    [SerializeField] private float danoFuego = 10f; // Solo para el fuego (la inmunidad de VidaPersonaje evita que se aplique en cada cuadro)

    [Header("Solo ácido")]
    [SerializeField] private float elevacionAcido = 0.3f; // Cuánto se sube la zona que mata sobre la superficie dibujada, para que tocar el ácido mate de una vez

    private void Awake()
    {
        // Las zonas de ácido son franjas muy finas pegadas al suelo: el jugador pisaba el ácido y casi no se solapaba con la zona.
        // Se estira hacia arriba (la base queda donde estaba) para que mate en cuanto lo toca.
        BoxCollider2D caja = GetComponent<BoxCollider2D>();
        if (tipo == Tipo.Acido && caja != null && elevacionAcido > 0f)
        {
            float escalaY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));
            float extra = elevacionAcido / escalaY;
            caja.size = new Vector2(caja.size.x, caja.size.y + extra);
            caja.offset = new Vector2(caja.offset.x, caja.offset.y + extra / 2f);
        }
    }

    private Transform jugadorCercano;
    private BoxCollider2D zonaAcido;

    private void Start()
    {
        zonaAcido = GetComponent<BoxCollider2D>();
    }

    // Primera vez que el jugador se acerca a un ácido: se abre una ventana de advertencia (una sola vez por partida)
    private void Update()
    {
        if (tipo != Tipo.Acido || zonaAcido == null || Habilidades.YaAvisado("acido"))
            return;

        if (jugadorCercano == null)
        {
            VidaPersonaje vida = FindAnyObjectByType<VidaPersonaje>();
            if (vida == null)
                return;
            jugadorCercano = vida.transform;
        }

        Bounds b = zonaAcido.bounds;
        Vector3 p = jugadorCercano.position;
        // Solo avisa cuando ya está muy cerca (así no se junta con los carteles del inicio del mapa)
        bool cerca = p.x > b.min.x - 2f && p.x < b.max.x + 2f && p.y > b.min.y - 2.5f && p.y < b.max.y + 3f;
        if (cerca)
        {
            VentanaAviso.Mostrar("¡CUIDADO CON EL ÁCIDO!",
                "El ácido verde MATA AL INSTANTE si lo tocas.\nSalta por encima o rodéalo, y no caigas dentro.\n\nEl fuego, en cambio, solo te quita vida.",
                "acido");
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Aplicar(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        Aplicar(other);
    }

    private void Aplicar(Collider2D other)
    {
        VidaPersonaje vida = other.GetComponentInParent<VidaPersonaje>();
        if (vida == null)
            return;

        if (tipo == Tipo.Acido)
        {
            vida.Matar(VidaPersonaje.TipoMuerte.Acido);
        }
        else
        {
            // Si el fuego acaba con la vida del jugador se ve la animación de muerte quemado
            vida.RecibirDanoConRetroceso(danoFuego, transform.position, VidaPersonaje.TipoMuerte.Fuego);
        }
    }

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        Gizmos.color = tipo == Tipo.Acido ? new Color(0.3f, 1f, 0.2f, 0.9f) : new Color(1f, 0.45f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
