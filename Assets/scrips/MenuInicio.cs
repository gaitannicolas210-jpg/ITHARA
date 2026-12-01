using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

// Menú de inicio del juego (escena "MenuInicio").
// Usa el video como fondo animado y pone encima los botones de la imagen del menú (Iniciar, Continuar, Opciones, Salir)
// con animaciones: fundido de entrada, botones que aparecen uno tras otro, brillo y zoom en el botón elegido,
// movimiento suave del fondo con el ratón y fundido al empezar la partida.
// Se maneja con el ratón o con el teclado (↑ ↓ elegir, Enter aceptar, Esc cerrar opciones).
// Se crea con Herramientas > Crear Menú de Inicio.
public class MenuInicio : MonoBehaviour
{
    // Tamaño de la imagen sobre la que se midieron las posiciones (se trabaja en píxeles de esa imagen, "y" medida desde arriba)
    private const float RefAncho = 1672f;
    private const float RefAlto = 941f;

    private const float DuracionFundidoEntrada = 1.4f;
    private const float RetardoPrimerBoton = 0.9f;
    private const float EsperaEntreBotones = 0.12f;

    private const float PistaX0 = 780f;
    private const float PistaX1 = 1130f;

    private static readonly Color ColorResalte = new Color(1f, 0.55f, 0.45f, 0.2f);
    private static readonly Color ColorBorde = new Color(0.55f, 0.1f, 0.1f, 1f);
    private static readonly Color ColorPlaca = new Color(0.05f, 0.02f, 0.03f, 0.97f);
    private static readonly Color ColorPista = new Color(0.16f, 0.06f, 0.08f, 1f);
    private static readonly Color ColorRelleno = new Color(0.9f, 0.12f, 0.12f, 1f);
    private static readonly Color ColorPerilla = new Color(1f, 0.8f, 0.6f, 1f);
    private static readonly Color ColorTexto = new Color(1f, 0.85f, 0.7f, 1f);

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

    // Dónde está cada botón dentro de la imagen del menú (con un pequeño margen): Iniciar, Continuar, Opciones, Salir
    private static readonly Zona[] ZonasBoton =
    {
        new Zona(646f, 475f, 1026f, 551f),
        new Zona(655f, 554f, 1016f, 629f),
        new Zona(655f, 630f, 1016f, 704f),
        new Zona(655f, 706f, 1016f, 779f),
    };

    private class Boton
    {
        public Zona zona;
        public RectTransform rect;
        public Image imagen;
        public Image brillo;
        public CanvasGroup grupo;
        public Action accion;
        public bool habilitado = true;
        public float escala = 1f;
    }

    // Controles del panel de opciones
    private class Control
    {
        public Zona zona;
        public Image resalte;
        public Action accion;          // Botones
        public bool esSlider;
        public float yCentro;
        public float valor;
        public Action<float> alCambiar;
        public Image relleno;
        public Image perilla;
        public Image bordePerilla;
        public Text texto;             // Botón con texto que cambia
    }

    [SerializeField] private Sprite imagenMenu;
    [SerializeField] private VideoClip videoFondo;
    [SerializeField] private string escenaJuego = "SampleScene";

    [Header("Música de ambientación")]
    [SerializeField] private AudioClip musica;
    [Range(0f, 1f)] [SerializeField] private float volumenMusicaBase = 0.8f; // Se multiplica por el volumen de "Música" de Opciones
    [SerializeField] private float duracionEntradaMusica = 3f;
    [SerializeField] private float duracionSalidaMusica = 0.8f;

    [Header("Intro del prólogo (al pulsar Iniciar)")]
    [SerializeField] private VideoClip videoPrologo;
    [SerializeField] private float esperaParaSaltar = 0.6f; // Para que el Enter de "Iniciar" no salte la intro sin querer

    private AudioSource fuenteMusica;
    private float nivelMusica;

    private bool prologoActivo;
    private bool prologoTerminado;
    private float inicioPrologo;
    private Image negroPrologo;
    private RawImage imagenPrologo;
    private Text textoSaltar;
    private VideoPlayer reproductorPrologo;
    private RenderTexture texturaPrologo;
    private bool prologoListo;

