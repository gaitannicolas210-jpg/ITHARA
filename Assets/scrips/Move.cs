using UnityEngine;
using UnityEngine.InputSystem;

public class Move : MonoBehaviour
{
    [SerializeField] private float velocidadMovimiento = 5f;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator anim; // 1. Referencia al Animator
    private VidaPersonaje vida; // Para no pisar el empuje cuando recibe daño
    private Escalada escalada;  // Para no mover al personaje de lado mientras trepa
    private float movimiento;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>(); // 2. Obtener el componente Animator
        vida = GetComponent<VidaPersonaje>();
        escalada = GetComponent<Escalada>();

        if (rb == null)
        {
            Debug.LogError("Move necesita un Rigidbody2D en el mismo GameObject.");
        }

        if (spriteRenderer == null)
        {
            Debug.LogError("Move necesita un SpriteRenderer en el mismo GameObject.");
        }

        if (anim == null)
        {
            Debug.LogError("Move necesita un Animator en el mismo GameObject.");
        }
    }

    private void Update()
    {
        if (Keyboard.current == null || Time.timeScale == 0f)
            return;

        movimiento = 0f;

        // Movimiento hacia la derecha
        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
        {
            movimiento = 1f;
        }
        // Movimiento hacia la izquierda
        else if (Keyboard.current.aKey.isPressed ||
                 Keyboard.current.leftArrowKey.isPressed)
        {
            movimiento = -1f;
        }

        // 3. ENVIAR LA VELOCIDAD AL ANIMATOR (Activa la transición a Caminar)
        if (anim != null)
        {
            anim.SetFloat("Speed", Mathf.Abs(movimiento));
        }

        // Girar el personaje
        if (movimiento > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (movimiento < 0)
        {
            spriteRenderer.flipX = true;
        }
    }

    private void FixedUpdate()
    {
        if (rb == null)
            return;

        // Mientras lo empujan por un golpe, el movimiento normal no debe cancelar el empuje
        if (vida != null && vida.EstaEnKnockback)
            return;

        // Mientras trepa, la escalada controla la velocidad
        if (escalada != null && escalada.EstaEscalando)
            return;

        rb.linearVelocity = new Vector2(
            movimiento * velocidadMovimiento * EscalaPorMapa.FactorMovimiento,
            rb.linearVelocity.y
        );
    }
}