using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menú de pausa (tecla Esc). Usa la imagen "Menú de pausa" como fondo y le pone encima las zonas que responden:
// los dos sliders de volumen y los botones Reintentar, Ver (abre el mapa grande) y Salir al menú.
// Se maneja con el ratón (clic y arrastrar) o con el teclado (↑ ↓ elegir, ← → mover el slider, Enter aceptar, Esc cerrar).
// Se agrega a la escena con Herramientas > Poner Menú de Pausa.
public class MenuPausa : MonoBehaviour
{
    // Tamaño de la imagen sobre la que se midieron las posiciones (se trabaja en píxeles de esa imagen, "y" medida desde arriba)
    private const float RefAncho = 1672f;
    private const float RefAlto = 941f;

    private const float PistaX0 = 793f;
    private const float PistaX1 = 1140f;
    private const float YMusica = 330f;
    private const float YSonido = 402f;

    private static readonly Color ColorFondoPanel = new Color(0.075f, 0.03f, 0.04f, 1f);
    private static readonly Color ColorBorde = new Color(0.55f, 0.1f, 0.1f, 1f);
    private static readonly Color ColorPista = new Color(0.16f, 0.06f, 0.08f, 1f);
    private static readonly Color ColorRelleno = new Color(0.9f, 0.12f, 0.12f, 1f);
    private static readonly Color ColorPerilla = new Color(1f, 0.8f, 0.6f, 1f);
    private static readonly Color ColorResalte = new Color(1f, 0.55f, 0.45f, 0.2f);

    private struct Zona
    {
        public float x0, y0, x1, y1;

        public Zona(float x0, float y0, float x1, float y1)
        {
            this.x0 = x0;
            this.y0 = y0;
            this.x1 = x1;
            this.y1 = y1;
        }

        public bool Contiene(Vector2 p)
        {
            return p.x >= x0 && p.x <= x1 && p.y >= y0 && p.y <= y1;
        }
    }

    private class Elemento
    {
        public Zona zona;             // Área que responde al ratón
        public Image resalte;         // Brillo cuando está seleccionado
        public Action accion;         // Botones
        public bool esSlider;
        public float yCentro;         // Sliders
        public float valor;
        public Action<float> alCambiar;
        public Image relleno;
        public Image perilla;
        public Image bordePerilla;
    }

    [SerializeField] private Sprite imagenMenu;
    [SerializeField] private string escenaMenuInicio = "MenuInicio"; // Nombre de la escena a la que lleva "Salir al menú"

    // true mientras el menú de pausa está abierto
    public static bool Abierto { get; private set; }

    public static float VolumenMusica { get; private set; } = 0.86f;
    public static float VolumenSonido { get; private set; } = 0.53f;

    private static readonly Dictionary<AudioSource, float> volumenBase = new Dictionary<AudioSource, float>();

    private GameObject panel;
    private RectTransform contenedor;
    private Text textoAviso;
    private readonly List<Elemento> elementos = new List<Elemento>();
    private int seleccion;
    private int arrastrando = -1;
    private int frameApertura = -1;
    private bool otraPausa;      // Otro menú (mapa grande, viaje rápido) ya tenía el juego en pausa en el cuadro anterior
    private bool saliendo;
    private float finAviso;
    private Vector2 ultimaPosicionRaton = new Vector2(-1f, -1f);

    // ------------------------------------------------------------ Creación

    // Lee los volúmenes guardados (también los usa el menú de inicio)
    public static void CargarVolumenes()
    {
        VolumenMusica = PlayerPrefs.GetFloat("VolumenMusica", 0.86f);
        VolumenSonido = PlayerPrefs.GetFloat("VolumenSonido", 0.53f);
        AplicarVolumenes();
    }

    public static void EstablecerVolumenMusica(float valor)
    {
        VolumenMusica = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat("VolumenMusica", VolumenMusica);
        AplicarVolumenes();
    }

    public static void EstablecerVolumenSonido(float valor)
    {
        VolumenSonido = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat("VolumenSonido", VolumenSonido);
        AplicarVolumenes();
    }

