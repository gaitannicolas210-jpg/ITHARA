using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Permite al jugador trepar escaleras: W o flecha arriba para subir, S o flecha abajo para bajar,
// espacio para soltarse y saltar.
public class Escalada : MonoBehaviour
{
    [Header("Escalada")]
    [SerializeField] private float velocidadEscalada = 3f;

    private Rigidbody2D rb;
    private Animator anim;
    private Move move;
    private Jump salto;
    private VidaPersonaje vida;

    private bool animatorTieneEscalando;

    private readonly HashSet<Escalera> escaleras = new HashSet<Escalera>();
    private float gravedadOriginal;
    private float entradaVertical;
    private bool escalando;

    public bool EstaEscalando => escalando;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        move = GetComponent<Move>();
        salto = GetComponent<Jump>();
        vida = GetComponent<VidaPersonaje>();

        gravedadOriginal = rb.gravityScale;

        // La animación de escalar usa el parámetro "Escalando" del Animator (si aún no está conectada, se ignora)
        if (anim != null)
        {
            foreach (AnimatorControllerParameter parametro in anim.parameters)
            {
                if (parametro.name == "Escalando")
                {
                    animatorTieneEscalando = true;
                    break;
                }
            }
        }
    }

    private void FijarAnimacionEscalando(bool valor)
    {
        if (animatorTieneEscalando)
        {
            anim.SetBool("Escalando", valor);
        }
    }

    private void Update()
    {
        if (Keyboard.current == null || Time.timeScale == 0f)
            return;

        entradaVertical = 0f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
        {
            entradaVertical += 1f;
        }
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
        {
            entradaVertical -= 1f;
        }

        if (!escalando)
        {
            if (entradaVertical != 0f && PuedeEmpezar())
            {
                Empezar();
            }
        }
        else if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            // Soltarse: el script de salto se encarga del impulso
            Salir(true, false);
        }
    }

    private void FixedUpdate()
    {
        if (!escalando)
            return;

        // Un golpe lo suelta de la escalera
        if (vida != null && vida.EstaEnKnockback)
        {
            Salir(true, false);
            return;
        }

        // El dash desactiva Move y controla la gravedad por su cuenta
        if (move != null && !move.enabled)
        {
            Salir(false, false);
            return;
        }

        rb.linearVelocity = new Vector2(0f, entradaVertical * velocidadEscalada * EscalaPorMapa.FactorMovimiento);

        // Sin animación de escalada todavía: congela la pose cuando está quieto en la escalera
        if (anim != null)
        {
            anim.speed = entradaVertical != 0f ? 1f : 0f;
        }
    }

    private bool PuedeEmpezar()
    {
        if (escaleras.Count == 0)
            return false;

        if (vida != null && vida.EstaEnKnockback)
            return false;

        if (move != null && !move.enabled)
            return false;

        // Para bajar solo se agarra desde la parte de arriba (evita engancharse al pasar caminando por la base)
        if (entradaVertical < 0f)
        {
            Escalera e = PrimeraEscalera();
            if (e == null || transform.position.y <= e.CentroY)
                return false;
        }

        return true;
    }

    private void Empezar()
    {
        escalando = true;
        FijarAnimacionEscalando(true);
        rb.gravityScale = 0f;
        rb.linearVelocity = Vector2.zero;

        // Se centra en la escalera
        Escalera e = PrimeraEscalera();
        if (e != null)
        {
            rb.position = new Vector2(e.CentroX, rb.position.y);
        }

        // Agarrarse a una escalera devuelve los saltos
        if (salto != null)
        {
            salto.RestablecerSaltos();
        }
    }

    private void Salir(bool restaurarGravedad, bool subirAPlataforma)
    {
        escalando = false;
        FijarAnimacionEscalando(false);

        if (restaurarGravedad)
        {
            rb.gravityScale = gravedadOriginal;
        }

        if (anim != null)
        {
            anim.speed = 1f;
        }

        if (subirAPlataforma)
        {
            ColocarSobrePlataforma();
        }
    }

    // Al llegar arriba, el personaje queda parado sobre la plataforma de la escalera (sin saltar)
    private void ColocarSobrePlataforma()
    {
        rb.linearVelocity = Vector2.zero;

        Collider2D miCollider = GetComponent<Collider2D>();
        if (miCollider == null)
            return;

        // Distancia entre el centro del personaje y sus pies
        float pies = transform.position.y - miCollider.bounds.min.y;

        RaycastHit2D[] golpes = Physics2D.RaycastAll(transform.position, Vector2.down, 2f);
        foreach (RaycastHit2D golpe in golpes)
        {
            if (golpe.collider == null || golpe.collider.isTrigger || golpe.collider.gameObject == gameObject)
                continue;

            rb.position = new Vector2(rb.position.x, golpe.point.y + pies + 0.01f);
            return;
        }
    }

    private Escalera PrimeraEscalera()
    {
        foreach (Escalera e in escaleras)
        {
            return e;
        }
        return null;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Escalera e))
        {
            escaleras.Add(e);

            // Primera escalera de la partida: se explica cómo usarla
            if (!Habilidades.YaAvisado("escalera"))
            {
                Habilidades.MarcarAvisado("escalera");
                CartelTutorial.MostrarTemporal("ESCALERA",
                    "W (o flecha arriba) = subir     S (o flecha abajo) = bajar\nESPACIO = soltarte de la escalera", 8f);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent(out Escalera e))
            return;

        escaleras.Remove(e);

        // Salió de la última escalera: si iba subiendo, un pequeño salto lo sube a la plataforma
        if (escalando && escaleras.Count == 0)
        {
            Salir(true, entradaVertical > 0f);
        }
    }

    // Al bajar y tocar el suelo, se suelta de la escalera
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!escalando || entradaVertical >= 0f)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                Salir(true, false);
                return;
            }
        }
    }
}
