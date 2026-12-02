using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Jefe final: se queda quieto hasta que ve al jugador y entonces lo persigue.
// De cerca pega con la mano (cuerpo a cuerpo) y de lejos lanza orbes de magia roja (que se pueden devolver con el parry).
// Con la mitad de la vida entra en fase 2: se mueve y ataca más rápido y lanza tres orbes a la vez.
// Se crea con Herramientas > Crear Boss Final.
public class BossFinal : MonoBehaviour, IJefeHistoria
{
    [Header("Vida")]
    [SerializeField] private float vidaMaxima = 400f;
    [SerializeField] private string nombreJefe = "JEFE FINAL";

    [Header("Movimiento")]
    [SerializeField] private float velocidad = 1.3f;
    [SerializeField] private float rangoDeteccion = 14f;
    [SerializeField] private float rangoVertical = 4f;
    [SerializeField] private float distanciaBorde = 0.6f;  // Qué tan adelante revisa si hay piso o pared

    [Header("Cuerpo a cuerpo")]
    [SerializeField] private float distanciaMelee = 2f;
    [SerializeField] private float danoMelee = 25f;
    [SerializeField] private float retardoMelee = 0.44f;   // Momento de la animación en que la mano llega al frente
    [SerializeField] private float duracionMelee = 1f;
    [SerializeField] private float cooldownMelee = 2f;
    [SerializeField] private Vector2 centroGolpe = new Vector2(1.2f, 0.9f); // Desde los pies, hacia donde mira
    [SerializeField] private float radioGolpe = 0.9f;

    [Header("Magia")]
    [SerializeField] private GameObject prefabProyectil;
    [SerializeField] private float retardoMagia = 0.56f;   // Momento de la animación en que sale el orbe
    [SerializeField] private float duracionMagia = 1f;
    [SerializeField] private float cooldownMagia = 3f;
    [SerializeField] private Vector2 posicionDisparo = new Vector2(1.1f, 1.1f); // Desde los pies, hacia donde mira
    [SerializeField] private float escalaProyectil = 1.6f;

    [Header("Fase 2")]
    [SerializeField] private float fraccionFase2 = 0.5f;   // Entra en fase 2 cuando le queda esta fracción de vida
    [SerializeField] private float rapidezFase2 = 1.35f;   // Multiplica la velocidad y divide los tiempos de espera

    [Header("Daño por contacto")]
    [SerializeField] private float danoContacto = 15f;

    [Header("Sprite")]
    [SerializeField] private bool spriteMiraIzquierda = false; // Las imágenes del jefe miran a la derecha

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private Transform jugador;
    private VidaPersonaje vidaJugador;

    private float vidaActual;
    private float velocidadX;
    private float proximoMelee;
    private float proximaMagia;
    private float proximoHerido;
    private bool mirandoDerecha = true;
    private bool activo;
    private bool atacando;
    private bool herido;
    private bool muerto;
    private bool fase2;

    private ContactFilter2D filtroRayo;
    private readonly RaycastHit2D[] resultadosRayo = new RaycastHit2D[8];

    // Barra de vida en pantalla
    private GameObject canvasBarra;
    private RectTransform relleno;

    private void Awake()
    {
        filtroRayo = new ContactFilter2D();
        filtroRayo.NoFilter();
        filtroRayo.useTriggers = false;

        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();

        vidaActual = vidaMaxima;
        mirandoDerecha = !spriteMiraIzquierda;
    }

    // --- Uso como jefe de la historia (Historia.cs)
    public float VidaFraccion => vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;
    public bool EstaMuerto => muerto;

    public void ConfigurarJefe(string nombre, float vida)
    {
        nombreJefe = nombre;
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
    }

    private void Start()
    {
        vidaJugador = FindAnyObjectByType<VidaPersonaje>();
        jugador = vidaJugador != null ? vidaJugador.transform : null;
    }

    private void OnDestroy()
    {
        QuitarBarra();
    }

    // ------------------------------------------------------------ Comportamiento