    private void Awake()
    {
        CargarVolumenes();

        if (imagenMenu == null)
        {
            Debug.LogError("MenuPausa: falta la imagen del menú. Usa Herramientas > Poner Menú de Pausa para dejarlo configurado.");
            enabled = false;
            return;
        }

        Construir();
    }

    private void OnDestroy()
    {
        Abierto = false;
    }

    private void Construir()
    {
        GameObject canvasGo = new GameObject("CanvasPausa");
        canvasGo.transform.SetParent(transform);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        // Panel de pantalla completa (negro por si la imagen no cubre todo)
        panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(canvasGo.transform, false);
        RectTransform rectPanel = panel.GetComponent<RectTransform>();
        rectPanel.anchorMin = Vector2.zero;
        rectPanel.anchorMax = Vector2.one;
        rectPanel.offsetMin = rectPanel.offsetMax = Vector2.zero;
        Image negro = panel.AddComponent<Image>();
        negro.color = Color.black;
        negro.raycastTarget = false;

        // La imagen cubre la pantalla manteniendo su proporción
        GameObject imagenGo = new GameObject("Imagen", typeof(RectTransform));
        imagenGo.transform.SetParent(panel.transform, false);
        Image fondo = imagenGo.AddComponent<Image>();
        fondo.sprite = imagenMenu;
        fondo.raycastTarget = false;
        AspectRatioFitter ajuste = imagenGo.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = RefAncho / RefAlto;
        contenedor = imagenGo.GetComponent<RectTransform>();

        // Sliders (en el orden en que se recorren con el teclado) y botones
        elementos.Add(CrearSlider("Música", YMusica, VolumenMusica, EstablecerVolumenMusica));
        elementos.Add(CrearSlider("Sonido", YSonido, VolumenSonido, EstablecerVolumenSonido));
        elementos.Add(CrearBoton(new Zona(565f, 503f, 1105f, 580f), Reintentar));
        elementos.Add(CrearBoton(new Zona(565f, 603f, 1105f, 678f), Ver));
        elementos.Add(CrearBoton(new Zona(565f, 700f, 1105f, 777f), SalirAlMenu));

        // Aviso (abajo, dentro del marco)
        GameObject avisoGo = new GameObject("Aviso", typeof(RectTransform));
        avisoGo.transform.SetParent(contenedor, false);
        textoAviso = avisoGo.AddComponent<Text>();
        textoAviso.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textoAviso.alignment = TextAnchor.MiddleCenter;
        textoAviso.color = new Color(1f, 0.8f, 0.6f);
        textoAviso.raycastTarget = false;
        textoAviso.resizeTextForBestFit = true;
        textoAviso.resizeTextMinSize = 10;
        textoAviso.resizeTextMaxSize = 40;
        Ajustar(textoAviso.rectTransform, new Zona(500f, 838f, 1170f, 890f));
        textoAviso.gameObject.SetActive(false);

        panel.SetActive(false);
    }