    private RectTransform parallax;
    private RectTransform contenedor;
    private Image fundido;
    private Image imagenEstatica;
    private RawImage imagenVideo;
    private Text textoAviso;
    private VideoPlayer reproductor;
    private RenderTexture texturaVideo;

    private readonly List<Boton> botones = new List<Boton>();
    private readonly List<Control> controles = new List<Control>();
    private GameObject panelOpciones;
    private bool opcionesAbiertas;
    private int seleccion;
    private int seleccionOpciones;
    private int arrastrando = -1;

    private float inicio;
    private bool videoListo;
    private bool videoFallo;
    private float alphaVideo;
    private float alphaEstatica;
    private bool cargando;
    private Action accionPendiente;
    private float momentoAccion;
    private float finAviso;
    private Vector2 ultimaPosicionRaton = new Vector2(-1f, -1f);
    private Vector2 desplazamiento;

    // ------------------------------------------------------------ Creación

    private void Awake()
    {
        Time.timeScale = 1f;
        MenuPausa.CargarVolumenes();

        if (imagenMenu == null)
        {
            Debug.LogError("MenuInicio: falta la imagen del menú. Usa Herramientas > Crear Menú de Inicio para dejarlo configurado.");
            enabled = false;
            return;
        }

        Construir();
        IniciarVideo();
        IniciarMusica();
        inicio = Time.unscaledTime;
    }

    // Música del menú: en bucle, entra con un fundido suave y sale al empezar la partida.
    // Al ser un sonido en bucle, el volumen sigue el deslizador "Música" de Opciones.
    private void IniciarMusica()
    {
#if UNITY_EDITOR
        // Si todavía no se asignó en el Inspector, en el editor se busca sola
        if (musica == null)
        {
            musica = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/musica intro.mp3");
        }
#endif
        if (musica == null)
        {
            Debug.LogWarning("MenuInicio: no hay música asignada. Arrastra el clip al campo 'Musica' del MenuInicio o usa Herramientas > Crear Menú de Inicio.");
            return;
        }

        GameObject go = new GameObject("Música del menú");
        go.transform.SetParent(transform);
        fuenteMusica = go.AddComponent<AudioSource>();
        fuenteMusica.clip = musica;
        fuenteMusica.loop = true;
        fuenteMusica.playOnAwake = false;
        fuenteMusica.spatialBlend = 0f;
        fuenteMusica.volume = 0f;
        fuenteMusica.ignoreListenerPause = true;
        fuenteMusica.Play();
    }

    private void ActualizarMusica(float dt)
    {
        if (fuenteMusica == null)
            return;

        float objetivo = cargando ? 0f : 1f;
        float duracion = cargando ? duracionSalidaMusica : duracionEntradaMusica;
        nivelMusica = Mathf.MoveTowards(nivelMusica, objetivo, dt / Mathf.Max(0.01f, duracion));
        fuenteMusica.volume = volumenMusicaBase * nivelMusica * MenuPausa.VolumenMusica;
    }

    private void OnDestroy()
    {
        if (texturaVideo != null)
        {
            texturaVideo.Release();
            Destroy(texturaVideo);
        }

        if (texturaPrologo != null)
        {
            texturaPrologo.Release();
            Destroy(texturaPrologo);
        }
    }