    private void Update()
    {
        if (muerto || jugador == null)
            return;

        velocidadX = 0f;

        // Si el jugador murió se queda quieto hasta que se recargue la escena
        if (vidaJugador != null && vidaJugador.EstaMuerto)
            return;

        float dx = jugador.position.x - transform.position.x;
        float dy = jugador.position.y - transform.position.y;

        if (!activo && Mathf.Abs(dx) <= rangoDeteccion && Mathf.Abs(dy) <= rangoVertical)
        {
            Activar();
        }

        if (!activo || atacando || herido)
            return;

        MirarHacia(dx);

        float distancia = Mathf.Abs(dx);
        float rapidez = fase2 ? rapidezFase2 : 1f;
        float direccion = Mathf.Sign(dx);

        if (distancia <= distanciaMelee && Time.time >= proximoMelee)
        {
            StartCoroutine(AtaqueMelee());
        }
        else if (distancia > distanciaMelee * 1.4f && Time.time >= proximaMagia)
        {
            StartCoroutine(AtaqueMagia());
        }
        else if (distancia > distanciaMelee * 0.8f && HayPiso(direccion) && !HayPared(direccion))
        {
            velocidadX = direccion * velocidad * rapidez;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null || muerto)
            return;

        rb.linearVelocity = new Vector2(velocidadX, rb.linearVelocity.y);
    }

    private void Activar()
    {
        activo = true;
        proximaMagia = Time.time + 1f; // Un momento antes del primer ataque de magia
        CrearBarra();
    }

    private IEnumerator AtaqueMelee()
    {
        atacando = true;
        float rapidez = fase2 ? rapidezFase2 : 1f;
        proximoMelee = Time.time + cooldownMelee / rapidez;

        if (anim != null)
        {
            anim.SetTrigger("AtacarMelee");
        }

        yield return new WaitForSeconds(retardoMelee);
        AplicarGolpe();

        yield return new WaitForSeconds(Mathf.Max(0f, duracionMelee - retardoMelee));
        atacando = false;
    }

    private void AplicarGolpe()
    {
        if (muerto)
            return;

        float direccion = mirandoDerecha ? 1f : -1f;
        Vector2 centro = (Vector2)transform.position + new Vector2(direccion * centroGolpe.x, centroGolpe.y);

        foreach (Collider2D col in Physics2D.OverlapCircleAll(centro, radioGolpe))
        {
            VidaPersonaje vida = col.GetComponentInParent<VidaPersonaje>();
            if (vida != null)
            {
                vida.RecibirDanoConRetroceso(danoMelee, transform.position);
                break;
            }
        }
    }

    private IEnumerator AtaqueMagia()
    {
        atacando = true;
        float rapidez = fase2 ? rapidezFase2 : 1f;
        proximaMagia = Time.time + cooldownMagia / rapidez;

        if (anim != null)
        {
            anim.SetTrigger("AtacarMagia");
        }

        yield return new WaitForSeconds(retardoMagia);
        Disparar();

        yield return new WaitForSeconds(Mathf.Max(0f, duracionMagia - retardoMagia));
        atacando = false;
    }

    private void Disparar()
    {
        if (prefabProyectil == null || muerto)
            return;

        Vector2 direccion = mirandoDerecha ? Vector2.right : Vector2.left;
        Vector3 origen = transform.position + new Vector3(direccion.x * posicionDisparo.x, posicionDisparo.y, 0f);

        // En fase 2 lanza tres orbes abiertos en abanico
        int cantidad = fase2 ? 3 : 1;
        for (int i = 0; i < cantidad; i++)
        {
            float angulo = (i - (cantidad - 1) / 2f) * 10f;
            Vector2 rumbo = Quaternion.Euler(0f, 0f, angulo) * direccion;

            GameObject orbe = Instantiate(prefabProyectil, origen, Quaternion.identity);
            orbe.transform.localScale *= escalaProyectil;

            if (orbe.TryGetComponent<Projectile>(out Projectile proyectil))
            {
                proyectil.Lanzar(rumbo);
            }
        }
    }

    // ------------------------------------------------------------ Daño y muerte

