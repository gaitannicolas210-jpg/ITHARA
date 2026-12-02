using UnityEngine;

// Fisura roja que aparece al derrotar al jefe de un nivel: al tocarla, lleva al siguiente nivel
public class PortalHistoria : MonoBehaviour
{
    private Historia historia;
    private int nivel;
    private Vector3 escalaBase;
    private float activoDesde;

    public void Configurar(Historia h, int n)
    {
        historia = h;
        nivel = n;
        escalaBase = transform.localScale;
        activoDesde = Time.unscaledTime + 1.5f; // Si el jefe cae encima del jugador, no lo lleva sin querer
    }

    private void Update()
    {
        float pulso = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f);
        transform.localScale = new Vector3(escalaBase.x * pulso, escalaBase.y * (2f - pulso), 1f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (historia != null && Time.unscaledTime >= activoDesde && other.GetComponentInParent<VidaPersonaje>() != null)
        {
            historia.CruzarPortal(nivel);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        OnTriggerEnter2D(other);
    }
}
