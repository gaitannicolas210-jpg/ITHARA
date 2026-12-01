using UnityEngine;

// Arma tirada en el suelo: al pasarle por encima el jugador la recoge y desde ese momento puede disparar.
// Se coloca con Herramientas > Poner AK47 en el Suelo (o a mano: Sprite Renderer + Collider 2D con Is Trigger + este script).
public class ArmaRecogible : MonoBehaviour
{
    [Header("Imágenes (las asigna la herramienta del menú Herramientas)")]
    [SerializeField] private Sprite[] framesSuelo;     // El arma brillando en el suelo
    [SerializeField] private Sprite[] framesDisparo;   // El personaje apuntando y disparando

    [Header("Efecto en el suelo")]
    [SerializeField] private float framesPorSegundo = 8f;
    [SerializeField] private float amplitudFlote = 0.04f;
    [SerializeField] private float velocidadFlote = 3f;

    [Header("Aviso")]
    [SerializeField] private string mensaje = "Recogiste el AK-47: dispara con L o clic derecho";

    private SpriteRenderer spriteRenderer;
    private Vector3 posicionBase;
    private bool recogida;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        posicionBase = transform.position;
    }

    private void Start()
    {
        // Si ya la recogió antes (y la escena se recargó al morir), no vuelve a aparecer en el suelo
        if (ArmaJugador.YaTiene)
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (recogida)
            return;

        if (spriteRenderer != null && framesSuelo != null && framesSuelo.Length > 0)
        {
            int frame = (int)(Time.time * framesPorSegundo) % framesSuelo.Length;
            spriteRenderer.sprite = framesSuelo[frame];
        }

        // Sube y baja suavemente para que se note que se puede agarrar
        float flote = (Mathf.Sin(Time.time * velocidadFlote) + 1f) * amplitudFlote;
        transform.position = posicionBase + Vector3.up * flote;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (recogida)
            return;

        VidaPersonaje jugador = other.GetComponentInParent<VidaPersonaje>();
        if (jugador == null)
            return;

        recogida = true;
        ArmaJugador.Equipar(jugador.gameObject, framesDisparo);

        if (!string.IsNullOrEmpty(mensaje))
        {
            MenuViaje.MostrarAviso(mensaje);
        }

        // Cómo usar el arma
        CartelTutorial.MostrarTemporal("¡ARMA RECOGIDA!", "L o clic derecho = disparar", 8f);

        Destroy(gameObject);
    }
}
