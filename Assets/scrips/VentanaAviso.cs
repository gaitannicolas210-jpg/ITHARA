using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Ventana de advertencia en el centro de la pantalla: detiene el juego hasta que el jugador pulsa ENTER o hace clic en el botón.
// Uso: VentanaAviso.Mostrar("ÁCIDO", "texto...");  Se crea sola la primera vez.
public class VentanaAviso : MonoBehaviour
{
    private static VentanaAviso instancia;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        instancia = null;
    }

    public static bool EstaAbierta => instancia != null && instancia.abierta;

    // id: si se indica, la ventana solo sale una vez por partida (se guarda en Habilidades). Devuelve false si ya se había mostrado.
    public static bool Mostrar(string titulo, string texto, string id = null)
    {
        if (id != null && Habilidades.YaAvisado(id))
            return false;

        if (EstaAbierta)
            return false;

        if (id != null)
        {
            Habilidades.MarcarAvisado(id);
        }

        if (instancia == null)
        {
            GameObject go = new GameObject("Ventana de aviso");
            instancia = go.AddComponent<VentanaAviso>();
            instancia.Crear();
        }

        instancia.Abrir(titulo, texto);
        return true;
    }

    private GameObject panel;
    private Text textoTitulo;
    private Text textoCuerpo;
    private RectTransform botonRect;
    private bool abierta;
    private float escalaTiempoAnterior = 1f;

    private void Crear()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;

        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        Font fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(transform, false);
        RectTransform rp = panel.GetComponent<RectTransform>();
        rp.anchorMin = Vector2.zero;
        rp.anchorMax = Vector2.one;
        rp.offsetMin = rp.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f); // Oscurece todo el juego

        RectTransform borde = Caja("Borde", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(980f, 560f), Vector2.zero,
            new Color(0.85f, 0.2f, 0.15f, 1f));
        RectTransform placa = Caja("Placa", borde, new Vector2(0.5f, 0.5f), new Vector2(972f, 552f), Vector2.zero,
            new Color(0.08f, 0.03f, 0.05f, 0.98f));

        textoTitulo = NuevoTexto("Titulo", placa, fuente, 54, FontStyle.Bold, new Color(1f, 0.45f, 0.35f),
            new Vector2(0f, 0.74f), new Vector2(1f, 1f));
        textoCuerpo = NuevoTexto("Cuerpo", placa, fuente, 36, FontStyle.Normal, Color.white,
            new Vector2(0f, 0.26f), new Vector2(1f, 0.76f));

        RectTransform botonBorde = Caja("Boton borde", placa, new Vector2(0.5f, 0f), new Vector2(430f, 80f), new Vector2(0f, 38f),
            new Color(0.85f, 0.2f, 0.15f, 1f));
        botonRect = Caja("Boton", botonBorde, new Vector2(0.5f, 0.5f), new Vector2(422f, 72f), Vector2.zero,
            new Color(0.2f, 0.05f, 0.07f, 1f));
        Text etiqueta = NuevoTexto("Etiqueta", botonRect, fuente, 32, FontStyle.Bold, Color.white, Vector2.zero, Vector2.one);
        etiqueta.text = "ENTENDIDO  [ENTER]";

        panel.SetActive(false);
    }

    private static RectTransform Caja(string nombre, Transform padre, Vector2 ancla, Vector2 tamano, Vector2 posicion, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = ancla;
        r.pivot = ancla;
        r.sizeDelta = tamano;
        r.anchoredPosition = posicion;
        go.GetComponent<Image>().color = color;
        go.GetComponent<Image>().raycastTarget = false;
        return r;
    }

    private static Text NuevoTexto(string nombre, Transform padre, Font fuente, int tamano, FontStyle estilo, Color color,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.offsetMin = new Vector2(30f, 6f);
        r.offsetMax = new Vector2(-30f, -6f);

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

    private void Abrir(string titulo, string texto)
    {
        textoTitulo.text = titulo;
        textoCuerpo.text = texto;
        panel.SetActive(true);
        abierta = true;

        escalaTiempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f; // El juego se detiene mientras se lee
    }

    private void Cerrar()
    {
        panel.SetActive(false);
        abierta = false;
        Time.timeScale = escalaTiempoAnterior;
    }

    private void Update()
    {
        if (!abierta)
            return;

        bool enter = Keyboard.current != null
            && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);

        bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
            && RectTransformUtility.RectangleContainsScreenPoint(botonRect, Mouse.current.position.ReadValue(), null);

        if (enter || clic)
        {
            Cerrar();
        }
    }

    private void OnDestroy()
    {
        // Si la escena se recarga con la ventana abierta, el juego no debe quedar detenido
        if (abierta)
        {
            Time.timeScale = 1f;
        }
        if (instancia == this)
        {
            instancia = null;
        }
    }
}
