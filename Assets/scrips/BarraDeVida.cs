using UnityEngine;
using UnityEngine.UI;

public class BarraDeVida : MonoBehaviour
{
    [Header("Posición sobre el personaje")]
    [SerializeField] private float alturaSobreCabeza = 0.55f; // Distancia en unidades del mundo sobre el centro del personaje
    [SerializeField] private float escalaMundo = 0.008f;      // Tamaño de la barra: el Canvas mide 60x20 px, así que ~0.48 x 0.16 unidades

    private Slider miSlider;
    private Image imagenRelleno;
    private Quaternion rotacionInicial;

    void Awake()
    {   
        miSlider = GetComponentInChildren<Slider>();

        // Busca la imagen del objeto llamado "Fill" para controlar su corte exacto
        Transform fillTransform = transform.Find("HpBar/Fill Area/Fill");
        if(fillTransform != null)
        {
            imagenRelleno = fillTransform.GetComponent<Image>();
        }
    }
    
    void Start()
    {
        rotacionInicial = Quaternion.Euler(0, 0, 0); // Guardar la rotación inicial del objeto
    }

    void LateUpdate()
    {
        transform.rotation = rotacionInicial; // Mantener la rotación inicial del objeto

        Transform padre = transform.parent;
        if (padre == null)
            return;

        // Compensa la escala del personaje (incluida la negativa en X) para que la barra
        // siempre tenga el mismo tamaño y no se vea volteada ni deformada
        Vector3 escalaPadre = padre.lossyScale;
        if (!Mathf.Approximately(escalaPadre.x, 0f) && !Mathf.Approximately(escalaPadre.y, 0f))
        {
            transform.localScale = new Vector3(escalaMundo / escalaPadre.x, escalaMundo / escalaPadre.y, 1f);
        }

        // Siempre encima del personaje, siguiéndolo
        transform.position = padre.position + new Vector3(0f, alturaSobreCabeza, 0f);
    }

    public void InicializarBarraDeVida(float vidaMax)
    {
        if(miSlider != null)
        {
            miSlider.maxValue = vidaMax;
            miSlider.value = vidaMax;
        }
        if(imagenRelleno != null)
        {
            imagenRelleno.fillAmount = 1f; // Asegura que la barra esté llena al inicio
        }
    }
    public void ActualizarVidaVisual(float vidaActual)
    {
        if(miSlider != null)
        {
            miSlider.value = vidaActual;
        }
        if(imagenRelleno != null && miSlider != null)
        {
            imagenRelleno.fillAmount = vidaActual / miSlider.maxValue; // Actualiza el relleno de la barra
        }
    }
}
