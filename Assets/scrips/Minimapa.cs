using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Minimapa en la esquina superior derecha y mapa completo con la tecla M.
// El mapa completo empieza oscuro y se va revelando por donde pasa el jugador.
// Se crea solo al iniciar el juego, no hace falta agregarlo a la escena.
public class Minimapa : MonoBehaviour
{
    // --- Minimapa de la esquina ---
    private const int TamanoTextura = 256;
    private const float TamanoPanel = 200f;
    private const float Margen = 16f;
    private float tamanoCamara = 6f; // Mitad de la altura visible: más grande = se ve más del nivel

    // --- Mapa completo (tecla M) ---
    private const float PixelesPorUnidadMapa = 40f;   // Calidad de la imagen del mapa
    private const float PixelesPorUnidadNiebla = 4f;  // Detalle de la niebla
    private const float AlphaOscuro = 0.96f;          // 1 = negro total, menor = se adivina algo del mapa sin explorar
    private const float RadioRevelarX = 9f;           // Cuánto se revela alrededor del jugador (unidades del mundo)
    private const float RadioRevelarY = 6f;
    private const float MovimientoParaRevelar = 0.35f;

    private class Marcador
    {
        public Transform objetivo;
        public Image icono;
        public Image iconoGrande;
    }

    private readonly List<Marcador> marcadores = new List<Marcador>();
    private Camera camaraMapa;
    private RectTransform vista;
    private Image iconoJugador;
    private Sprite circulo;
    private Transform jugador;
    private GameObject panelPequeno;

    // Mapa completo
    private Camera camaraMundo;
    private RenderTexture texturaMundo;
    private GameObject panelGrande;
    private RectTransform contenedorMapa;
    private RawImage imagenMapa;
    private RawImage imagenNiebla;
    private RectTransform iconosGrandes;
    private Image iconoJugadorGrande;
    private Rect limites;
    private bool limitesListos;
    private bool abierto;

    // Niebla
    private Texture2D texturaNiebla;
    private Color32[] coloresNiebla;
    private float[] alphaNiebla;
    private int nieblaAncho;
    private int nieblaAlto;
    private Vector3 ultimaPosicionRevelada = new Vector3(float.MaxValue, 0f, 0f);
    private float proximaBusqueda;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        SceneManager.sceneLoaded -= CrearSiHayJugador;
        SceneManager.sceneLoaded += CrearSiHayJugador;
        CrearSiHayJugador(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    // Solo se crea en escenas de juego (con jugador), no en el menú de inicio
    private static void CrearSiHayJugador(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<Minimapa>() != null || FindAnyObjectByType<VidaPersonaje>() == null)
            return;

        new GameObject("Minimapa").AddComponent<Minimapa>();
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        circulo = CrearCirculo(32);

        CrearCamara();
        CrearInterfaz();
        CrearInterfazMapaGrande();

        SceneManager.sceneLoaded += AlCargarEscena;
        Buscar();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        // Si el jugador murió con el mapa abierto, lo cierra para no dejar el juego pausado
        if (abierto)
        {
            Alternar(false);
        }
        Buscar();
    }

    // ---------------------------------------------------------------- Creación

    private void CrearCamara()
    {
        camaraMapa = NuevaCamara("CamaraMinimapa", new RenderTexture(TamanoTextura, TamanoTextura, 16));
        camaraMapa.orthographicSize = tamanoCamara;

        camaraMundo = NuevaCamara("CamaraMapaCompleto", null);
        camaraMundo.enabled = false; // Solo dibuja mientras el mapa grande está abierto
    }

