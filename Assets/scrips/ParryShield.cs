using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class ParryShield : MonoBehaviour
{
    [Header("Configuración")]
    [SerializeField] private float duracionVentanaParry = 0.3f;
    [SerializeField] private float cooldownParry = 1.5f;
    [SerializeField] private float radioAlcance = 1.2f;
    [SerializeField] private LayerMask capaProyectiles;

    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private bool puedeRepeler = true;
    private bool escudoActivo = false;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
    }

    private void Update()
    {
        if (Keyboard.current == null || Time.timeScale == 0f) return;

        // El parry se desbloquea en el tutorial
        if (!Habilidades.Tiene(Habilidades.Tipo.Parry)) return;

        // Tecla E -> Activar repulsión/parry
        if (Keyboard.current.eKey.wasPressedThisFrame && puedeRepeler)
        {
            StartCoroutine(ActivarRepeler());
        }
    }

    private IEnumerator ActivarRepeler()
    {
        puedeRepeler = false;
        escudoActivo = true;

        if (anim != null)
        {
            anim.SetTrigger("Parry");
        }

        // Comprobamos proyectiles en el rango durante la ventana activa
        float tiempo = 0f;
        while (tiempo < duracionVentanaParry)
        {
            DetectarYRepeler();
            tiempo += Time.deltaTime;
            yield return null;
        }

        escudoActivo = false;
        yield return new WaitForSeconds(cooldownParry);
        puedeRepeler = true;
    }

    private void DetectarYRepeler()
    {
        // Busca colliders de proyectiles dentro del círculo
        Collider2D[] proyectiles = Physics2D.OverlapCircleAll(transform.position, radioAlcance * EscalaPorMapa.Factor, capaProyectiles);

        foreach (Collider2D col in proyectiles)
        {
            if (col.TryGetComponent<Projectile>(out var proyectil))
            {
                if (!proyectil.reflejado)
                {
                    // Determinar hacia dónde mira el jugador para devolver el proyectil
                    Vector2 direccionDevuelto = spriteRenderer.flipX ? Vector2.left : Vector2.right;
                    proyectil.Repeler(direccionDevuelto);
                }
            }
        }
    }

    // Dibujar el círculo de repulsión en el editor de Unity
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radioAlcance);
    }
}