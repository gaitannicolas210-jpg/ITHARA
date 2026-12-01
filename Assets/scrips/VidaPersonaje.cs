using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VidaPersonaje : MonoBehaviour
{
    // Cómo murió: decide qué animación de muerte se muestra
    public enum TipoMuerte { Normal, Acido, Fuego, Vacio }

    [Header("Configuración de Vida")]
    public float vidaMaxima = 100f;
    private float vidaActual;

    [Header("Inmunidad y Retroceso")]
    [SerializeField] private float tiempoInmunidad = 1f;
    [SerializeField] private float velocidadEmpuje = 4f;    // Qué tan rápido lo empuja hacia atrás
    [SerializeField] private float elevacionEmpuje = 0.5f;  // Un levantón mínimo para que no se arrastre por el suelo
    [SerializeField] private float duracionEmpuje = 0.2f;   // Tiempo que el jugador pierde el control

    private bool esInmune = false;
    private bool estaEnKnockback = false;

    [Header("Reaparición")]
    [SerializeField] private Transform puntoReaparicion; // Opcional: si se deja vacío, reaparece donde empezó
    [SerializeField] private float tiempoReaparicion = 1f; // Segundos que se queda la pantalla en negro
    [SerializeField] private float duracionFundido = 0.8f;
    [SerializeField] private bool reiniciarEscena = true;  // true: recarga la escena como una partida nueva
    [SerializeField] private float duracionAnimacionMuerte = 1f; // Segundos que se ve la animación de muerte antes de oscurecer la pantalla

    private Vector3 posicionInicial;
    private bool estaMuerto = false;

    [Header("Caída al vacío")]
    [SerializeField] private float limiteCaidaY = -8f; // Si el personaje baja de esta altura vuelve al inicio

    [Header("Referencia a la Barra")]
    public BarraDeVida barraDeVida;
    private Rigidbody2D rb;
    private Animator anim;
    private RigidbodyConstraints2D restriccionesOriginales;
    private float gravedadInicial = 1f;
    private readonly List<MonoBehaviour> controlesBloqueados = new List<MonoBehaviour>();

    // Propiedad pública para que tu script de movimiento pueda saber si el personaje está en retroceso
    // También bloquea el movimiento mientras el personaje está muerto esperando reaparecer
    public bool EstaEnKnockback => estaEnKnockback || estaMuerto;

    public bool EstaMuerto => estaMuerto;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        if (rb != null)
        {
            restriccionesOriginales = rb.constraints;
            gravedadInicial = rb.gravityScale;
        }

        // Si no se asignó la barra en el Inspector, la busca entre los hijos del personaje
        if (barraDeVida == null)
        {
            barraDeVida = GetComponentInChildren<BarraDeVida>();
        }
    }

    void Start()
    {
        posicionInicial = transform.position;

        // Si ya se descubrió un punto de viaje (checkpoint), la partida continúa desde ahí aunque la escena se haya recargado
        if (SistemaCheckpoint.TienePunto)
        {
            transform.position = SistemaCheckpoint.Posicion;
            posicionInicial = SistemaCheckpoint.Posicion;

            Camera camara = Camera.main;
            if (camara != null)
            {
                camara.transform.position = new Vector3(SistemaCheckpoint.Posicion.x, SistemaCheckpoint.Posicion.y, camara.transform.position.z);
            }
        }

        vidaActual = vidaMaxima;
        if (barraDeVida != null)
        {
            barraDeVida.InicializarBarraDeVida(vidaMaxima);
            barraDeVida.ActualizarVidaVisual(vidaActual);
        }
    }

    void Update()
    {
        if (!estaMuerto && transform.position.y < limiteCaidaY)
        {
            // Caer al vacío cuenta como morir
            vidaActual = 0f;
            if (barraDeVida != null)
            {
                barraDeVida.ActualizarVidaVisual(vidaActual);
            }
            Muriendo(TipoMuerte.Vacio);
        }
    }

    // tipoSiMuere: la animación de muerte que se usa si este golpe acaba con la vida (por ejemplo, Fuego)
    public void RecibirDanoConRetroceso(float cantidadDano, Vector2 posicionTrampa, TipoMuerte tipoSiMuere = TipoMuerte.Normal)
    {
        if (esInmune || estaMuerto) return;

        vidaActual -= cantidadDano;
        vidaActual = Mathf.Clamp(vidaActual, 0, vidaMaxima);

        if (barraDeVida != null)
        {
            barraDeVida.ActualizarVidaVisual(vidaActual);
        }

        if (vidaActual <= 0)
        {
            Muriendo(tipoSiMuere);
            return;
        }

        // Inicia el proceso de empuje bloqueando los controles del teclado
        StartCoroutine(CoKnockback(posicionTrampa));
        StartCoroutine(CoInmunidad());
    }

    // Muerte instantánea (por ejemplo, al tocar el ácido)
    public void Matar(TipoMuerte tipo = TipoMuerte.Normal)
    {
        if (estaMuerto)
            return;

        vidaActual = 0f;
        if (barraDeVida != null)
        {
            barraDeVida.ActualizarVidaVisual(vidaActual);
        }
        Muriendo(tipo);
    }

    public void RecibirDano(float cantidadDano)
    {
        RecibirDanoConRetroceso(cantidadDano, transform.position + Vector3.right);
    }

    private IEnumerator CoKnockback(Vector2 posicionTrampa)
    {
        estaEnKnockback = true;

        if (rb != null)
        {
            // Detecta la dirección: si la trampa está a la derecha, empuja a la izquierda (-1), si no, a la derecha (1)
            float direccionHorizontal = transform.position.x < posicionTrampa.x ? -1f : 1f;

            // Limpia la velocidad anterior por completo
            rb.linearVelocity = Vector2.zero;

            // Empuje suave hacia atrás: se fija la velocidad directamente (no depende de la masa)
            rb.linearVelocity = new Vector2(direccionHorizontal * velocidadEmpuje, elevacionEmpuje);
        }

        // Espera una fracción de segundo manteniendo el teclado bloqueado para que el Rigidbody se mueva libremente
        yield return new WaitForSeconds(duracionEmpuje);

        // Frena el empuje al terminar para que no siga deslizándose
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        estaEnKnockback = false;
    }

    private IEnumerator CoInmunidad()
    {
        esInmune = true;
        yield return new WaitForSeconds(tiempoInmunidad);
        esInmune = false;
    }

    void Muriendo(TipoMuerte tipo)
    {
        Debug.Log("¡El personaje ha muerto!");
        StartCoroutine(CoReaparecer(tipo));
    }

    // ------------------------------------------------------------ Muerte y reaparición

    private static string TriggerDeMuerte(TipoMuerte tipo)
    {
        switch (tipo)
        {
            case TipoMuerte.Acido: return "MorirAcido";
            case TipoMuerte.Fuego: return "MorirFuego";
            default: return "Morir";
        }
    }

    private bool AnimatorTiene(string parametro)
    {
        if (anim == null || anim.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == parametro)
                return true;
        }
        return false;
    }

    // Desactiva el resto de scripts del personaje (movimiento, salto, golpe, dash...) para que no pisen la animación de muerte
    private void BloquearControles()
    {
        controlesBloqueados.Clear();
        foreach (MonoBehaviour script in GetComponents<MonoBehaviour>())
        {
            if (script == this || !script.enabled)
                continue;

            script.enabled = false;
            controlesBloqueados.Add(script);
        }
    }

    private void RestaurarControles()
    {
        foreach (MonoBehaviour script in controlesBloqueados)
        {
            if (script != null)
            {
                script.enabled = true;
            }
        }
        controlesBloqueados.Clear();
    }

    private IEnumerator CoReaparecer(TipoMuerte tipo)
    {
        estaMuerto = true;
        BloquearControles();

        string trigger = TriggerDeMuerte(tipo);
        bool conAnimacion = tipo != TipoMuerte.Vacio && AnimatorTiene(trigger);

        if (rb != null)
        {
            if (conAnimacion)
            {
                // Se queda donde murió, pero puede terminar de caer al suelo mientras se ve la animación
                // (si murió trepando una escalera, la gravedad estaba apagada: se vuelve a encender)
                rb.gravityScale = gravedadInicial;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false; // Congela al personaje mientras la pantalla se oscurece
            }
        }

        if (conAnimacion)
        {
            anim.SetTrigger(trigger);
            yield return new WaitForSeconds(duracionAnimacionMuerte);

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }
        }

        // Opción 1: recargar la escena completa (enemigos, monedas, todo desde cero)
        if (reiniciarEscena)
        {
            FundidoPantalla.Instancia.ReiniciarEscena(duracionFundido, tiempoReaparicion);
            yield break;
        }

        // Opción 2: solo oscurecer y reaparecer en el punto inicial
        yield return FundidoPantalla.Instancia.Fundir(1f, duracionFundido);
        yield return new WaitForSecondsRealtime(tiempoReaparicion);

        // Lo lleva al punto de reaparición (o a donde empezó) y le quita la velocidad que tuviera
        if (SistemaCheckpoint.TienePunto)
        {
            transform.position = SistemaCheckpoint.Posicion;
        }
        else
        {
            transform.position = puntoReaparicion != null ? puntoReaparicion.position : posicionInicial;
        }
        if (rb != null)
        {
            rb.constraints = restriccionesOriginales;
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
        }

        // Vuelve a la animación normal y devuelve el control al jugador
        if (AnimatorTiene("Revivir"))
        {
            anim.SetTrigger("Revivir");
        }
        RestaurarControles();

        // Restaura la vida y la barra
        vidaActual = vidaMaxima;
        if (barraDeVida != null)
        {
            barraDeVida.ActualizarVidaVisual(vidaActual);
        }

        estaMuerto = false;
        Debug.Log("¡El personaje reapareció!");

        yield return FundidoPantalla.Instancia.Fundir(0f, duracionFundido);

        // Un momento de inmunidad para que no reciba daño justo al reaparecer
        StartCoroutine(CoInmunidad());
    }
}
