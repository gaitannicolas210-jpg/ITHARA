using System.Collections;
using UnityEngine;

public class Enemigo : MonoBehaviour, IJefeHistoria
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 40f;

    [Header("Patrulla")]
    [SerializeField] private float velocidad = 2f;
    [SerializeField] private float distanciaPatrulla = 3f;
    [SerializeField] private float distanciaBorde = 0.35f; // Qué tan adelante revisa si hay piso o pared

    [Header("Detección y ataque")]
    [SerializeField] private float rangoDeteccion = 8f;
    [SerializeField] private float rangoVertical = 3f;
    [SerializeField] private float cooldownAtaque = 2.5f;
    [SerializeField] private float retardoDisparo = 0.4f;
    [SerializeField] private GameObject prefabProyectil;
    [SerializeField] private Transform puntoDisparo; // Opcional: si se deja vacío dispara desde el cuerpo

    [Header("Daño por contacto")]
    [SerializeField] private float danoContacto = 10f;

    [Header("Sprite")]
    [SerializeField] private bool spriteMiraIzquierda = true; // Los sprites del enemigo miran a la izquierda

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Transform jugador;

    private float vidaActual;
    private float inicioX;
    private float direccionPatrulla = -1f;
    private float velocidadX;
    private float proximoAtaque;
    private bool mirandoDerecha;
    private bool atacando;
    private bool herido;
    private bool muerto;

    private ContactFilter2D filtroRayo;
    private readonly RaycastHit2D[] resultadosRayo = new RaycastHit2D[8];

    private void Awake()
    {
        filtroRayo = new ContactFilter2D();
        filtroRayo.NoFilter();
        filtroRayo.useTriggers = false; // Ignora zonas trigger (teletransportes, proyectiles, etc.)

        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        vidaActual = vidaMaxima;
        inicioX = transform.position.x;
        mirandoDerecha = !spriteMiraIzquierda;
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

        bool veJugador = jugador != null
            && Mathf.Abs(jugador.position.x - transform.position.x) <= rangoDeteccion
            && Mathf.Abs(jugador.position.y - transform.position.y) <= rangoVertical;

        if (herido || atacando)
        {
            // Quieto mientras recibe daño o ataca
        }
        else if (veJugador)
        {
            MirarHacia(jugador.position.x - transform.position.x);

            if (Time.time >= proximoAtaque)
            {
                StartCoroutine(Atacar());
            }
        }
        else
        {
            Patrullar();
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

        velocidadX = direccionPatrulla * velocidad;
        MirarHacia(direccionPatrulla);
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

        yield return new WaitForSeconds(retardoDisparo);
        Disparar();

        yield return new WaitForSeconds(0.3f);
        atacando = false;
    }

    private void Disparar()
    {
        if (prefabProyectil == null)
            return;

        Vector3 origen = puntoDisparo != null
            ? puntoDisparo.position
            : transform.position + new Vector3(mirandoDerecha ? 0.5f : -0.5f, 0.1f, 0f);

        GameObject proyectil = Instantiate(prefabProyectil, origen, Quaternion.identity);

        if (proyectil.TryGetComponent<Projectile>(out Projectile scriptProyectil))
        {
            scriptProyectil.Lanzar(mirandoDerecha ? Vector2.right : Vector2.left);
        }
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

    private IEnumerator CoHerido()
    {
        herido = true;
        atacando = false;

        if (anim != null)
        {
            anim.ResetTrigger("Atacar");
            anim.SetTrigger("Herido");
        }

        yield return new WaitForSeconds(0.4f);
        herido = false;
    }

    private void Morir()
    {
        muerto = true;
        StopAllCoroutines();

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

        Gizmos.color = Color.yellow;
        float centro = Application.isPlaying ? inicioX : transform.position.x;
        Gizmos.DrawLine(
            new Vector3(centro - distanciaPatrulla, transform.position.y, 0f),
            new Vector3(centro + distanciaPatrulla, transform.position.y, 0f));
    }
}
