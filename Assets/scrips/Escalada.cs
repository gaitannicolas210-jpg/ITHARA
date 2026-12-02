using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Permite al jugador trepar escaleras: W o flecha arriba para subir, S o flecha abajo para bajar,
// espacio para soltarse y saltar.
public class Escalada : MonoBehaviour
{
    [Header("Escalada")]
    [SerializeField] private float velocidadEscalada = 3f;

    // Al llegar arriba los pies quedan esta distancia sobre el piso (más que el margen de contacto de la física)
    private const float MargenSobrePiso = 0.03f;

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

    private Collider2D miCollider;
    // Llegó arriba con W apretado: no se vuelve a agarrar hasta soltar la tecla (si no, sube y baja sin parar en la cima)
    private bool esperarSoltarArriba;
    private float ultimaY;
    private int pasosSinAvanzar;

    public bool EstaEscalando => escalando;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        move = GetComponent<Move>();
        salto = GetComponent<Jump>();
        vida = GetComponent<VidaPersonaje>();
        miCollider = GetComponent<Collider2D>();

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

        if (entradaVertical <= 0f)
        {
            esperarSoltarArriba = false;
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

        // Llegó a la parte más alta de la escalera: se suelta, queda parado arriba y se apaga la animación de subir
        if (entradaVertical > 0f)
        {
            Escalera e = PrimeraEscalera();
            if (e != null && EnLaCima(e))
            {
                Salir(true, true);
                esperarSoltarArriba = true;
                return;
            }
        }

        rb.linearVelocity = new Vector2(0f, entradaVertical * velocidadEscalada * EscalaPorMapa.FactorMovimiento);

        // Si algo lo frena (un techo, por ejemplo) aunque se apriete la tecla, no avanza: la animación se queda quieta
        if (entradaVertical != 0f && Mathf.Abs(rb.position.y - ultimaY) < 0.001f)
        {
            pasosSinAvanzar++;
        }
        else
        {
            pasosSinAvanzar = 0;
        }
        ultimaY = rb.position.y;
        bool avanzando = entradaVertical != 0f && pasosSinAvanzar < 3;

        // Congela la pose cuando está quieto (o trabado) en la escalera
        if (anim != null)
        {
            anim.speed = avanzando ? 1f : 0f;
        }
    }

    // true si los pies ya llegaron al borde de arriba de la escalera, o si ya están sobre el piso en el que termina
    private bool EnLaCima(Escalera e)
    {
        if (miCollider == null)
            return false;

        Bounds cuerpo = miCollider.bounds;
        float pies = cuerpo.min.y;

        if (pies >= e.Arriba - 0.02f)
            return true;

        // Lejos de la parte de arriba (por ejemplo, un piso intermedio que la escalera atraviesa): se puede seguir subiendo
        if (pies < e.Arriba - cuerpo.size.y)
            return false;

        return HaySueloBajoLosPies(cuerpo.center.x, pies);
    }

    private bool HaySueloBajoLosPies(float x, float pies)
    {
        RaycastHit2D[] golpes = Physics2D.RaycastAll(new Vector2(x, pies + 0.05f), Vector2.down, 0.15f);
        foreach (RaycastHit2D golpe in golpes)
        {
            // Si el rayo empezó dentro del piso (todavía lo está atravesando desde abajo), aún no llegó
            if (!EsPiso(golpe))
                continue;

            if (golpe.point.y <= pies + 0.02f)
                return true;
        }
        return false;
    }

    private bool PuedeEmpezar()
    {
        if (escaleras.Count == 0)
            return false;

        if (vida != null && vida.EstaEnKnockback)
            return false;

        if (move != null && !move.enabled)
            return false;

        // Para subir tiene que quedar escalera por encima (si ya está arriba de todo, no se agarra)
        if (entradaVertical > 0f)
        {
            if (esperarSoltarArriba)
                return false;

            Escalera arriba = PrimeraEscalera();
            if (arriba == null || EnLaCima(arriba))
                return false;
        }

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
        pasosSinAvanzar = 0;
        ultimaY = rb.position.y;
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

    // Al llegar arriba, el personaje queda parado sobre la plataforma de la escalera (sin saltar).
    // Se le deja un poco por encima del piso: si quedara rozándolo desde dentro, la plataforma de un solo sentido
    // lo seguiría dejando pasar (venía de abajo) y se caería.
    private void ColocarSobrePlataforma()
    {
        rb.linearVelocity = Vector2.zero;

        if (miCollider == null)
            return;

        Bounds cuerpo = miCollider.bounds;
        if (!BuscarPisoBajoLosPies(cuerpo, out float piso))
            return;

        float subir = piso + MargenSobrePiso - cuerpo.min.y;
        rb.position = new Vector2(rb.position.x, rb.position.y + subir);
    }

    // El piso en el que termina la escalera: la superficie más alta a la altura de los pies
    // (o apenas por encima, si quedaron un poco metidos en ella). Las plataformas que cruzan el cuerpo más arriba no cuentan.
    private bool BuscarPisoBajoLosPies(Bounds cuerpo, out float piso)
    {
        piso = 0f;
        bool encontrado = false;

        float pies = cuerpo.min.y;
        float inicio = pies + cuerpo.size.y * 0.5f;
        RaycastHit2D[] golpes = Physics2D.RaycastAll(new Vector2(cuerpo.center.x, inicio), Vector2.down, inicio - pies + 0.3f);

        foreach (RaycastHit2D golpe in golpes)
        {
            if (!EsPiso(golpe) || golpe.point.y > pies + 0.1f)
                continue;

            if (!encontrado || golpe.point.y > piso)
            {
                piso = golpe.point.y;
                encontrado = true;
            }
        }
        return encontrado;
    }

    private bool EsPiso(RaycastHit2D golpe)
    {
        if (golpe.collider == null || golpe.collider.isTrigger || golpe.collider.attachedRigidbody == rb)
            return false;

        // El rayo empezó dentro de la pieza (la está atravesando) o es una pared
        return golpe.distance > 0f && golpe.normal.y > 0.5f;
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
            bool subiendo = entradaVertical > 0f;
            Salir(true, subiendo);
            esperarSoltarArriba = subiendo;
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
