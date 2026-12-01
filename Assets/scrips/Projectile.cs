using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float velocidad = 8f;
    [SerializeField] private float dano = 20f;
    [SerializeField] private float tiempoDeVida = 4f;

    private Rigidbody2D rb;
    public bool reflejado = false;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        Destroy(gameObject, tiempoDeVida);
    }

    public void Lanzar(Vector2 direccion)
    {
        if (rb != null)
        {
            rb.linearVelocity = direccion.normalized * velocidad;
        }

        float angulo = Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angulo);
    }

    public void Repeler(Vector2 nuevaDireccion, float velocidadExtra = 1.2f)
    {
        reflejado = true;

        if (rb != null)
        {
            // Si la velocidad actual es casi 0, le asignamos una velocidad base por defecto (ej. 8f)
            float velocidadActual = rb.linearVelocity.magnitude;
            float velocidadFinal = (velocidadActual > 0.1f ? velocidadActual : 8f) * velocidadExtra;

            rb.linearVelocity = nuevaDireccion.normalized * velocidadFinal;
        }

        // Rota el sprite para que apunte en la nueva dirección
        float angulo = Mathf.Atan2(nuevaDireccion.y, nuevaDireccion.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, angulo);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!reflejado)
        {
            // Proyectil del enemigo: daña al jugador
            VidaPersonaje vida = other.GetComponentInParent<VidaPersonaje>();
            if (vida != null)
            {
                vida.RecibirDanoConRetroceso(dano, transform.position);
                Destroy(gameObject);
                return;
            }
        }
        else
        {
            // Proyectil devuelto con el parry: daña al enemigo
            Enemigo enemigo = other.GetComponentInParent<Enemigo>();
            if (enemigo != null)
            {
                enemigo.RecibirDano(dano);
                Destroy(gameObject);
                return;
            }

            Acolito acolito = other.GetComponentInParent<Acolito>();
            if (acolito != null)
            {
                acolito.RecibirDano(dano);
                Destroy(gameObject);
                return;
            }

            BossFinal jefe = other.GetComponentInParent<BossFinal>();
            if (jefe != null)
            {
                jefe.RecibirDano(dano);
                Destroy(gameObject);
                return;
            }

            Bestia bestia = other.GetComponentInParent<Bestia>();
            if (bestia != null)
            {
                bestia.RecibirDano(dano);
                Destroy(gameObject);
                return;
            }
        }

        // Ignora otros triggers, al jugador y a los enemigos; se destruye contra el escenario
        if (other.isTrigger)
            return;

        if (other.GetComponentInParent<VidaPersonaje>() != null
            || other.GetComponentInParent<Enemigo>() != null
            || other.GetComponentInParent<Acolito>() != null
            || other.GetComponentInParent<BossFinal>() != null
            || other.GetComponentInParent<Bestia>() != null)
            return;

        Destroy(gameObject);
    }
}
