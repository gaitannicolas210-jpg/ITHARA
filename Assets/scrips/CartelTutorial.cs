using UnityEngine;
using UnityEngine.UI;

// Cartel con los controles en la parte de abajo de la pantalla (no detiene el juego).
// Lo usan las zonas de tutorial (mientras el jugador está dentro) y los avisos temporales (recoger un arma, primera escalera).
// Se crea solo la primera vez que se usa.
public class CartelTutorial : MonoBehaviour
{
    private static CartelTutorial instancia;

    public static CartelTutorial Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("Cartel de tutorial");
                instancia = go.AddComponent<CartelTutorial>();
            }
            return instancia;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        instancia = null;
    }

    private CanvasGroup grupo;
    private Text textoTitulo;
    private Text textoCuerpo;
    private float objetivoAlpha;
    private float tiempoRestante = -1f; // >0: aviso temporal que se apaga solo
    private Object propietario;

    // Muestra el cartel mientras "dueno" lo mantenga (zonas de tutorial)
    public static void Mostrar(Object dueno, string titulo, string texto)
    {
        Instancia.Poner(dueno, titulo, texto, -1f);
    }

    // Lo quita si lo tiene el mismo dueño
    public static void Ocultar(Object dueno)
    {
        if (instancia != null && instancia.propietario == dueno)
        {
            instancia.objetivoAlpha = 0f;
            instancia.propietario = null;
        }
    }

    // Muestra el cartel unos segundos
    public static void MostrarTemporal(string titulo, string texto, float segundos = 7f)
    {
        Instancia.Poner(null, titulo, texto, segundos);
    }

    private void Poner(Object dueno, string titulo, string texto, float segundos)
    {
        CrearInterfaz();
        propietario = dueno;
        textoTitulo.text = titulo;
        textoCuerpo.text = texto;
        objetivoAlpha = 1f;
        tiempoRestante = segundos;
    }

    private void Update()
    {
        if (grupo == null)
            return;

        if (tiempoRestante > 0f)
        {
            tiempoRestante -= Time.unscaledDeltaTime;
            if (tiempoRestante <= 0f)
            {
                objetivoAlpha = 0f;
            }
        }

        grupo.alpha = Mathf.MoveTowards(grupo.alpha, objetivoAlpha, Time.unscaledDeltaTime * 4f);
    }

    private void CrearInterfaz()
    {
        if (grupo != null)
            return;

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;

        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.interactable = false;
        grupo.blocksRaycasts = false;

        Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject borde = new GameObject("Borde", typeof(RectTransform), typeof(Image));
        borde.transform.SetParent(transform, false);
        RectTransform rb = borde.GetComponent<RectTransform>();
        rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0f);
        rb.pivot = new Vector2(0.5f, 0f);
        rb.anchoredPosition = new Vector2(0f, 60f);
        rb.sizeDelta = new Vector2(1010f, 190f);
        borde.GetComponent<Image>().color = new Color(0.85f, 0.2f, 0.15f, 0.95f);

        GameObject placa = new GameObject("Placa", typeof(RectTransform), typeof(Image));
        placa.transform.SetParent(borde.transform, false);
        RectTransform rp = placa.GetComponent<RectTransform>();
        rp.anchorMin = Vector2.zero;
        rp.anchorMax = Vector2.one;
        rp.offsetMin = new Vector2(4f, 4f);
        rp.offsetMax = new Vector2(-4f, -4f);
        placa.GetComponent<Image>().color = new Color(0.06f, 0.03f, 0.05f, 0.92f);

        textoTitulo = NuevoTexto("Titulo", placa.transform, fuente, 34, FontStyle.Bold, new Color(1f, 0.55f, 0.4f),
            new Vector2(0f, 0.62f), new Vector2(1f, 1f));
        textoCuerpo = NuevoTexto("Cuerpo", placa.transform, fuente, 32, FontStyle.Normal, Color.white,
            new Vector2(0f, 0f), new Vector2(1f, 0.64f));
    }

    private static Text NuevoTexto(string nombre, Transform padre, Font fuente, int tamano, FontStyle estilo, Color color,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.offsetMin = new Vector2(24f, 8f);
        r.offsetMax = new Vector2(-24f, -8f);

        Text t = go.GetComponent<Text>();
        t.font = fuente;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