    private void Construir()
    {
        GameObject canvasGo = new GameObject("CanvasMenuInicio");
        canvasGo.transform.SetParent(transform);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        RectTransform panel = NuevoRect("Panel", canvasGo.transform);
        Estirar(panel);
        Image negro = panel.gameObject.AddComponent<Image>();
        negro.color = Color.black;
        negro.raycastTarget = false;

        // Este nivel se mueve y se agranda un poco con el ratón (efecto de profundidad)
        parallax = NuevoRect("Parallax", panel);
        Estirar(parallax);

        // La imagen cubre la pantalla manteniendo su proporción
        contenedor = NuevoRect("Imagen", parallax);
        AspectRatioFitter ajuste = contenedor.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = RefAncho / RefAlto;

        // Imagen fija (solo se ve si el video no está disponible) y video
        imagenEstatica = NuevaImagen("Fondo fijo", contenedor, new Zona(0f, 0f, RefAncho, RefAlto), new Color(1f, 1f, 1f, 0f));
        imagenEstatica.sprite = imagenMenu;

        GameObject videoGo = new GameObject("Video", typeof(RectTransform));
        videoGo.transform.SetParent(contenedor, false);
        imagenVideo = videoGo.AddComponent<RawImage>();
        imagenVideo.color = new Color(1f, 1f, 1f, 0f);
        imagenVideo.raycastTarget = false;
        Estirar(imagenVideo.rectTransform);

        // Botones recortados de la imagen del menú
        string[] nombres = { "Iniciar", "Continuar", "Opciones", "Salir" };
        Action[] acciones = { Iniciar, Continuar, AbrirOpciones, Salir };
        for (int i = 0; i < ZonasBoton.Length; i++)
        {
            botones.Add(CrearBoton(nombres[i], ZonasBoton[i], acciones[i]));
        }
        botones[1].habilitado = SistemaCheckpoint.HayGuardado;

        // Aviso
        textoAviso = NuevoTexto("Aviso", contenedor, new Zona(500f, 810f, 1172f, 860f), TextAnchor.MiddleCenter);
        textoAviso.gameObject.SetActive(false);

        CrearOpciones();

        // Fundido negro de entrada (siempre encima)
        fundido = NuevaImagen("Fundido", panel, new Zona(0f, 0f, RefAncho, RefAlto), Color.black);
        Estirar(fundido.rectTransform);
    }

    private static RectTransform NuevoRect(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go.GetComponent<RectTransform>();
    }

