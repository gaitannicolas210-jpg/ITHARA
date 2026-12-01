using UnityEngine;
using UnityEngine.InputSystem;

// Punto de viaje / checkpoint. Al tocarlo se activa y queda como punto de reaparición.
// Estando en él, la tecla F abre el menú para viajar a cualquier otro punto ya descubierto.
// Necesita un Collider2D con "Is Trigger" marcado (el menú GameObject > 2D Object > Punto de viaje lo crea ya listo).
[RequireComponent(typeof(Collider2D))]
public class PuntoDeViaje : MonoBehaviour
{
    [SerializeField] private string nombre = "Punto de viaje"; // Debe ser distinto en cada punto
    [SerializeField] private float alturaAparicion = 0.35f;     // Qué tan arriba del punto aparece el jugador al llegar

    private static Sprite spriteDiamante;

    private Transform luz;
    private SpriteRenderer luzRenderer;
    private bool jugadorCerca;

    public string Nombre => nombre;
    public Vector3 PosicionAparicion => transform.position + Vector3.up * alturaAparicion;
    private bool Activo => SistemaCheckpoint.EstaActivado(nombre);

    private void Start()
    {
        CrearLuz();
    }

    private void Update()
    {
        AnimarLuz();

        if (!jugadorCerca || Time.timeScale == 0f || Keyboard.current == null)
            return;

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            MenuViaje.Abrir(this);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<VidaPersonaje>() == null)
            return;

        jugadorCerca = true;
        Activar();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<VidaPersonaje>() != null)
        {
            jugadorCerca = false;
        }
    }

    private void Activar()
    {
        bool esNuevo = !Activo;
        SistemaCheckpoint.Registrar(nombre, PosicionAparicion);

        if (esNuevo)
        {
            MenuViaje.MostrarAviso("Punto guardado: " + nombre + "\nPresiona F para viajar");
        }
    }

    // ------------------------------------------------------------ Luz del punto (se crea sola, sin imágenes)

    private void CrearLuz()
    {
        if (spriteDiamante == null)
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixeles = new Color[16 * 16];
            for (int i = 0; i < pixeles.Length; i++)
            {
                pixeles[i] = Color.white;
            }
            tex.SetPixels(pixeles);
            tex.Apply();
            spriteDiamante = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        GameObject go = new GameObject("Luz");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, 45f); // Un cuadrado girado es un diamante

        luz = go.transform;
        luzRenderer = go.AddComponent<SpriteRenderer>();
        luzRenderer.sprite = spriteDiamante;
        luzRenderer.sortingOrder = 4;
    }

    private void AnimarLuz()
    {
        if (luz == null)
            return;

        float pulso = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f);
        float tamano = Activo ? 0.3f : 0.22f;
        luz.localScale = Vector3.one * tamano * pulso;

        // Apagado: gris azulado. Descubierto: celeste brillante.
        luzRenderer.color = Activo ? new Color(0.3f, 1f, 1f, 1f) : new Color(0.55f, 0.65f, 0.75f, 0.8f);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 1f, 1f, 0.9f);
        Gizmos.DrawWireSphere(PosicionAparicion, 0.12f);
    }
}
