using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Jump : MonoBehaviour
{
    [Header("Configuración del salto")]
    [SerializeField] private float fuerzaSalto = 5f;

    [Header("Doble salto")]
    [SerializeField] private int saltosMaximos = 2;

    private Rigidbody2D rb;
    private Animator anim; // 1. Referencia al Animator
    private Collider2D miCollider;
    private Collider2D plataformaActual; // Plataforma de un solo sentido sobre la que está parado
    private int saltosRestantes;
    private bool enSuelo;
    private bool contactoSueloEstePaso;

    [Header("Bajar de plataformas")]
    [SerializeField] private float tiempoAtravesar = 0.35f; // Segundos que ignora la plataforma al presionar S

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>(); // 2. Obtener el componente Animator
        miCollider = GetComponent<Collider2D>();

        if (rb == null)
        {
            Debug.LogError("Jump necesita un Rigidbody2D en el mismo GameObject.");
        }
        else
        {
            // Si el cuerpo se "duerme" parado, Unity deja de avisar de los contactos con el suelo
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
        }

        if (anim == null)
        {
            Debug.LogError("Jump necesita un Animator en el mismo GameObject.");
        }

        saltosRestantes = saltosMaximos;
    }

    private void Update()
    {
        if (Keyboard.current == null || Time.timeScale == 0f)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            IntentarSaltar();
        }

        // Tecla S o flecha abajo -> bajar atravesando la plataforma
        if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame)
        {
            if (plataformaActual != null && miCollider != null)
            {
                StartCoroutine(AtravesarPlataforma(plataformaActual));
            }
        }
    }

    private IEnumerator AtravesarPlataforma(Collider2D plataforma)
    {
        plataformaActual = null;
        Physics2D.IgnoreCollision(miCollider, plataforma, true);

        yield return new WaitForSeconds(tiempoAtravesar);

        if (plataforma != null)
        {
            Physics2D.IgnoreCollision(miCollider, plataforma, false);
        }
    }

    private void FixedUpdate()
    {
        // Los contactos con el suelo se anotan durante la física del paso anterior
        bool ahoraEnSuelo = contactoSueloEstePaso;
        contactoSueloEstePaso = false;

        if (ahoraEnSuelo == enSuelo)
            return;

        enSuelo = ahoraEnSuelo;

        if (enSuelo)
        {
            saltosRestantes = saltosMaximos;
        }

        if (anim != null)
        {
            if (enSuelo)
            {
                anim.ResetTrigger("DobleSalto");
            }
            anim.SetBool("isGrounded", enSuelo);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        RevisarContactos(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        RevisarContactos(collision);
    }

    // Cuenta como "en el suelo" cualquier contacto por debajo, aunque al mismo tiempo roce paredes u otras piezas
    private void RevisarContactos(Collision2D collision)
    {
        // Mientras sube (justo después de saltar) no cuenta como suelo
        if (rb.linearVelocity.y > 0.1f)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                contactoSueloEstePaso = true;

                // Recuerda la plataforma de un solo sentido que tiene debajo de los pies
                if (collision.collider.GetComponent<PlatformEffector2D>() != null)
                {
                    plataformaActual = collision.collider;
                }
                return;
            }
        }
    }

    // Lo usa la escalada: agarrarse a una escalera devuelve los saltos
    public void RestablecerSaltos()
    {
        saltosRestantes = saltosMaximos;
    }

    private void IntentarSaltar()
    {
        if (saltosRestantes <= 0)
            return;

        Saltar();
        saltosRestantes--;
    }

    private void Saltar()
    {
        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            fuerzaSalto * EscalaPorMapa.FactorMovimiento
        );

        // Ya no está en el suelo: evita que un contacto del paso anterior lo marque de nuevo
        enSuelo = false;
        contactoSueloEstePaso = false;

        // 3. Avisar al Animator que estamos en el aire
        if (anim != null)
        {
            anim.SetBool("isGrounded", false);

            // Si ya se usó un salto antes, este es el doble salto
            if (saltosRestantes < saltosMaximos)
            {
                anim.SetTrigger("DobleSalto");
            }
            else
            {
                // Reinicia la animación desde el frame 0
                anim.Play("Jump", 0, 0f);
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider == plataformaActual)
        {
            plataformaActual = null;
        }
    }
}