    private static void Ajustar(RectTransform rect, Zona z)
    {
        rect.anchorMin = new Vector2(z.x0 / RefAncho, 1f - z.y1 / RefAlto);
        rect.anchorMax = new Vector2(z.x1 / RefAncho, 1f - z.y0 / RefAlto);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private Image NuevaImagen(string nombre, Zona zona, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(contenedor, false);

        Image imagen = go.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        Ajustar(imagen.rectTransform, zona);
        return imagen;
    }

    private Elemento CrearBoton(Zona zona, Action accion)
    {
        Elemento e = new Elemento { zona = zona, accion = accion };
        e.resalte = NuevaImagen("Resalte", zona, Color.clear);
        return e;
    }

    private Elemento CrearSlider(string nombre, float yCentro, float valorInicial, Action<float> alCambiar)
    {
        Elemento e = new Elemento
        {
            esSlider = true,
            yCentro = yCentro,
            valor = valorInicial,
            alCambiar = alCambiar,
            zona = new Zona(540f, yCentro - 34f, 1150f, yCentro + 34f)
        };

        // Tapa la barra y la perilla de ejemplo que trae dibujadas la imagen, y dibuja la barra de verdad encima
        NuevaImagen(nombre + " tapa", new Zona(784f, yCentro - 28f, 1150f, yCentro + 28f), ColorFondoPanel);
        NuevaImagen(nombre + " borde", new Zona(PistaX0 - 4f, yCentro - 15f, PistaX1 + 4f, yCentro + 15f), ColorBorde);
        NuevaImagen(nombre + " pista", new Zona(PistaX0 - 2f, yCentro - 12f, PistaX1 + 2f, yCentro + 12f), ColorPista);
        e.relleno = NuevaImagen(nombre + " relleno", new Zona(PistaX0, yCentro - 9f, PistaX0, yCentro + 9f), ColorRelleno);
        e.bordePerilla = NuevaImagen(nombre + " perilla borde", new Zona(0f, 0f, 1f, 1f), ColorBorde);
        e.perilla = NuevaImagen(nombre + " perilla", new Zona(0f, 0f, 1f, 1f), ColorPerilla);
        e.bordePerilla.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        e.perilla.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        e.resalte = NuevaImagen(nombre + " resalte", e.zona, Color.clear);

        PosicionarSlider(e);
        return e;
    }

    private static void PosicionarSlider(Elemento e)
    {
        float x = Mathf.Lerp(PistaX0, PistaX1, e.valor);
        Ajustar(e.relleno.rectTransform, new Zona(PistaX0, e.yCentro - 9f, x, e.yCentro + 9f));
        Ajustar(e.bordePerilla.rectTransform, new Zona(x - 12f, e.yCentro - 12f, x + 12f, e.yCentro + 12f));
        Ajustar(e.perilla.rectTransform, new Zona(x - 8f, e.yCentro - 8f, x + 8f, e.yCentro + 8f));
    }

    // ------------------------------------------------------------ Abrir y cerrar

    private void Abrir()
    {
        if (saliendo || panel == null)
            return;

        Abierto = true;
        panel.SetActive(true);
        Time.timeScale = 0f;

        seleccion = 2; // Reintentar, el botón que trae resaltado la imagen
        arrastrando = -1;
        ultimaPosicionRaton = new Vector2(-1f, -1f);
        frameApertura = Time.frameCount;
        textoAviso.gameObject.SetActive(false);
        Refrescar();
    }

    private void Cerrar()
    {
        PlayerPrefs.Save();
        panel.SetActive(false);
        Abierto = false;
        arrastrando = -1;
        Time.timeScale = 1f;
    }

    private void Aviso(string texto)
    {
        textoAviso.text = texto;
        textoAviso.gameObject.SetActive(true);
        finAviso = Time.unscaledTime + 3f;
    }

    // ------------------------------------------------------------ Botones

    private void Reintentar()
    {
        saliendo = true;
        panel.SetActive(false);

        // Empieza de nuevo desde el último punto de viaje (o desde el inicio), igual que al morir
        FundidoPantalla.Instancia.ReiniciarEscena(0.6f, 0.3f);
    }

    private void Ver()
    {
        // Cierra la pausa y abre el mapa grande
        Cerrar();
        Minimapa.AbrirMapaCompleto();
    }

    private void SalirAlMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(escenaMenuInicio))
        {
            Aviso("Todavía no hay una escena llamada '" + escenaMenuInicio + "' en Build Settings");
            return;
        }

