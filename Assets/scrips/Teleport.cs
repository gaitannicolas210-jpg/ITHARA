using System.Collections;
using UnityEngine;

// Teletransporte entre dos puntos: al tocarlo la pantalla se oscurece, el jugador aparece en el punto B
// y la pantalla vuelve a aclararse (la cámara se coloca directo sobre el jugador).
public class Teleport : MonoBehaviour
{
    private const float EsperaEntreUsos = 0.6f; // Evita que el personaje rebote entre dos teleports al llegar

    [SerializeField] private Transform destinoB; // El punto B donde aparecerá el jugador
    [SerializeField] private bool conFundido = true;      // Oscurece la pantalla durante el viaje
    [SerializeField] private float duracionFundido = 0.35f;

    private static float ultimoUso = -10f;
    private static bool viajando;

    public Transform Destino => destinoB;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        ultimoUso = -10f;
        viajando = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Comprueba si el objeto que entró es el personaje (por su etiqueta o por su script de vida)
        bool esJugador = other.CompareTag("Player") || other.GetComponentInParent<VidaPersonaje>() != null;
        if (!esJugador || destinoB == null)
            return;

        if (viajando || Time.time < ultimoUso + EsperaEntreUsos)
            return;
        ultimoUso = Time.time;

        Rigidbody2D rb = other.attachedRigidbody;
        Transform jugador = rb != null ? rb.transform : other.transform;

        if (conFundido)
        {
            StartCoroutine(IrConFundido(rb, jugador));
        }
        else
        {
            Mover(rb, jugador);
        }
    }

    private IEnumerator IrConFundido(Rigidbody2D rb, Transform jugador)
    {
        viajando = true;

        yield return FundidoPantalla.Instancia.Fundir(1f, duracionFundido);

        Mover(rb, jugador);

        yield return new WaitForSecondsRealtime(0.1f);
        yield return FundidoPantalla.Instancia.Fundir(0f, duracionFundido);

        ultimoUso = Time.time;
        viajando = false;
    }

    // Mueve la posición del personaje a la posición del Punto B y le quita la velocidad
    private void Mover(Rigidbody2D rb, Transform jugador)
    {
        Vector3 desde = jugador.position;
        jugador.position = destinoB.position;

        // Si el portal lleva a otro nivel, su entrada queda como checkpoint (al morir se reaparece ahí)
        NivelesDelMundo.AlTeletransportar(desde, destinoB.position);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        Physics2D.SyncTransforms();

        // El personaje toma el tamaño del mapa al que llega (con la pantalla oscura, sin cambio brusco)
        EscalaPorMapa escala = jugador.GetComponent<EscalaPorMapa>();
        if (escala != null)
        {
            escala.ActualizarYa();
        }

        // La cámara aparece ya encuadrada, sin recorrer el mapa
        Camera camara = Camera.main;
        if (camara != null)
        {
            Camarafollow seguimiento = camara.GetComponent<Camarafollow>();
            if (seguimiento != null)
            {
                seguimiento.Reencuadrar();
            }
        }
    }
}