    private static void Estirar(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Ajustar(RectTransform rect, Zona z)
    {
        rect.anchorMin = new Vector2(z.x0 / RefAncho, 1f - z.y1 / RefAlto);
        rect.anchorMax = new Vector2(z.x1 / RefAncho, 1f - z.y0 / RefAlto);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Image NuevaImagen(string nombre, Transform padre, Zona zona, Color color)
    {
        RectTransform rect = NuevoRect(nombre, padre);
        Image imagen = rect.gameObject.AddComponent<Image>();
        imagen.color = color;
        imagen.raycastTarget = false;
        Ajustar(rect, zona);
        return imagen;
    }

    private static Font fuente;

    // Letra con serifas parecida a la del título (se usa la que tenga el sistema)
    private static Font Fuente()
    {
        if (fuente == null)
        {
            fuente = Font.CreateDynamicFontFromOSFont(new[] { "Palatino Linotype", "Georgia", "Times New Roman" }, 32);
            if (fuente == null)
            {
                fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }
        return fuente;
    }

    private static Text NuevoTexto(string nombre, Transform padre, Zona zona, TextAnchor alineacion)
    {
        RectTransform rect = NuevoRect(nombre, padre);
        Text texto = rect.gameObject.AddComponent<Text>();
        texto.font = Fuente();
        texto.alignment = alineacion;
        texto.color = ColorTexto;
        texto.raycastTarget = false;
        texto.resizeTextForBestFit = true;
        texto.resizeTextMinSize = 10;
        texto.resizeTextMaxSize = 60;
        Ajustar(rect, zona);
        return texto;
    }

    // Recorta de la imagen del menú el trozo donde está dibujado cada botón
    private Sprite Recortar(Zona z)
    {
        Rect r = imagenMenu.rect;
        float ex = r.width / RefAncho;
        float ey = r.height / RefAlto;

        Rect recorte = new Rect(
            r.x + z.x0 * ex,
            r.y + r.height - z.y1 * ey,
            (z.x1 - z.x0) * ex,
            (z.y1 - z.y0) * ey);

        return Sprite.Create(imagenMenu.texture, recorte, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }

    private Boton CrearBoton(string nombre, Zona zona, Action accion)
    {
        Boton b = new Boton { zona = zona, accion = accion };

        b.imagen = NuevaImagen(nombre, contenedor, zona, Color.white);
        b.imagen.sprite = Recortar(zona);
        b.rect = b.imagen.rectTransform;
        b.grupo = b.rect.gameObject.AddComponent<CanvasGroup>();
        b.grupo.alpha = 0f;

        b.brillo = NuevaImagen("Brillo", b.rect, zona, new Color(1f, 0.2f, 0.15f, 0f));
        Estirar(b.brillo.rectTransform);
        return b;
    }

    private void IniciarVideo()
    {
        if (videoFondo == null)
        {
            videoFallo = true;
            return;
        }

        GameObject go = new GameObject("Video de fondo");
        go.transform.SetParent(transform);

        texturaVideo = new RenderTexture(1280, 720, 0);
        imagenVideo.texture = texturaVideo;

        reproductor = go.AddComponent<VideoPlayer>();
        reproductor.playOnAwake = false;
        reproductor.source = VideoSource.VideoClip;
        reproductor.clip = videoFondo;
        reproductor.isLooping = true;
        reproductor.skipOnDrop = true;
        reproductor.renderMode = VideoRenderMode.RenderTexture;
        reproductor.targetTexture = texturaVideo;
        reproductor.audioOutputMode = VideoAudioOutputMode.None;
        reproductor.sendFrameReadyEvents = true;
        reproductor.frameReady += AlLlegarFotograma;
        reproductor.errorReceived += AlFallarVideo;
        reproductor.Play();
    }

    private void AlLlegarFotograma(VideoPlayer vp, long fotograma)
    {
        videoListo = true;
        vp.sendFrameReadyEvents = false;
        vp.frameReady -= AlLlegarFotograma;
    }

    private void AlFallarVideo(VideoPlayer vp, string mensaje)
    {
        videoFallo = true;
        Debug.LogWarning("MenuInicio: no se pudo reproducir el video de fondo (" + mensaje + "). Se usa la imagen fija.");
    }

    // ------------------------------------------------------------ Opciones

    private void CrearOpciones()
    {
        panelOpciones = NuevoRect("Opciones", contenedor).gameObject;
        Estirar(panelOpciones.GetComponent<RectTransform>());
        Transform padre = panelOpciones.transform;

        // Oscurece el fondo y dibuja la placa
        NuevaImagen("Sombra", padre, new Zona(0f, 0f, RefAncho, RefAlto), new Color(0f, 0f, 0f, 0.6f));
        NuevaImagen("Borde", padre, new Zona(497f, 237f, 1175f, 703f), ColorBorde);
        NuevaImagen("Placa", padre, new Zona(501f, 241f, 1171f, 699f), ColorPlaca);

        NuevoTexto("Título", padre, new Zona(520f, 258f, 1152f, 332f), TextAnchor.MiddleCenter).text = "OPCIONES";

        NuevoTexto("Música", padre, new Zona(540f, 352f, 770f, 408f), TextAnchor.MiddleLeft).text = "Música";
        controles.Add(CrearSlider(padre, 380f, MenuPausa.VolumenMusica, MenuPausa.EstablecerVolumenMusica));

        NuevoTexto("Sonido", padre, new Zona(540f, 432f, 770f, 488f), TextAnchor.MiddleLeft).text = "Sonido";
        controles.Add(CrearSlider(padre, 460f, MenuPausa.VolumenSonido, MenuPausa.EstablecerVolumenSonido));

        Control pantalla = CrearBotonTexto(padre, new Zona(540f, 510f, 1132f, 574f), "", null);
        pantalla.accion = () =>
        {
            Screen.fullScreen = !Screen.fullScreen;
            pantalla.texto.text = TextoPantalla(!Screen.fullScreen);
        };
        pantalla.texto.text = TextoPantalla(Screen.fullScreen);
        controles.Add(pantalla);

        controles.Add(CrearBotonTexto(padre, new Zona(700f, 605f, 972f, 670f), "VOLVER", CerrarOpciones));

        panelOpciones.SetActive(false);
    }

    private static string TextoPantalla(bool activada)
    {
        return "Pantalla completa: " + (activada ? "SÍ" : "NO");
    }

    private Control CrearSlider(Transform padre, float yCentro, float valorInicial, Action<float> alCambiar)
    {
        Control c = new Control
        {
            esSlider = true,
            yCentro = yCentro,
            valor = valorInicial,
            alCambiar = alCambiar,
            zona = new Zona(530f, yCentro - 32f, 1145f, yCentro + 32f)
        };

        NuevaImagen("Pista borde", padre, new Zona(PistaX0 - 4f, yCentro - 15f, PistaX1 + 4f, yCentro + 15f), ColorBorde);
        NuevaImagen("Pista", padre, new Zona(PistaX0 - 2f, yCentro - 12f, PistaX1 + 2f, yCentro + 12f), ColorPista);
        c.relleno = NuevaImagen("Relleno", padre, new Zona(PistaX0, yCentro - 9f, PistaX0, yCentro + 9f), ColorRelleno);
        c.bordePerilla = NuevaImagen("Perilla borde", padre, new Zona(0f, 0f, 1f, 1f), ColorBorde);
        c.perilla = NuevaImagen("Perilla", padre, new Zona(0f, 0f, 1f, 1f), ColorPerilla);
        c.bordePerilla.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        c.perilla.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        c.resalte = NuevaImagen("Resalte", padre, c.zona, Color.clear);

        PosicionarSlider(c);
        return c;
    }

    private static void PosicionarSlider(Control c)
    {
        float x = Mathf.Lerp(PistaX0, PistaX1, c.valor);
        Ajustar(c.relleno.rectTransform, new Zona(PistaX0, c.yCentro - 9f, x, c.yCentro + 9f));
        Ajustar(c.bordePerilla.rectTransform, new Zona(x - 12f, c.yCentro - 12f, x + 12f, c.yCentro + 12f));
        Ajustar(c.perilla.rectTransform, new Zona(x - 8f, c.yCentro - 8f, x + 8f, c.yCentro + 8f));
    }

    private Control CrearBotonTexto(Transform padre, Zona zona, string texto, Action accion)
    {
        Control c = new Control { zona = zona, accion = accion };

        NuevaImagen("Botón borde", padre, new Zona(zona.x0 - 3f, zona.y0 - 3f, zona.x1 + 3f, zona.y1 + 3f), ColorBorde);
        NuevaImagen("Botón", padre, zona, new Color(0.1f, 0.03f, 0.05f, 1f));
        c.texto = NuevoTexto("Texto", padre, new Zona(zona.x0 + 12f, zona.y0 + 6f, zona.x1 - 12f, zona.y1 - 6f), TextAnchor.MiddleCenter);
        c.texto.text = texto;
        c.resalte = NuevaImagen("Resalte", padre, zona, Color.clear);
        return c;
    }

    private void AbrirOpciones()
    {
        opcionesAbiertas = true;
        panelOpciones.SetActive(true);
        seleccionOpciones = 0;
        arrastrando = -1;
    }

    private void CerrarOpciones()
    {
        opcionesAbiertas = false;
        panelOpciones.SetActive(false);
        arrastrando = -1;
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------ Acciones

    private void Iniciar()
    {
        // Partida nueva: se olvidan los puntos de viaje y el arma
        SistemaCheckpoint.Borrar();
        ArmaJugador.Olvidar();
        Habilidades.Reiniciar(); // El tutorial vuelve a empezar: dash, golpe y parry bloqueados

        // Partida nueva: primero la intro del prólogo y después el juego
        if (!IniciarPrologo())
        {
            Cargar();
        }
    }

    // ------------------------------------------------------------ Intro del prólogo

    private bool IniciarPrologo()
    {
#if UNITY_EDITOR
        if (videoPrologo == null)
        {
            videoPrologo = UnityEditor.AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/ITHARA PROLOGO.mp4");
        }
#endif
        if (videoPrologo == null)
        {
            Debug.LogWarning("MenuInicio: no hay video del prólogo asignado. Usa Herramientas > Crear Menú de Inicio o arrástralo al campo 'Video Prologo'.");
            return false;
        }

        cargando = true;            // Bloquea el menú; la música del menú baja sola
        prologoActivo = true;
        prologoListo = false;
        prologoTerminado = false;
        inicioPrologo = Time.unscaledTime;

        // Pantalla propia, por encima del menú y por debajo del fundido de escena
        GameObject canvasGo = new GameObject("CanvasPrologo");
        canvasGo.transform.SetParent(transform);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        RectTransform fondo = NuevoRect("Negro", canvasGo.transform);
        Estirar(fondo);
        negroPrologo = fondo.gameObject.AddComponent<Image>();
        negroPrologo.color = new Color(0f, 0f, 0f, 0f);

        RectTransform marco = NuevoRect("Video", fondo);
        Estirar(marco);
        AspectRatioFitter ajuste = marco.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        ajuste.aspectRatio = videoPrologo.height > 0 ? (float)videoPrologo.width / videoPrologo.height : 16f / 9f;
        imagenPrologo = marco.gameObject.AddComponent<RawImage>();
        imagenPrologo.color = new Color(1f, 1f, 1f, 0f);
        imagenPrologo.raycastTarget = false;

        textoSaltar = NuevoTexto("Saltar", fondo, new Zona(0f, 0f, 1f, 1f), TextAnchor.LowerRight);
        Ajustar(textoSaltar.rectTransform, new Zona(RefAncho - 520f, RefAlto - 70f, RefAncho - 30f, RefAlto - 20f));
        textoSaltar.fontSize = 22;
        textoSaltar.resizeTextForBestFit = false;
        textoSaltar.color = new Color(1f, 1f, 1f, 0f);
        textoSaltar.text = "Enter / Espacio / clic: saltar";

        int ancho = Mathf.Max(16, (int)videoPrologo.width);
        int alto = Mathf.Max(16, (int)videoPrologo.height);
        texturaPrologo = new RenderTexture(ancho, alto, 0);
        imagenPrologo.texture = texturaPrologo;

        GameObject go = new GameObject("Video del prólogo");
        go.transform.SetParent(transform);
        AudioSource sonido = go.AddComponent<AudioSource>();
        sonido.playOnAwake = false;
        sonido.spatialBlend = 0f;
        sonido.volume = Mathf.Max(MenuPausa.VolumenMusica, MenuPausa.VolumenSonido);

        reproductorPrologo = go.AddComponent<VideoPlayer>();
        reproductorPrologo.playOnAwake = false;
        reproductorPrologo.source = VideoSource.VideoClip;
        reproductorPrologo.clip = videoPrologo;
        reproductorPrologo.isLooping = false;
        reproductorPrologo.renderMode = VideoRenderMode.RenderTexture;
        reproductorPrologo.targetTexture = texturaPrologo;
        reproductorPrologo.audioOutputMode = VideoAudioOutputMode.AudioSource;
        reproductorPrologo.SetTargetAudioSource(0, sonido);
        reproductorPrologo.sendFrameReadyEvents = true;
        reproductorPrologo.frameReady += AlLlegarFotogramaPrologo;
        reproductorPrologo.loopPointReached += AlTerminarPrologo;
        reproductorPrologo.errorReceived += AlFallarPrologo;
        reproductorPrologo.Play();
        return true;
    }

    private void AlLlegarFotogramaPrologo(VideoPlayer vp, long fotograma)
    {
        prologoListo = true;
        vp.sendFrameReadyEvents = false;
        vp.frameReady -= AlLlegarFotogramaPrologo;
    }

    private void AlTerminarPrologo(VideoPlayer vp)
    {
        prologoTerminado = true;
    }

    private void AlFallarPrologo(VideoPlayer vp, string mensaje)
    {
        Debug.LogWarning("MenuInicio: no se pudo reproducir la intro del prólogo (" + mensaje + "). Se empieza la partida directamente.");
        prologoTerminado = true;
    }

    private void ActualizarPrologo(float dt)
    {
        float t = Time.unscaledTime - inicioPrologo;

        // Fondo negro que cubre el menú, y el video aparece cuando llega su primer cuadro
        negroPrologo.color = new Color(0f, 0f, 0f, Mathf.MoveTowards(negroPrologo.color.a, 1f, dt * 2.5f));
        imagenPrologo.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(imagenPrologo.color.a, prologoListo ? 1f : 0f, dt * 2f));
        textoSaltar.color = new Color(1f, 1f, 1f, t > esperaParaSaltar ? 0.55f : 0f);

        bool saltar = false;
        if (t > esperaParaSaltar)
        {
            Keyboard teclado = Keyboard.current;
            Mouse raton = Mouse.current;
            saltar = (teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame
                                          || teclado.spaceKey.wasPressedThisFrame || teclado.escapeKey.wasPressedThisFrame))
                     || (raton != null && raton.leftButton.wasPressedThisFrame);
        }

        // Si el video no llega a empezar en unos segundos, no se deja al jugador esperando
        if (!prologoListo && t > 6f)
        {
            prologoTerminado = true;
        }

        if (saltar || prologoTerminado)
        {
            prologoActivo = false;
            Cargar();
        }
    }

    private void Continuar()
    {
        if (!SistemaCheckpoint.TienePunto)
        {
            SistemaCheckpoint.CargarDeDisco();
        }
        Cargar();
    }

    private void Cargar()
    {
        cargando = true;
        FundidoPantalla.Instancia.CargarEscena(escenaJuego, 0.8f);
    }

    private void Salir()
    {
        cargando = true;
        FundidoPantalla.Instancia.StartCoroutine(FundidoPantalla.Instancia.Fundir(1f, 0.5f));
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Aviso(string texto)
    {
        textoAviso.text = texto;
        textoAviso.gameObject.SetActive(true);
        finAviso = Time.unscaledTime + 2.5f;
    }

    // Activa un botón con un pequeño "golpe" de zoom antes de ejecutar su acción
    private void Pulsar(Boton boton)
    {
        if (!boton.habilitado)
        {
            Aviso("Todavía no hay una partida guardada");
            return;
        }

        boton.escala = 1.16f;
        accionPendiente = boton.accion;
        momentoAccion = Time.unscaledTime + 0.15f;
    }

    // ------------------------------------------------------------ Entrada y animación

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime - inicio;

        if (textoAviso.gameObject.activeSelf && Time.unscaledTime >= finAviso)
        {
            textoAviso.gameObject.SetActive(false);
        }

        if (accionPendiente != null && Time.unscaledTime >= momentoAccion)
        {
            Action accion = accionPendiente;
            accionPendiente = null;
            accion();
        }

        if (!cargando && accionPendiente == null)
        {
            if (opcionesAbiertas)
            {
                ManejarOpciones();
            }
            else
            {
                ManejarMenu();
            }
        }

        Animar(t, dt);
        ActualizarMusica(dt);

        if (prologoActivo)
        {
            ActualizarPrologo(dt);
        }
    }

    private void ManejarMenu()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            if (teclado.upArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion - 1 + botones.Count) % botones.Count;
            }
            else if (teclado.downArrowKey.wasPressedThisFrame)
            {
                seleccion = (seleccion + 1) % botones.Count;
            }
            else if (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame)
            {
                Pulsar(botones[seleccion]);
                return;
            }
        }

        Mouse raton = Mouse.current;
        if (raton == null)
            return;

        Vector2 pantalla = raton.position.ReadValue();
        Vector2 punto = PantallaAImagen(pantalla);

        // El resaltado sigue al ratón solo cuando se mueve, para no pelear con el teclado
        if (pantalla != ultimaPosicionRaton)
        {
            ultimaPosicionRaton = pantalla;
            for (int i = 0; i < botones.Count; i++)
            {
                if (botones[i].zona.Contiene(punto))
                {
                    seleccion = i;
                    break;
                }
            }
        }

        if (raton.leftButton.wasPressedThisFrame)
        {
            for (int i = 0; i < botones.Count; i++)
            {
                if (botones[i].zona.Contiene(punto))
                {
                    seleccion = i;
                    Pulsar(botones[i]);
                    break;
                }
            }
        }
    }

