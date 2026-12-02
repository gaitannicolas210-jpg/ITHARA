using System.Collections;
using UnityEngine;

// Enemigo cuerpo a cuerpo: patrulla, persigue al jugador y le pega.
// Sus golpes no se pueden parrear: el parry solo sirve contra proyectiles.
public class Acolito : MonoBehaviour, IJefeHistoria
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 60f;

    [Header("Movimiento")]
    [SerializeField] private float velocidadPatrulla = 1.5f;
    [SerializeField] private float velocidadPersecucion = 3f;
    [SerializeField] private float distanciaPatrulla = 3f;
    [SerializeField] private float distanciaBorde = 0.35f; // Qué tan adelante revisa si hay piso o pared

    [Header("Detección")]
    [SerializeField] private float rangoDeteccion = 6f;
    [SerializeField] private float rangoVertical = 2.5f;

    [Header("Ataque")]
    [SerializeField] private float rangoAtaque = 0.9f;        // Distancia a la que empieza a pegar
    [SerializeField] private float desplazamientoGolpe = 0.55f; // Qué tan adelante cae el golpe
    [SerializeField] private float alcanceGolpe = 0.5f;       // Radio del golpe
    [SerializeField] private float dano = 15f;
    [SerializeField] private float retardoGolpe = 0.5f;       // Segundos desde que levanta el puño hasta que pega
    [SerializeField] private float duracionAtaque = 0.8f;
    [SerializeField] private float cooldownAtaque = 1.5f;

    [Header("Sprite")]
    [SerializeField] private bool spriteMiraIzquierda = false; // Si se ve mirando al revés, cambia esta casilla

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Transform jugador;

    private float vidaActual;
    private float inicioX;
    private float direccionPatrulla = 1f;
    private float velocidadX;
    private float proximoAtaque;
    private bool mirandoDerecha = true;
    private bool atacando;
    private bool muerto;

    private ContactFilter2D filtroRayo;
    private readonly RaycastHit2D[] resultadosRayo = new RaycastHit2D[8];

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        vidaActual = vidaMaxima;
        inicioX = transform.position.x;

        filtroRayo = new ContactFilter2D();
        filtroRayo.NoFilter();
        filtroRayo.useTriggers = false; // Ignora zonas trigger (teletransportes, proyectiles, etc.)
    }

    // --- Uso como jefe de la historia (Historia.cs)
    public float VidaFraccion => vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;
    public bool EstaMuerto => muerto;

    public void ConfigurarJefe(string nombre, float vida)
    {
        vidaMaxima = vida;
        vidaActual = vida;
    }

    public void ColocarEn(Vector3 posicion)
    {
        transform.position = posicion;
        if (rb != null)
        {
            rb.position = posicion;
            rb.linearVelocity = Vector2.zero;
        }
        inicioX = posicion.x;
    }

    private void Start()
    {
        VidaPersonaje vidaJugador = FindAnyObjectByType<VidaPersonaje>();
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

        if (!atacando)
        {
            bool veJugador = jugador != null
                && Mathf.Abs(jugador.position.x - transform.position.x) <= rangoDeteccion
                && Mathf.Abs(jugador.position.y - transform.position.y) <= rangoVertical;

            if (veJugador)
            {
                Perseguir();
            }
            else
            {
                Patrullar();
            }
        }

        if (anim != null)
        {
            anim.SetBool("Caminando", velocidadX != 0f);
        }
    }

    private void FixedUpdate()
    {
        if (rb == null || muerto)
            return;

        rb.linearVelocity = new Vector2(velocidadX, rb.linearVelocity.y);
    }

    private void Perseguir()
    {
        float distanciaX = jugador.position.x - transform.position.x;
        float direccion = Mathf.Sign(distanciaX);
        MirarHacia(direccion);

        if (Mathf.Abs(distanciaX) <= rangoAtaque)
        {
            if (Time.time >= proximoAtaque)
            {
                StartCoroutine(Atacar());
            }
            return;
        }

        // Se acerca, pero se detiene si hay una pared o se acaba la plataforma
        if (!HayPared(direccion) && HayPiso(direccion))
        {
            velocidadX = direccion * velocidadPersecucion;
        }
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

        // Levanta el puño y pega cuando llega al momento del golpe
        yield return new WaitForSeconds(retardoGolpe);
        Golpear();

        yield return new WaitForSeconds(Mathf.Max(0f, duracionAtaque - retardoGolpe));
        atacando = false;
    }

    private void Golpear()
    {
        Vector2 centro = (Vector2)transform.position + new Vector2((mirandoDerecha ? 1f : -1f) * desplazamientoGolpe, 0f);

        foreach (Collider2D col in Physics2D.OverlapCircleAll(centro, alcanceGolpe))
        {
            VidaPersonaje vida = col.GetComponentInParent<VidaPersonaje>();
            if (vida != null)
            {
                vida.RecibirDanoConRetroceso(dano, transform.position);
                return;
            }
        }
    }

    // Daño de proyectiles devueltos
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

        StartCoroutine(CoDestello());
    }

    private IEnumerator CoDestello()
    {
        spriteRenderer.color = new Color(1f, 0.6f, 0.6f);
        yield return new WaitForSeconds(0.15f);
        spriteRenderer.color = Color.white;
    }

    private void Morir()
    {
        muerto = true;
        StopAllCoroutines();
        spriteRenderer.color = Color.white;

        if (anim != null)
        {
            anim.SetBool("Caminando", false);
            anim.SetTrigger("Morir");
        }

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Static;
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
        {
            col.enabled = false;
        }

        Destroy(gameObject, 1.5f);
    }

    private bool HayPiso(float direccion)
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(direccion * distanciaBorde, -0.2f);
        return Golpea(origen, Vector2.down, 0.7f);
    }

    private bool HayPared(float direccion)
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(0f, 0.1f);
        return Golpea(origen, new Vector2(direccion, 0f), distanciaBorde + 0.1f);
    }

    // Lanza un rayo y devuelve true si toca algo sólido que no sea el propio enemigo ni el jugador
    private bool Golpea(Vector2 origen, Vector2 direccion, float distancia)
    {
        int total = Physics2D.Raycast(origen, direccion, filtroRayo, resultadosRayo, distancia);
        for (int i = 0; i < total; i++)
        {
            Collider2D col = resultadosRayo[i].collider;
            if (col.gameObject == gameObject || col.GetComponentInParent<VidaPersonaje>() != null)
                continue;

            return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        Gizmos.color = Color.yellow;
        float centro = Application.isPlaying ? inicioX : transform.position.x;
        Gizmos.DrawLine(
            new Vector3(centro - distanciaPatrulla, transform.position.y, 0f),
            new Vector3(centro + distanciaPatrulla, transform.position.y, 0f));

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position + new Vector3((mirandoDerecha ? 1f : -1f) * desplazamientoGolpe, 0f, 0f), alcanceGolpe);
    }
}