    public void RecibirDano(float cantidad)
    {
        if (muerto)
            return;

        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        ActualizarBarra();

        if (!activo)
        {
            Activar();
        }

        if (vidaActual <= 0f)
        {
            Morir();
            return;
        }

        if (!fase2 && vidaActual <= vidaMaxima * fraccionFase2)
        {
            fase2 = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.75f, 0.75f);
            }
        }

        StartCoroutine(Destello());

        // No se interrumpe cuando está atacando ni se aturde con cada golpe
        if (!atacando && !herido && Time.time >= proximoHerido)
        {
            StartCoroutine(CoHerido());
        }
    }

    private IEnumerator Destello()
    {
        if (spriteRenderer == null)
            yield break;

        Color normal = fase2 ? new Color(1f, 0.75f, 0.75f) : Color.white;
        spriteRenderer.color = new Color(1f, 0.35f, 0.35f);
        yield return new WaitForSeconds(0.06f);
        spriteRenderer.color = normal;
    }

    private IEnumerator CoHerido()
    {
        herido = true;
        proximoHerido = Time.time + 2f;

        if (anim != null)
        {
            anim.SetTrigger("Herido");
        }

        yield return new WaitForSeconds(0.6f);
        herido = false;
    }

    private void Morir()
    {
        muerto = true;
        StopAllCoroutines();
        QuitarBarra();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }

        if (anim != null)
        {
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

        MenuViaje.MostrarAviso("¡Has derrotado al jefe final!");
        Destroy(gameObject, 2.5f);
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

    // ------------------------------------------------------------ Utilidades

    private void MirarHacia(float direccionX)
    {
        if (Mathf.Abs(direccionX) < 0.01f)
            return;

        mirandoDerecha = direccionX > 0f;
        spriteRenderer.flipX = spriteMiraIzquierda ? mirandoDerecha : !mirandoDerecha;
    }

    private bool HayPiso(float direccion)
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(direccion * distanciaBorde, 0.2f);
        return Golpea(origen, Vector2.down, 0.7f);
    }

    private bool HayPared(float direccion)
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(0f, 0.8f);
        return Golpea(origen, new Vector2(direccion, 0f), distanciaBorde + 0.2f);
    }

    // Lanza un rayo y devuelve true si toca algo sólido que no sea el propio jefe ni el jugador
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

    // ------------------------------------------------------------ Barra de vida

    private void CrearBarra()
    {
        if (canvasBarra != null)
            return;

        canvasBarra = new GameObject("BarraDelJefe");
        Canvas canvas = canvasBarra.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        // Borde y fondo
        RectTransform borde = NuevoRect("Borde", canvasBarra.transform, new Color(0.55f, 0.1f, 0.1f, 1f));
        borde.anchorMin = borde.anchorMax = borde.pivot = new Vector2(0.5f, 0f);
        borde.anchoredPosition = new Vector2(0f, 38f);
        borde.sizeDelta = new Vector2(648f, 34f);

        RectTransform fondo = NuevoRect("Fondo", borde, new Color(0.06f, 0.02f, 0.03f, 0.95f));
        fondo.anchorMin = Vector2.zero;
        fondo.anchorMax = Vector2.one;
        fondo.offsetMin = new Vector2(3f, 3f);
        fondo.offsetMax = new Vector2(-3f, -3f);

        relleno = NuevoRect("Relleno", fondo, new Color(0.85f, 0.1f, 0.12f, 1f));
        relleno.anchorMin = Vector2.zero;
        relleno.anchorMax = Vector2.one;
        relleno.offsetMin = relleno.offsetMax = Vector2.zero;

        // Nombre del jefe
        GameObject textoGo = new GameObject("Nombre", typeof(RectTransform));
        textoGo.transform.SetParent(borde, false);
        Text texto = textoGo.AddComponent<Text>();
        texto.font = FuenteTitulos();
        texto.text = nombreJefe;
        texto.fontSize = 24;
        texto.alignment = TextAnchor.LowerCenter;
        texto.color = new Color(1f, 0.82f, 0.65f);
        texto.raycastTarget = false;
        RectTransform rectTexto = texto.rectTransform;
        rectTexto.anchorMin = rectTexto.anchorMax = new Vector2(0.5f, 1f);
        rectTexto.pivot = new Vector2(0.5f, 0f);
        rectTexto.anchoredPosition = new Vector2(0f, 4f);
        rectTexto.sizeDelta = new Vector2(648f, 34f);

        ActualizarBarra();
    }

    private static RectTransform NuevoRect(string nombre, Transform padre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        Image imagen = go.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen.rectTransform;
    }

    private static Font FuenteTitulos()
    {
        Font fuente = Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Georgia", "Times New Roman" }, 24);
        return fuente != null ? fuente : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private void ActualizarBarra()
    {
        if (relleno == null)
            return;

        relleno.anchorMax = new Vector2(Mathf.Clamp01(vidaActual / vidaMaxima), 1f);
    }

    private void QuitarBarra()
    {
        if (canvasBarra != null)
        {
            Destroy(canvasBarra);
            canvasBarra = null;
            relleno = null;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);

        float direccion = mirandoDerecha ? 1f : -1f;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + new Vector3(direccion * centroGolpe.x, centroGolpe.y, 0f), radioGolpe);
    }
}
