using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerDash : MonoBehaviour
{
    [Header("Configuración del Dash")]
    [SerializeField] private float fuerzaDash = 15f;
    [SerializeField] private float duracionDash = 0.2f;
    [SerializeField] private float cooldownDash = 1f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Move moveScript; // Para pausar el movimiento normal mientras dasheas
    private Animator anim;

    private bool puedeHacerDash = true;
    private bool estaDasheando;
    private float gravedadOriginal;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        moveScript = GetComponent<Move>();
        anim = GetComponent<Animator>();
        gravedadOriginal = rb.gravityScale;
    }

    private void Update()
    {
        if (Keyboard.current == null || estaDasheando || Time.timeScale == 0f)
            return;

        // El dash se desbloquea en el tutorial
        if (!Habilidades.Tiene(Habilidades.Tipo.Dash))
            return;

        // Tecla Shift Izquierdo -> Dash hacia adelante
        if (Keyboard.current.leftShiftKey.wasPressedThisFrame && puedeHacerDash)
        {
            float direccion = spriteRenderer.flipX ? -1f : 1f;
            StartCoroutine(EjecutarDash(direccion));
        }

        // Tecla Q -> Dash hacia atrás
        if (Keyboard.current.qKey.wasPressedThisFrame && puedeHacerDash)
        {
            float direccion = spriteRenderer.flipX ? 1f : -1f;
            StartCoroutine(EjecutarDash(direccion));
        }
    }

    private IEnumerator EjecutarDash(float direccionX)
    {
        puedeHacerDash = false;
        estaDasheando = true;

        if (anim != null)
        {
            anim.SetTrigger("Dash");
        }

        // Desactivamos el control de movimiento y la gravedad durante el dash
        if (moveScript != null) moveScript.enabled = false;
        rb.gravityScale = 0f;

        // Aplicamos el impulso horizontal
        rb.linearVelocity = new Vector2(direccionX * fuerzaDash * EscalaPorMapa.FactorMovimiento, 0f);

        yield return new WaitForSeconds(duracionDash);

        // Restauramos los valores normales
        rb.gravityScale = gravedadOriginal;
        rb.linearVelocity = Vector2.zero;
        if (moveScript != null) moveScript.enabled = true;

        estaDasheando = false;

        // Tiempo de espera para volver a usarlo
        yield return new WaitForSeconds(cooldownDash);
        puedeHacerDash = true;
    }
}