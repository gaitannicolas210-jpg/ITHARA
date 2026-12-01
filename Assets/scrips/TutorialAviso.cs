using UnityEngine;

// Zona del tutorial: mientras el jugador está dentro se muestra un cartel con los controles (CartelTutorial).
// Puede desbloquear habilidades al entrar. Necesita un Collider2D con "Is Trigger".
[RequireComponent(typeof(Collider2D))]
public class TutorialAviso : MonoBehaviour
{
    [SerializeField] private string titulo = "";
    [SerializeField, TextArea] private string texto = "";

    [Header("Desbloquea al entrar")]
    [SerializeField] private bool desbloqueaDash;
    [SerializeField] private bool desbloqueaGolpe;
    [SerializeField] private bool desbloqueaParry;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<VidaPersonaje>() == null)
            return;

        if (desbloqueaDash) Habilidades.Desbloquear(Habilidades.Tipo.Dash);
        if (desbloqueaGolpe) Habilidades.Desbloquear(Habilidades.Tipo.Golpe);
        if (desbloqueaParry) Habilidades.Desbloquear(Habilidades.Tipo.Parry);

        CartelTutorial.Mostrar(this, titulo, texto);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<VidaPersonaje>() == null)
            return;

        CartelTutorial.Ocultar(this);
    }

    private void OnDisable()
    {
        CartelTutorial.Ocultar(this);
    }

    private void OnDrawGizmos()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col == null)
            return;

        bool desbloquea = desbloqueaDash || desbloqueaGolpe || desbloqueaParry;
        Gizmos.color = desbloquea ? new Color(0.4f, 1f, 0.4f, 0.8f) : new Color(1f, 0.9f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
