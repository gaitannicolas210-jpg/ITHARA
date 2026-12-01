using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menú para elegir a qué punto de viaje descubierto quieres ir (↑ ↓ para elegir, Enter para viajar, Esc o F para cerrar).
// Se crea solo la primera vez que se usa, no hace falta agregarlo a la escena.
public class MenuViaje : MonoBehaviour
{
    private const float AltoOpcion = 44f;

    private static MenuViaje instancia;

    // true mientras el menú está abierto o el viaje está en curso
    public static bool Abierto { get; private set; }

    private static MenuViaje Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("MenuViaje");
                instancia = go.AddComponent<MenuViaje>();
                DontDestroyOnLoad(go);
            }
            return instancia;
        }
    }

    public static void Abrir(PuntoDeViaje origen)
    {
        Instancia.AbrirMenu(origen);
    }

    public static void MostrarAviso(string texto)
    {
        Instancia.Aviso(texto);
    }

    private Font fuente;
    private GameObject panel;
    private RectTransform panelRect;
    private Text textoAviso;
    private readonly List<Text> opciones = new List<Text>();
    private readonly List<string> ids = new List<string>();
    private string idOrigen;
    private int seleccion;
    private int frameApertura = -1;
    private bool viajando;
    private float finAviso;

    private void Awake()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        GameObject canvasGo = new GameObject("CanvasViaje");
        canvasGo.transform.SetParent(transform);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;

        // Aviso (abajo al centro)
        textoAviso = NuevoTexto(canvasGo.transform, "Aviso", 24, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(900f, 90f));
        textoAviso.gameObject.SetActive(false);

        // Panel del menú
        panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(canvasGo.transform, false);
        Image fondo = panel.AddComponent<Image>();
        fondo.color = new Color(0.02f, 0.03f, 0.08f, 0.92f);

        panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = panelRect.pivot = new Vector2(0.5f, 0.5f);

        panel.SetActive(false);
    }

    private Text NuevoTexto(Transform padre, string nombre, int tamano, Vector2 ancla, Vector2 posicion, Vector2 dimension)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);

        Text texto = go.AddComponent<Text>();
        texto.font = fuente;
        texto.fontSize = tamano;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.color = Color.white;
        texto.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = ancla;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = dimension;
        return texto;
    }

    private void Aviso(string texto)
    {
        textoAviso.text = texto;
        textoAviso.gameObject.SetActive(true);
        finAviso = Time.unscaledTime + 3f;
    }

    private void AbrirMenu(PuntoDeViaje origen)
    {
        // No se abre si el juego ya está en pausa (mapa grande abierto) o si ya hay un viaje en curso
        if (Abierto || Time.timeScale == 0f)
            return;

        ids.Clear();
        foreach (string id in SistemaCheckpoint.Activados)
        {
            ids.Add(id);
        }

        if (ids.Count < 2)
        {
            Aviso("Todavía no has descubierto otros puntos de viaje");
            return;
        }

        idOrigen = origen != null ? origen.Nombre : null;
        seleccion = ids.FindIndex(id => id != idOrigen);
        if (seleccion < 0)
        {
            seleccion = 0;
        }

        Construir();

        panel.SetActive(true);
        Time.timeScale = 0f;
        Abierto = true;
        frameApertura = Time.frameCount;
    }

    private void Construir()
    {
        // Borra el contenido anterior del panel
        for (int i = panel.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(panel.transform.GetChild(i).gameObject);
        }
        opciones.Clear();

        float alto = ids.Count * AltoOpcion + 150f;
        panelRect.sizeDelta = new Vector2(620f, alto);

        NuevoTexto(panel.transform, "Titulo", 34, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(580f, 50f)).text = "VIAJE RÁPIDO";
        NuevoTexto(panel.transform, "Ayuda", 18, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(580f, 30f)).text =
            "↑ ↓ elegir     Enter viajar     Esc cerrar";

        for (int i = 0; i < ids.Count; i++)
        {
            float y = -85f - i * AltoOpcion;
            Text opcion = NuevoTexto(panel.transform, "Opcion " + i, 26, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(560f, AltoOpcion));
            opciones.Add(opcion);
        }

        Refrescar();
    }

    private void Refrescar()
    {
        for (int i = 0; i < opciones.Count; i++)
        {
            string nombre = ids[i];
            bool actual = nombre == idOrigen;
            bool elegida = i == seleccion;

            opciones[i].text = (elegida ? "▶  " : "    ") + nombre + (actual ? "   (estás aquí)" : "");
            opciones[i].color = elegida ? new Color(0.3f, 1f, 1f) : (actual ? new Color(0.6f, 0.6f, 0.6f) : Color.white);
        }
    }

    private void Update()
    {
        if (textoAviso.gameObject.activeSelf && Time.unscaledTime >= finAviso)
        {
            textoAviso.gameObject.SetActive(false);
        }

        if (!panel.activeSelf || viajando || Time.frameCount == frameApertura)
            return;

        Keyboard teclado = Keyboard.current;
        if (teclado == null)
            return;

        if (teclado.escapeKey.wasPressedThisFrame || teclado.fKey.wasPressedThisFrame)
        {
            Cerrar();
        }
        else if (teclado.upArrowKey.wasPressedThisFrame || teclado.wKey.wasPressedThisFrame)
        {
            seleccion = (seleccion - 1 + ids.Count) % ids.Count;
            Refrescar();
        }
        else if (teclado.downArrowKey.wasPressedThisFrame || teclado.sKey.wasPressedThisFrame)
        {
            seleccion = (seleccion + 1) % ids.Count;
            Refrescar();
        }
        else if (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame)
        {
            StartCoroutine(Viajar(ids[seleccion]));
        }
    }

    private void Cerrar()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        Abierto = false;
    }

    private IEnumerator Viajar(string id)
    {
        viajando = true;
        panel.SetActive(false);

        // Pantalla en negro (el juego sigue en pausa mientras tanto)
        yield return FundidoPantalla.Instancia.Fundir(1f, 0.4f);

        Vector3 destino = SistemaCheckpoint.PosicionDe(id);

        VidaPersonaje jugador = FindAnyObjectByType<VidaPersonaje>();
        if (jugador != null)
        {
            jugador.transform.position = destino;

            Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        // El punto al que se viaja pasa a ser el checkpoint
        SistemaCheckpoint.Registrar(id, destino);

        // La cámara aparece ya en el destino, sin recorrer todo el mapa
        Camera camara = Camera.main;
        if (camara != null)
        {
            camara.transform.position = new Vector3(destino.x, destino.y, camara.transform.position.z);
        }

        yield return null;

        Time.timeScale = 1f;
        yield return FundidoPantalla.Instancia.Fundir(0f, 0.4f);

        Abierto = false;
        viajando = false;
    }
}