        saliendo = true;
        panel.SetActive(false);
        FundidoPantalla.Instancia.CargarEscena(escenaMenuInicio, 0.5f);
    }

    // ------------------------------------------------------------ Entrada

    private void Update()
    {
        Keyboard teclado = Keyboard.current;

        if (!Abierto)
        {
            // No se abre en el mismo cuadro en que Esc cerró el mapa grande o el viaje rápido
            if (teclado != null && teclado.escapeKey.wasPressedThisFrame && !otraPausa)
            {
                Abrir();
            }
            return;
        }

        if (saliendo || Time.frameCount == frameApertura)
            return;

        if (textoAviso.gameObject.activeSelf && Time.unscaledTime >= finAviso)
        {
            textoAviso.gameObject.SetActive(false);
        }

        if (teclado != null)
        {
            if (teclado.escapeKey.wasPressedThisFrame)
            {
                Cerrar();
                return;
            }

            if (teclado.upArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion - 1 + elementos.Count) % elementos.Count;
            }
            else if (teclado.downArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion + 1) % elementos.Count;
            }

            Elemento actual = elementos[seleccion];
            if (actual.esSlider)
            {
                if (teclado.leftArrowKey.wasPressedThisFrame)
                {
                    Establecer(actual, actual.valor - 0.05f);
                }
                else if (teclado.rightArrowKey.wasPressedThisFrame)
                {
                    Establecer(actual, actual.valor + 0.05f);
                }
            }
            else if (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame)
            {
                actual.accion();
                return;
            }
        }

        Mouse raton = Mouse.current;
        if (raton != null)
        {
            Vector2 pantalla = raton.position.ReadValue();
            Vector2 punto = PantallaAImagen(pantalla);

            // El resaltado sigue al ratón solo cuando se mueve, para no pelear con el teclado
            if (pantalla != ultimaPosicionRaton)
            {
                ultimaPosicionRaton = pantalla;
                int sobre = BuscarElemento(punto);
                if (sobre >= 0)
                {
                    seleccion = sobre;
                }
            }

            if (raton.leftButton.wasPressedThisFrame)
            {
                int clic = BuscarElemento(punto);
                if (clic >= 0)
                {
                    seleccion = clic;
                    if (elementos[clic].esSlider)
                    {
                        arrastrando = clic;
                    }
                    else
                    {
                        elementos[clic].accion();
                        return;
                    }
                }
            }

            if (arrastrando >= 0)
            {
                if (raton.leftButton.isPressed)
                {
                    Establecer(elementos[arrastrando], Mathf.InverseLerp(PistaX0, PistaX1, punto.x));
                }
                else
                {
                    arrastrando = -1;
                }
            }
        }

        Refrescar();
    }

    private void LateUpdate()
    {
        otraPausa = !Abierto && (Time.timeScale == 0f || MenuViaje.Abierto);
    }

    private void Establecer(Elemento e, float valor)
    {
        e.valor = Mathf.Clamp01(valor);
        PosicionarSlider(e);
        e.alCambiar(e.valor);
    }

    private void Refrescar()
    {
        for (int i = 0; i < elementos.Count; i++)
        {
            elementos[i].resalte.color = i == seleccion ? ColorResalte : Color.clear;
        }
    }

    private int BuscarElemento(Vector2 punto)
    {
        for (int i = 0; i < elementos.Count; i++)
        {
            if (elementos[i].zona.Contiene(punto))
                return i;
        }
        return -1;
    }

    // Convierte un punto de la pantalla a píxeles de la imagen del menú (y medida desde arriba)
    private Vector2 PantallaAImagen(Vector2 pantalla)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(contenedor, pantalla, null, out Vector2 local);
        Rect rect = contenedor.rect;
        float x = (local.x - rect.xMin) / rect.width * RefAncho;
        float y = (1f - (local.y - rect.yMin) / rect.height) * RefAlto;
        return new Vector2(x, y);
    }

    // ------------------------------------------------------------ Volumen

    // Los sonidos en bucle cuentan como música y el resto como efectos de sonido.
    // Se aplica a los AudioSource que existan en ese momento.
    public static void AplicarVolumenes()
    {
        List<AudioSource> perdidos = null;
        foreach (AudioSource fuente in volumenBase.Keys)
        {
            if (fuente == null)
            {
                if (perdidos == null)
                {
                    perdidos = new List<AudioSource>();
                }
                perdidos.Add(fuente);
            }
        }
        if (perdidos != null)
        {
            foreach (AudioSource fuente in perdidos)
            {
                volumenBase.Remove(fuente);
            }
        }

        foreach (AudioSource fuente in FindObjectsByType<AudioSource>())
        {
            if (!volumenBase.TryGetValue(fuente, out float basico))
            {
                basico = fuente.volume;
                volumenBase[fuente] = basico;
            }
            fuente.volume = basico * (fuente.loop ? VolumenMusica : VolumenSonido);
        }
    }
}