    private Camera NuevaCamara(string nombre, RenderTexture textura)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform);

        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.04f, 0.08f);
        cam.cullingMask = ~(1 << LayerMask.NameToLayer("UI")); // No dibuja la barra de vida
        cam.targetTexture = textura;
        return cam;
    }

    private void CrearInterfaz()
    {
        GameObject canvasGo = new GameObject("CanvasMinimapa");
        canvasGo.transform.SetParent(transform);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        // Borde blanco
        panelPequeno = new GameObject("Borde", typeof(RectTransform));
        panelPequeno.transform.SetParent(canvasGo.transform, false);
        Image imagenBorde = panelPequeno.AddComponent<Image>();
        imagenBorde.color = new Color(1f, 1f, 1f, 0.9f);
        imagenBorde.raycastTarget = false;

        RectTransform rectBorde = panelPequeno.GetComponent<RectTransform>();
        rectBorde.anchorMin = rectBorde.anchorMax = rectBorde.pivot = new Vector2(1f, 1f);
        rectBorde.anchoredPosition = new Vector2(-Margen, -Margen);
        rectBorde.sizeDelta = new Vector2(TamanoPanel + 6f, TamanoPanel + 6f);

        // Imagen de la cámara del mapa
        GameObject vistaGo = new GameObject("Vista", typeof(RectTransform));
        vistaGo.transform.SetParent(panelPequeno.transform, false);
        RawImage raw = vistaGo.AddComponent<RawImage>();
        raw.texture = camaraMapa.targetTexture;
        raw.raycastTarget = false;
        vistaGo.AddComponent<RectMask2D>();

        vista = vistaGo.GetComponent<RectTransform>();
        vista.anchorMin = vista.anchorMax = vista.pivot = new Vector2(0.5f, 0.5f);
        vista.sizeDelta = new Vector2(TamanoPanel, TamanoPanel);

        iconoJugador = NuevoIcono(vista, "Jugador", new Color(0.3f, 1f, 0.4f), 12f);

        canvasGoPadre = canvasGo.transform;
    }

    private Transform canvasGoPadre;

    private void CrearInterfazMapaGrande()
    {
        // Fondo oscuro de pantalla completa
        panelGrande = new GameObject("MapaGrande", typeof(RectTransform));
        panelGrande.transform.SetParent(canvasGoPadre, false);
        Image fondo = panelGrande.AddComponent<Image>();
        fondo.color = new Color(0f, 0f, 0f, 0.9f);

        RectTransform rectFondo = panelGrande.GetComponent<RectTransform>();
        rectFondo.anchorMin = Vector2.zero;
        rectFondo.anchorMax = Vector2.one;
        rectFondo.offsetMin = rectFondo.offsetMax = Vector2.zero;

        // Marco + contenedor del mapa
        GameObject contenedor = new GameObject("Contenedor", typeof(RectTransform));
        contenedor.transform.SetParent(panelGrande.transform, false);
        Image marco = contenedor.AddComponent<Image>();
        marco.color = new Color(1f, 1f, 1f, 0.9f);
        marco.raycastTarget = false;
        contenedorMapa = contenedor.GetComponent<RectTransform>();
        contenedorMapa.anchorMin = contenedorMapa.anchorMax = contenedorMapa.pivot = new Vector2(0.5f, 0.5f);

        imagenMapa = NuevaImagenCompleta("Mapa", contenedorMapa);
        imagenNiebla = NuevaImagenCompleta("Niebla", contenedorMapa);

        GameObject iconosGo = new GameObject("Iconos", typeof(RectTransform));
        iconosGo.transform.SetParent(contenedorMapa, false);
        iconosGrandes = iconosGo.GetComponent<RectTransform>();
        iconosGrandes.anchorMin = Vector2.zero;
        iconosGrandes.anchorMax = Vector2.one;
        iconosGrandes.offsetMin = iconosGrandes.offsetMax = Vector2.zero;

        iconoJugadorGrande = NuevoIcono(iconosGrandes, "Jugador", new Color(0.3f, 1f, 0.4f), 16f);

        // Textos
        NuevoTexto("Titulo", "MAPA", 36, new Vector2(0.5f, 1f), new Vector2(0f, -30f));
        NuevoTexto("Ayuda", "M o Esc: cerrar", 20, new Vector2(0.5f, 0f), new Vector2(0f, 30f));

        panelGrande.SetActive(false);
    }

    private RawImage NuevaImagenCompleta(string nombre, RectTransform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);

        RawImage raw = go.AddComponent<RawImage>();
        raw.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(3f, 3f);
        rect.offsetMax = new Vector2(-3f, -3f);
        return raw;
    }

    private void NuevoTexto(string nombre, string contenido, int tamano, Vector2 ancla, Vector2 posicion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(panelGrande.transform, false);

        Text texto = go.AddComponent<Text>();
        texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.text = contenido;
        texto.fontSize = tamano;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.color = Color.white;
        texto.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = ancla;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(600f, 50f);
    }

    private Image NuevoIcono(Transform padre, string nombre, Color color, float tamano)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);

        Image img = go.AddComponent<Image>();
        img.sprite = circulo;
        img.color = color;
        img.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(tamano, tamano);
        return img;
    }

    // ---------------------------------------------------------------- Búsqueda

    // Busca al jugador, los teleports que llevan hacia adelante y calcula el tamaño del mundo
    private void Buscar()
    {
        VidaPersonaje vida = FindAnyObjectByType<VidaPersonaje>();
        jugador = vida != null ? vida.transform : null;

        foreach (Marcador m in marcadores)
        {
            if (m.icono != null) Destroy(m.icono.gameObject);
            if (m.iconoGrande != null) Destroy(m.iconoGrande.gameObject);
        }
        marcadores.Clear();

        foreach (Teleport tp in FindObjectsByType<Teleport>())
        {
            if (tp.Destino != null && tp.Destino.position.x > tp.transform.position.x + 1f)
            {
                marcadores.Add(new Marcador
                {
                    objetivo = tp.transform,
                    icono = NuevoIcono(vista, "Meta", new Color(1f, 0.85f, 0.1f), 16f),
                    iconoGrande = NuevoIcono(iconosGrandes, "Meta", new Color(1f, 0.85f, 0.1f), 20f)
                });
            }
        }

        if (!limitesListos)
        {
            CalcularLimites();
        }
    }

    // Une el tamaño de todos los sprites de la escena (fondos y plataformas) para saber qué tan grande es el mundo
    private void CalcularLimites()
    {
        bool hay = false;
        Bounds total = new Bounds();

        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>())
        {
            if (sr.sprite == null
                || !sr.enabled // Los fondos reemplazados (desactivados) no cuentan

                || sr.GetComponentInParent<VidaPersonaje>() != null
                || sr.GetComponent<Enemigo>() != null
                || sr.GetComponent<BossFinal>() != null
                || sr.GetComponent<Bestia>() != null
                || sr.GetComponent<Projectile>() != null)
                continue;

            if (!hay)
            {
                total = sr.bounds;
                hay = true;
            }
            else
            {
                total.Encapsulate(sr.bounds);
            }
        }

        limites = hay
            ? new Rect(total.min.x - 1f, total.min.y - 1f, total.size.x + 2f, total.size.y + 2f)
            : new Rect(-12f, -8f, 100f, 20f);

        limitesListos = true;
        ConfigurarMapaGrande();
    }

    private void ConfigurarMapaGrande()
    {
        // Imagen del mundo completo
        float ppu = Mathf.Min(PixelesPorUnidadMapa, 2048f / limites.width, 2048f / limites.height);
        int anchoTex = Mathf.Max(64, Mathf.CeilToInt(limites.width * ppu));
        int altoTex = Mathf.Max(64, Mathf.CeilToInt(limites.height * ppu));

        if (texturaMundo != null)
        {
            texturaMundo.Release();
        }
        texturaMundo = new RenderTexture(anchoTex, altoTex, 16);
        camaraMundo.targetTexture = texturaMundo;
        camaraMundo.orthographicSize = limites.height / 2f;
        camaraMundo.transform.position = new Vector3(limites.center.x, limites.center.y, -10f);
        imagenMapa.texture = texturaMundo;

        // Niebla (se crea una sola vez y se conserva entre muertes)
        if (texturaNiebla == null)
        {
            nieblaAncho = Mathf.Clamp(Mathf.CeilToInt(limites.width * PixelesPorUnidadNiebla), 16, 2048);
            nieblaAlto = Mathf.Clamp(Mathf.CeilToInt(limites.height * PixelesPorUnidadNiebla), 16, 2048);

            texturaNiebla = new Texture2D(nieblaAncho, nieblaAlto, TextureFormat.RGBA32, false);
            texturaNiebla.filterMode = FilterMode.Bilinear;
            texturaNiebla.wrapMode = TextureWrapMode.Clamp;

            coloresNiebla = new Color32[nieblaAncho * nieblaAlto];
            alphaNiebla = new float[nieblaAncho * nieblaAlto];
            Color32 oscuro = new Color32(0, 0, 0, (byte)(AlphaOscuro * 255f));
            for (int i = 0; i < coloresNiebla.Length; i++)
            {
                coloresNiebla[i] = oscuro;
                alphaNiebla[i] = AlphaOscuro;
            }
            texturaNiebla.SetPixels32(coloresNiebla);
            texturaNiebla.Apply();
        }
        imagenNiebla.texture = texturaNiebla;
    }

    // ---------------------------------------------------------------- Actualización

    private void Update()
    {
        if (Keyboard.current == null || jugador == null || MenuViaje.Abierto || MenuPausa.Abierto)
            return;

        if (Keyboard.current.mKey.wasPressedThisFrame)
        {
            Alternar(!abierto);
        }
        else if (abierto && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Alternar(false);
        }
    }

    // Lo usa el botón "Ver" del menú de pausa
    public static void AbrirMapaCompleto()
    {
        Minimapa minimapa = FindAnyObjectByType<Minimapa>();
        if (minimapa != null && !minimapa.abierto)
        {
            minimapa.Alternar(true);
        }
    }

    private void Alternar(bool abrir)
    {
        if (abrir && !limitesListos)
            return;

        abierto = abrir;
        panelGrande.SetActive(abrir);
        panelPequeno.SetActive(!abrir);
        camaraMundo.enabled = abrir;
        camaraMapa.enabled = !abrir;
        Time.timeScale = abrir ? 0f : 1f;

        if (abrir)
        {
            AjustarTamanoMapaGrande();
        }
    }

    private void AjustarTamanoMapaGrande()
    {
        float aspecto = limites.width / limites.height;
        float ancho = Mathf.Min(Screen.width * 0.92f, Screen.height * 0.8f * aspecto);
        float alto = ancho / aspecto;
        contenedorMapa.sizeDelta = new Vector2(ancho, alto);
    }

    private void LateUpdate()
    {
        if (jugador == null)
        {
            if (Time.unscaledTime >= proximaBusqueda)
            {
                proximaBusqueda = Time.unscaledTime + 0.5f;
                Buscar();
            }

            if (jugador == null)
            {
                // Sin jugador (por ejemplo, en el menú de inicio) no se muestra el minimapa
                if (abierto)
                {
                    Alternar(false);
                }
                if (panelPequeno.activeSelf)
                {
                    panelPequeno.SetActive(false);
                }
                return;
            }
        }

        if (!abierto && !panelPequeno.activeSelf)
        {
            panelPequeno.SetActive(true);
        }

        // Revela la niebla alrededor del jugador mientras explora
        if (texturaNiebla != null
            && Vector2.Distance(jugador.position, ultimaPosicionRevelada) >= MovimientoParaRevelar)
        {
            Revelar(jugador.position);
        }

        float pulso = 1f + 0.2f * Mathf.Sin(Time.unscaledTime * 5f);

        if (abierto)
        {
            ActualizarMapaGrande(pulso);
        }
        else
        {
            ActualizarMinimapa(pulso);
        }
    }

    private void ActualizarMinimapa(float pulso)
    {
        camaraMapa.transform.position = new Vector3(jugador.position.x, jugador.position.y, -10f);

        // El jugador siempre está en el centro
        iconoJugador.rectTransform.anchoredPosition = Vector2.zero;

        foreach (Marcador m in marcadores)
        {
            if (m.objetivo == null || m.icono == null)
                continue;

            Vector3 vp = camaraMapa.WorldToViewportPoint(m.objetivo.position);
            Vector2 desdeCentro = new Vector2(vp.x - 0.5f, vp.y - 0.5f);

            // Si está fuera del mapa, lo deja pegado al borde en esa dirección
            float maximo = Mathf.Max(Mathf.Abs(desdeCentro.x), Mathf.Abs(desdeCentro.y));
            if (maximo > 0.45f)
            {
                desdeCentro *= 0.45f / maximo;
            }

            m.icono.rectTransform.anchoredPosition = desdeCentro * TamanoPanel;
            m.icono.rectTransform.localScale = Vector3.one * pulso;
        }
    }

    private void ActualizarMapaGrande(float pulso)
    {
        Vector2 tamano = contenedorMapa.rect.size;

        iconoJugadorGrande.rectTransform.anchoredPosition = MundoAMapa(jugador.position, tamano);
        iconoJugadorGrande.rectTransform.localScale = Vector3.one * pulso;

        foreach (Marcador m in marcadores)
        {
            if (m.objetivo == null || m.iconoGrande == null)
                continue;

            m.iconoGrande.rectTransform.anchoredPosition = MundoAMapa(m.objetivo.position, tamano);
            m.iconoGrande.rectTransform.localScale = Vector3.one * pulso;
        }
    }

    private Vector2 MundoAMapa(Vector3 mundo, Vector2 tamano)
    {
        float nx = (mundo.x - limites.xMin) / limites.width - 0.5f;
        float ny = (mundo.y - limites.yMin) / limites.height - 0.5f;
        return new Vector2(nx * tamano.x, ny * tamano.y);
    }

    // ---------------------------------------------------------------- Niebla

    private void Revelar(Vector3 pos)
    {
        ultimaPosicionRevelada = pos;

        int x0 = Mathf.Max(0, Mathf.FloorToInt((pos.x - RadioRevelarX - limites.xMin) * PixelesPorUnidadNiebla));
        int x1 = Mathf.Min(nieblaAncho - 1, Mathf.CeilToInt((pos.x + RadioRevelarX - limites.xMin) * PixelesPorUnidadNiebla));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((pos.y - RadioRevelarY - limites.yMin) * PixelesPorUnidadNiebla));
        int y1 = Mathf.Min(nieblaAlto - 1, Mathf.CeilToInt((pos.y + RadioRevelarY - limites.yMin) * PixelesPorUnidadNiebla));

        bool cambio = false;

        for (int y = y0; y <= y1; y++)
        {
            float mundoY = limites.yMin + (y + 0.5f) / PixelesPorUnidadNiebla;
            float dy = (mundoY - pos.y) / RadioRevelarY;

            for (int x = x0; x <= x1; x++)
            {
                float mundoX = limites.xMin + (x + 0.5f) / PixelesPorUnidadNiebla;
                float dx = (mundoX - pos.x) / RadioRevelarX;

                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 1f)
                    continue;

                // Transparente en el centro y se oscurece suavemente hacia el borde
                float alpha = AlphaOscuro * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, d));
                int i = y * nieblaAncho + x;

                if (alpha < alphaNiebla[i])
                {
                    alphaNiebla[i] = alpha;
                    coloresNiebla[i] = new Color32(0, 0, 0, (byte)(alpha * 255f));
                    cambio = true;
                }
            }
        }

        if (cambio)
        {
            texturaNiebla.SetPixels32(coloresNiebla);
            texturaNiebla.Apply();
        }
    }

    private static Sprite CrearCirculo(int n)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        float r = n / 2f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
