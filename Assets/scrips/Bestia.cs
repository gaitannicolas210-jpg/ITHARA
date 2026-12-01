using System.Collections;
using UnityEngine;

// Bestia: monstruo cuerpo a cuerpo. Patrulla su zona; si ve al jugador lo persigue y lo ataca con las garras.
// Se crea con Herramientas > Crear Bestias (carpeta MOSTROS).
public class Bestia : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 60f;

    [Header("Movimiento")]
    [SerializeField] private float velocidadPatrulla = 1f;
    [SerializeField] private float velocidadPersecucion = 2.4f;
    [SerializeField] private float distanciaPatrulla = 3f;
    [SerializeField] private float distanciaBorde = 0.45f; // Qué tan adelante revisa si hay piso o pared

    [Header("Detección")]
    [SerializeField] private float rangoDeteccion = 7f;   // Distancia a la que empieza a perseguir
    [SerializeField] private float rangoPerdida = 10f;    // Distancia a la que deja de perseguir
    [SerializeField] private float rangoVertical = 2f;

    [Header("Ataque")]
    [SerializeField] private float rangoAtaque = 0.95f;   // Distancia a la que se detiene y ataca
    [SerializeField] private float danoAtaque = 15f;
    [SerializeField] private float cooldownAtaque = 1.4f;
    [SerializeField] private float retardoGolpe = 0.4f;   // Segundos desde que levanta la garra hasta que pega
    [SerializeField] private float duracionAtaque = 0.7f; // Lo que dura el ataque entero (el monstruo no se mueve)

    [Header("Daño por contacto")]
    [SerializeField] private float danoContacto = 5f;

    [Header("Sprite")]
    [SerializeField] private bool spriteMiraIzquierda = false; // Las hojas de las bestias miran a la derecha

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Transform jugador;
    private VidaPersonaje vidaJugador;

    private float vidaActual;
    private float inicioX;
    private float direccionPatrulla = 1f;
    private float velocidadX;
    private float proximoAtaque;
    private bool mirandoDerecha;
    private bool persiguiendo;
    private bool atacando;
    private bool herido;
    private bool muerto;
    private Color colorOriginal = Color.white;

    private ContactFilter2D filtroRayo;
    private readonly RaycastHit2D[] resultadosRayo = new RaycastHit2D[8];

    private void Awake()
    {
        filtroRayo = new ContactFilter2D();
        filtroRayo.NoFilter();
        filtroRayo.useTriggers = false; // Ignora zonas trigger (teletransportes, ácido, etc.)

        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        vidaActual = vidaMaxima;
        inicioX = transform.position.x;
        mirandoDerecha = !spriteMiraIzquierda;
        direccionPatrulla = Random.value < 0.5f ? -1f : 1f;

        if (spriteRenderer != null)
        {
            colorOriginal = spriteRenderer.color;
        }
    }

    private void Start()
    {
        vidaJugador = FindAnyObjectByType<VidaPersonaje>();
        if (vidaJugador != null)
        {
            jugador = vidaJugador.transform;
        }
    }

    private void Update()
    {
        if (muerto)
            return;

        velocidadX = 0f;
        float velocidadAnimacion = 1f;

        bool jugadorVivo = vidaJugador != null && !vidaJugador.EstaMuerto;
        float dx = jugador != null ? jugador.position.x - transform.position.x : 0f;
        float dy = jugador != null ? jugador.position.y - transform.position.y : 0f;

        // La primera vez que el jugador se acerca a un monstruo se abre una ventana de advertencia (una sola vez por partida)
        if (jugadorVivo && Mathf.Abs(dx) <= rangoDeteccion + 3f && Mathf.Abs(dy) <= rangoVertical + 3f)
        {
            VentanaAviso.Mostrar("¡MONSTRUOS!",
                "Las bestias patrullan estas ruinas.\nSi te ven, te persiguen y te atacan con las garras.\n\nGolpéalas (J o clic izquierdo), esquívalas con el dash\no usa el parry (E) cuando lancen algo.",
                "monstruos");
        }

        // Empieza a perseguir al verlo y lo sigue hasta que se aleja bastante
        if (!jugadorVivo)
        {
            persiguiendo = false;
        }
        else if (jugador != null)
        {
            float alcance = persiguiendo ? rangoPerdida : rangoDeteccion;
            persiguiendo = Mathf.Abs(dx) <= alcance && Mathf.Abs(dy) <= rangoVertical + 1f;
        }

        if (herido || atacando)
        {
            // Quieto mientras recibe daño o ataca
        }
        else if (persiguiendo)
        {
            MirarHacia(dx);

            bool alAlcance = Mathf.Abs(dx) <= rangoAtaque && Mathf.Abs(dy) <= rangoVertical;
            if (alAlcance)
            {
                if (Time.time >= proximoAtaque)
                {
                    StartCoroutine(Atacar());
                }
            }
            else
            {
                float direccion = Mathf.Sign(dx);
                if (!HayPared(direccion) && HayPiso(direccion))
                {
                    velocidadX = direccion * velocidadPersecucion;
                    velocidadAnimacion = 1.2f;
                }
            }
        }
        else
        {
            Patrullar();
            velocidadAnimacion = 0.6f;
        }

        if (anim != null)
        {
            anim.SetBool("Moviendo", velocidadX != 0f);
            anim.SetFloat("VelocidadAnim", velocidadAnimacion);
        }
    }

    private void FixedUpdate()
    {
        if (rb == null || muerto)
            return;

        rb.linearVelocity = new Vector2(velocidadX, rb.linearVelocity.y);
    }

    private void Patrullar()
    {
        if (direccionPatrulla > 0 && transform.position.x >= inicioX + distanciaPatrulla)
        {
            direccionPatrulla = -1f;
        }
        else if (direccionPatrulla < 0 && transform.position.x <= inicioX - distanciaPatrulla)
        {
            direccionPatrulla = 1f;
        }

        // Da la vuelta si hay una pared delante o si se acaba la plataforma
        if (HayPared(direccionPatrulla) || !HayPiso(direccionPatrulla))
        {
            direccionPatrulla = -direccionPatrulla;
        }

        velocidadX = direccionPatrulla * velocidadPatrulla;
        MirarHacia(direccionPatrulla);
    }

    // El pivote de la bestia está en sus pies
    private bool HayPiso(float direccion)
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(direccion * distanciaBorde, 0.3f);
        return Golpea(origen, Vector2.down, 0.7f);
    }

    private bool HayPared(float direccion)
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(0f, 0.4f);
        return Golpea(origen, new Vector2(direccion, 0f), distanciaBorde + 0.1f);
    }

    // Lanza un rayo y devuelve true si toca algo sólido que no sea la propia bestia, el jugador ni otra bestia
    private bool Golpea(Vector2 origen, Vector2 direccion, float distancia)
    {
        int total = Physics2D.Raycast(origen, direccion, filtroRayo, resultadosRayo, distancia);
        for (int i = 0; i < total; i++)
        {
            Collider2D col = resultadosRayo[i].collider;
            if (col.gameObject == gameObject
                || col.GetComponentInParent<VidaPersonaje>() != null
                || col.GetComponentInParent<Bestia>() != null)
                continue;

            return true;
        }
        return false;
    }

    private void MirarHacia(float direccionX)
    {
        if (Mathf.Abs(direccionX) < 0.01f)
            return;

        mirandoDerecha = direccionX > 0;
        spriteRenderer.flipX = spriteMiraIzquierda ? mirandoDerecha : !mirandoDerecha;
    }

    private IEnumerator Atacar()
    {
        atacando = true;
        proximoAtaque = Time.time + cooldownAtaque;

        if (anim != null)
        {
            anim.SetTrigger("Atacar");
        }

        yield return new WaitForSeconds(retardoGolpe);

        // Solo pega si el jugador sigue delante y cerca cuando baja la garra
        if (jugador != null && vidaJugador != null && !vidaJugador.EstaMuerto)
        {
            float dx = jugador.position.x - transform.position.x;
            float dy = jugador.position.y - transform.position.y;
            bool delante = mirandoDerecha ? dx > -0.2f : dx < 0.2f;

            if (delante && Mathf.Abs(dx) <= rangoAtaque * 1.4f && Mathf.Abs(dy) <= rangoVertical)
            {
                vidaJugador.RecibirDanoConRetroceso(danoAtaque, transform.position);
            }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, duracionAtaque - retardoGolpe));
        atacando = false;
    }

    public void RecibirDano(float cantidad)
    {
        if (muerto)
            return;

        vidaActual -= cantidad;

        if (vidaActual <= 0f)
        {
            Morir();
            return;
        }

        StopAllCoroutines();
        StartCoroutine(CoHerido());
    }

    // No hay animación de daño en las hojas: la bestia se pone roja un momento y retrocede un poco
    private IEnumerator CoHerido()
    {
        herido = true;
        atacando = false;

        if (anim != null)
        {
            anim.ResetTrigger("Atacar");
        }

        if (rb != null && jugador != null)
        {
            float lejos = transform.position.x < jugador.position.x ? -1f : 1f;
            rb.linearVelocity = new Vector2(lejos * 2f, rb.linearVelocity.y);
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 0.45f, 0.45f, colorOriginal.a);
        }

        yield return new WaitForSeconds(0.25f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorOriginal;
        }
        herido = false;
        persiguiendo = true; // Si le pegaron, ya sabe dónde está el jugador
    }

    private void Morir()
    {
        muerto = true;
        StopAllCoroutines();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorOriginal;
        }

        if (anim != null)
        {
            anim.SetBool("Moviendo", false);
            anim.ResetTrigger("Atacar");
            anim.SetTrigger("Morir");
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Static;
        }

        foreach (Collider2D col in GetComponents<Collider2D>())
        {
            col.enabled = false;
        }

        Destroy(gameObject, 3f);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (muerto)
            return;

        VidaPersonaje vida = collision.collider.GetComponentInParent<VidaPersonaje>();
        if (vida != null)
        {
            vida.RecibirDanoConRetroceso(danoContacto, transform.position);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);

        Gizmos.color = Color.yellow;
        float centro = Application.isPlaying ? inicioX : transform.position.x;
        Gizmos.DrawLine(
            new Vector3(centro - distanciaPatrulla, transform.position.y, 0f),
            new Vector3(centro + distanciaPatrulla, transform.position.y, 0f));
    }
}