    private void ManejarOpciones()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            if (teclado.escapeKey.wasPressedThisFrame)
            {
                CerrarOpciones();
                return;
            }

            if (teclado.upArrowKey.wasPressedThisFrame)
            {
                seleccionOpciones = (seleccionOpciones - 1 + controles.Count) % controles.Count;
            }
            else if (teclado.downArrowKey.wasPressedThisFrame)
            {
                seleccionOpciones = (seleccionOpciones + 1) % controles.Count;
            }

            Control actual = controles[seleccionOpciones];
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
        if (raton == null)
            return;

        Vector2 pantalla = raton.position.ReadValue();
        Vector2 punto = PantallaAImagen(pantalla);

        if (pantalla != ultimaPosicionRaton)
        {
            ultimaPosicionRaton = pantalla;
            int sobre = BuscarControl(punto);
            if (sobre >= 0)
            {
                seleccionOpciones = sobre;
            }
        }

        if (raton.leftButton.wasPressedThisFrame)
        {
            int clic = BuscarControl(punto);
            if (clic >= 0)
            {
                seleccionOpciones = clic;
                if (controles[clic].esSlider)
                {
                    arrastrando = clic;
                }
                else
                {
                    controles[clic].accion();
                    return;
                }
            }
        }

        if (arrastrando >= 0)
        {
            if (raton.leftButton.isPressed)
            {
                Establecer(controles[arrastrando], Mathf.InverseLerp(PistaX0, PistaX1, punto.x));
            }
            else
            {
                arrastrando = -1;
            }
        }
    }

    private int BuscarControl(Vector2 punto)
    {
        for (int i = 0; i < controles.Count; i++)
        {
            if (controles[i].zona.Contiene(punto))
                return i;
        }
        return -1;
    }

    private void Establecer(Control c, float valor)
    {
        c.valor = Mathf.Clamp01(valor);
        PosicionarSlider(c);
        c.alCambiar(c.valor);
    }

    private void Animar(float t, float dt)
    {
        // Fundido de entrada
        fundido.color = new Color(0f, 0f, 0f, cargando ? fundido.color.a : 1f - Mathf.SmoothStep(0f, 1f, t / DuracionFundidoEntrada));

        // El video aparece suavemente cuando llega su primer cuadro; si no hay video o falla, se usa la imagen fija
        bool usarEstatica = videoFallo || (!videoListo && t > 2.5f);
        alphaVideo = Mathf.MoveTowards(alphaVideo, videoListo && !videoFallo ? 1f : 0f, dt * 2f);
        alphaEstatica = Mathf.MoveTowards(alphaEstatica, usarEstatica ? 1f : 0f, dt * 2f);
        imagenVideo.color = new Color(1f, 1f, 1f, alphaVideo);
        imagenEstatica.color = new Color(1f, 1f, 1f, alphaEstatica);

        // Fondo con profundidad: se desplaza al revés del ratón y "respira" con un zoom casi imperceptible
        Vector2 objetivo = Vector2.zero;
        Mouse raton = Mouse.current;
        if (raton != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 p = raton.position.ReadValue();
            objetivo = new Vector2(p.x / Screen.width - 0.5f, p.y / Screen.height - 0.5f) * -16f;
        }
        desplazamiento = Vector2.Lerp(desplazamiento, objetivo, 1f - Mathf.Exp(-3f * dt));
        parallax.anchoredPosition = desplazamiento;
        parallax.localScale = Vector3.one * (1.03f + 0.006f * Mathf.Sin(Time.unscaledTime * 0.6f));

        // Botones
        for (int i = 0; i < botones.Count; i++)
        {
            Boton b = botones[i];
            bool elegido = !opcionesAbiertas && i == seleccion && b.habilitado;

            // Entrada: suben y aparecen uno tras otro
            float p = Mathf.Clamp01((t - (RetardoPrimerBoton + EsperaEntreBotones * i)) / 0.55f);
            float suave = 1f - Mathf.Pow(1f - p, 3f);
            b.grupo.alpha = p * (b.habilitado ? 1f : 0.4f);
            b.rect.anchoredPosition = new Vector2(0f, (1f - suave) * -30f);

            // Zoom suave en el elegido
            b.escala = Mathf.Lerp(b.escala, elegido ? 1.06f : 1f, 1f - Mathf.Exp(-14f * dt));
            b.rect.localScale = Vector3.one * b.escala;

            b.imagen.color = elegido ? Color.white : new Color(0.72f, 0.72f, 0.72f, 1f);
            float pulso = 0.12f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
            b.brillo.color = new Color(1f, 0.2f, 0.15f, elegido ? pulso : 0f);
        }

        // Resaltado de los controles de opciones
        if (opcionesAbiertas)
        {
            for (int i = 0; i < controles.Count; i++)
            {
                controles[i].resalte.color = i == seleccionOpciones ? ColorResalte : Color.clear;
            }
        }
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
}
