using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Se agrega solo al jugador cuando recoge el arma (ver ArmaRecogible).
// Dispara con la tecla L o el clic derecho (el clic izquierdo y J siguen siendo el golpe).
// Mientras dispara muestra las imágenes del personaje apuntando con el rifle encima del personaje normal.
public class ArmaJugador : MonoBehaviour
{
    private const float PixelesCelda = 64f; // Cada imagen de la hoja ocupa una celda de 64 x 64

    // Se conserva aunque la escena se recargue al morir, para no perder el arma
    public static bool YaTiene { get; private set; }
    private static Sprite[] framesGuardados;

    [Header("Disparo")]
    [SerializeField] private float dano = 20f;
    [SerializeField] private float velocidadBala = 16f;
    [SerializeField] private float cadencia = 0.18f;      // Segundos entre disparo y disparo
    [SerializeField] private float duracionPose = 0.6f;   // Cuánto se queda apuntando después del último disparo

    [Header("Cañón (desde el centro del cuerpo, en unidades del sprite)")]
    [SerializeField] private Vector2 posicionCanon = new Vector2(0.26f, 0.06f);

    // Posición de cada imagen dentro de la hoja del personaje con el rifle
    private const int FrameApuntar = 3;
    private const int FrameRetroceso = 4;
    private const int FrameFogonazo = 5;

    private SpriteRenderer spriteRenderer;
    private SpriteRenderer superpuesto;
    private VidaPersonaje vida;
    private Sprite[] frames;
    private float proximoDisparo;
    private float ultimoDisparo = -100f;
    private bool jugadorOculto;

    // ------------------------------------------------------------ Equipar

    public static ArmaJugador Equipar(GameObject jugador, Sprite[] framesDisparo)
    {
        YaTiene = true;
        framesGuardados = framesDisparo;

        ArmaJugador arma = jugador.GetComponent<ArmaJugador>();
        if (arma == null)
        {
            arma = jugador.AddComponent<ArmaJugador>();
        }
        arma.frames = framesDisparo;
        return arma;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        YaTiene = false;
        framesGuardados = null;
    }

    // Se usa al empezar una partida nueva desde el menú de inicio: el jugador pierde el arma
    public static void Olvidar()
    {
        Reiniciar();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    // Al reaparecer (la escena se recarga) el jugador vuelve a tener el arma
    private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (!YaTiene)
            return;

        VidaPersonaje jugador = FindAnyObjectByType<VidaPersonaje>();
        if (jugador != null)
        {
            Equipar(jugador.gameObject, framesGuardados);
        }
    }

    // ------------------------------------------------------------ Ciclo de vida

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        vida = GetComponent<VidaPersonaje>();

        GameObject go = new GameObject("AK47 (disparo)");
        go.transform.SetParent(transform, false);

        superpuesto = go.AddComponent<SpriteRenderer>();
        superpuesto.enabled = false;
        if (spriteRenderer != null)
        {
            superpuesto.sharedMaterial = spriteRenderer.sharedMaterial;
            superpuesto.sortingLayerID = spriteRenderer.sortingLayerID;
            superpuesto.sortingOrder = spriteRenderer.sortingOrder + 1;
        }
    }

    private void OnDisable()
    {
        if (superpuesto != null)
        {
            superpuesto.enabled = false;
        }
        MostrarJugador();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || frames == null || frames.Length == 0)
            return;

        if (vida != null && vida.EstaEnKnockback)
            return;

        bool teclado = Keyboard.current != null && Keyboard.current.lKey.isPressed;
        bool raton = Mouse.current != null && Mouse.current.rightButton.isPressed;

        if ((teclado || raton) && Time.time >= proximoDisparo)
        {
            Disparar();
        }
    }

    private void Disparar()
    {
        proximoDisparo = Time.time + cadencia;
        ultimoDisparo = Time.time;

        // El sprite del personaje mira a la izquierda y el objeto tiene escala X negativa:
        // por eso se calcula el cañón en coordenadas locales y se convierte al mundo.
        bool volteado = spriteRenderer != null && spriteRenderer.flipX;
        Vector3 local = new Vector3(volteado ? posicionCanon.x : -posicionCanon.x, posicionCanon.y, 0f);
        Vector3 canon = transform.TransformPoint(local);

        float direccion = Mathf.Sign(canon.x - transform.position.x);
        if (direccion == 0f)
        {
            direccion = 1f;
        }

        BalaJugador.Crear(canon, new Vector2(direccion, 0f), velocidadBala, dano,
            spriteRenderer != null ? spriteRenderer.sharedMaterial : null);
    }

    private void LateUpdate()
    {
        float t = Time.time - ultimoDisparo;
        bool apuntando = frames != null && frames.Length > 0 && t >= 0f && t < duracionPose;

        if (!apuntando)
        {
            superpuesto.enabled = false;
            MostrarJugador();
            return;
        }

        int indice = t < 0.06f ? FrameFogonazo : (t < 0.14f ? FrameRetroceso : FrameApuntar);
        Sprite sprite = frames[Mathf.Min(indice, frames.Length - 1)];

        superpuesto.sprite = sprite;
        superpuesto.flipX = spriteRenderer != null && spriteRenderer.flipX;
        superpuesto.transform.localPosition = DesvioDeCelda(sprite, superpuesto.flipX);
        superpuesto.enabled = true;

        // Se esconde el personaje normal para que no se vean dos cuerpos
        if (spriteRenderer != null && spriteRenderer.enabled)
        {
            spriteRenderer.enabled = false;
            jugadorOculto = true;
        }
    }

    // Las imágenes vienen recortadas al contenido y cada una tiene un ancho distinto (el rifle se estira).
    // Se mueve la imagen para que el centro de su celda de 64 x 64 quede sobre el cuerpo y no "baile" entre frames.
    private static Vector3 DesvioDeCelda(Sprite sprite, bool volteado)
    {
        Rect r = sprite.rect;
        Vector2 pivote = r.position + sprite.pivot;
        Vector2 centroCelda = new Vector2(
            (Mathf.Floor(r.center.x / PixelesCelda) + 0.5f) * PixelesCelda,
            (Mathf.Floor(r.center.y / PixelesCelda) + 0.5f) * PixelesCelda);

        Vector2 desvio = (pivote - centroCelda) / sprite.pixelsPerUnit;
        if (volteado)
        {
            desvio.x = -desvio.x;
        }
        return new Vector3(desvio.x, desvio.y, 0f);
    }

    private void MostrarJugador()
    {
        if (jugadorOculto && spriteRenderer != null)
        {
            spriteRenderer.enabled = true;
        }
        jugadorOculto = false;
    }
}
