using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Todo lo que la historia dibuja en pantalla:
//  - Caja de diálogo abajo, con retrato, nombre del que habla y texto letra a letra
//    (ENTER / ESPACIO / E / clic = avanzar; ESC = saltar la escena). Cada tipo de voz tiene su estilo:
//    personaje, mensaje de voz por teléfono, voces interiores (fragmentos), voz lejana y narración.
//  - Fondo a pantalla completa para fundidos y destellos, imagen central, títulos grandes y créditos.
//  - Barra de vida del jefe arriba y los íconos de los fragmentos despertados arriba a la izquierda.
// Se crea sola; la usa Historia.cs. No detiene el juego por sí misma (eso lo hace Historia con Time.timeScale).
public class PantallaHistoria : MonoBehaviour
{
    private const float LetrasPorSegundo = 55f;

    private static PantallaHistoria instancia;

    public static PantallaHistoria Instancia
    {
        get
        {
            if (instancia == null)
            {
                new GameObject("Pantalla de la historia").AddComponent<PantallaHistoria>();
            }
            return instancia;
        }
    }

    public static bool Existe => instancia != null;

    private readonly Dictionary<string, (Sprite sprite, Color tinte)> retratos = new Dictionary<string, (Sprite, Color)>();

    private Font fuente;

    // Capa de la historia (encima de todo, incluso del fundido de los portales)
    private Image fondo;
    private Image centro;
    private Text titulo;
    private Text subtitulo;
    private GameObject caja;
    private Image cajaBorde;
    private Image cajaInterior;
    private GameObject marcoRetrato;
    private Image retrato;
    private Text nombre;
    private Text cuerpo;
    private Text pista;
    private Text creditos;

    // HUD (debajo de los menús)
    private GameObject barraJefe;
    private RectTransform rellenoJefe;
    private Text nombreJefe;
    private RectTransform filaFragmentos;
    private readonly List<GameObject> iconosFragmentos = new List<GameObject>();

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        CrearCapaHistoria();
        CrearHud();
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
        }
    }

    public void RegistrarRetrato(string clave, Sprite sprite, Color tinte)
    {
        if (sprite != null)
        {
            retratos[clave] = (sprite, tinte);
        }
    }

    // ------------------------------------------------------------ Diálogos

    public IEnumerator Dialogo(string escena)
    {
        GuionHistoria.Linea[] lineas = GuionHistoria.Escena(escena);
        caja.SetActive(true);

        for (int i = 0; i < lineas.Length; i++)
        {
            MostrarLinea(lineas[i]);
            string texto = lineas[i].texto;

            // Letra a letra; una pulsación completa la línea
            float letras = 0f;
            yield return null;
            while (letras < texto.Length)
            {
                letras += LetrasPorSegundo * Time.unscaledDeltaTime;
                cuerpo.text = texto.Substring(0, Mathf.Min(texto.Length, Mathf.FloorToInt(letras)));

                if (PulsoSaltar())
                {
                    i = lineas.Length;
                    break;
                }
                if (PulsoAvanzar())
                {
                    break;
                }
                yield return null;
            }

            if (i >= lineas.Length)
                break;

            cuerpo.text = texto;
            pista.enabled = true;
            yield return null;

            // Espera a que el jugador quiera seguir
            while (true)
            {
                if (PulsoSaltar())
                {
                    i = lineas.Length;
                    break;
                }
                if (PulsoAvanzar())
                    break;

                pista.color = new Color(1f, 1f, 1f, 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f));
                yield return null;
            }
            yield return null;
        }

        caja.SetActive(false);
    }

    private void MostrarLinea(GuionHistoria.Linea linea)
    {
        GuionHistoria.Hablante h = linea.hablante;
        bool narracion = h.estilo == GuionHistoria.Estilo.Narracion;

        pista.enabled = false;
        cuerpo.text = "";
        nombre.text = h.nombre;
        nombre.color = h.color;
        nombre.gameObject.SetActive(!narracion);
        marcoRetrato.SetActive(!narracion);

        RectTransform rc = cuerpo.rectTransform;
        rc.offsetMin = new Vector2(narracion ? 60f : 270f, 50f);
        rc.offsetMax = new Vector2(-60f, narracion ? -40f : -88f);
        cuerpo.alignment = narracion ? TextAnchor.MiddleCenter : TextAnchor.UpperLeft;

        Color interior = new Color(0.06f, 0.03f, 0.05f, 0.98f);
        Color borde = new Color(h.color.r, h.color.g, h.color.b, 0.9f);
        FontStyle estiloTexto = FontStyle.Normal;
        Color colorTexto = Color.white;
        int tamano = 38;

        switch (h.estilo)
        {
            case GuionHistoria.Estilo.Telefono:
                interior = new Color(0.03f, 0.06f, 0.12f, 0.98f);
                estiloTexto = FontStyle.Italic;
                colorTexto = new Color(0.85f, 0.92f, 1f);
                break;
            case GuionHistoria.Estilo.Interior:
                interior = new Color(h.color.r * 0.12f, h.color.g * 0.12f, h.color.b * 0.12f, 0.98f);
                estiloTexto = FontStyle.Italic;
                colorTexto = Color.Lerp(Color.white, h.color, 0.45f);
                break;
            case GuionHistoria.Estilo.Lejano:
                interior = new Color(0.08f, 0.01f, 0.02f, 0.98f);
                estiloTexto = FontStyle.BoldAndItalic;
                colorTexto = h.color;
                tamano = 56;
                break;
            case GuionHistoria.Estilo.Narracion:
                interior = new Color(0.02f, 0.02f, 0.02f, 0.98f);
                borde = new Color(0.45f, 0.42f, 0.4f, 0.7f);
                estiloTexto = FontStyle.Italic;
                colorTexto = h.color;
                tamano = 34;
                break;
        }

        cajaInterior.color = interior;
        cajaBorde.color = borde;
        cuerpo.fontStyle = estiloTexto;
        cuerpo.color = colorTexto;
        cuerpo.fontSize = tamano;

        if (!narracion)
        {
            if (h.retrato != null && retratos.TryGetValue(h.retrato, out var r))
            {
                retrato.sprite = r.sprite;
                retrato.color = r.tinte;
            }
            else
            {
                retrato.sprite = IconosHistoria.Obtener("silueta");
                retrato.color = h.color;
            }
        }
    }

    private static bool PulsoAvanzar()
    {
        Keyboard k = Keyboard.current;
        bool tecla = k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
            || k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame);
        bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        return tecla || clic;
    }

    private static bool PulsoSaltar()
    {
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    }

    // ------------------------------------------------------------ Fundidos, imágenes y títulos

    public IEnumerator Fondo(Color color, float alphaFinal, float duracion)
    {
        float alphaInicial = fondo.color.a;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            fondo.color = new Color(color.r, color.g, color.b, Mathf.Lerp(alphaInicial, alphaFinal, t / duracion));
            yield return null;
        }
        fondo.color = new Color(color.r, color.g, color.b, alphaFinal);
    }

    public void FondoInmediato(Color color, float alpha)
    {
        fondo.color = new Color(color.r, color.g, color.b, alpha);
    }

    // Destello corto (rojo al romperse el Ojo, blanco al activar el fragmento...) que vuelve al fondo que había
    public IEnumerator Destello(Color color, float duracion)
    {
        Color antes = fondo.color;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / duracion;
            fondo.color = Color.Lerp(antes, new Color(color.r, color.g, color.b, 1f), k * k);
            yield return null;
        }
        fondo.color = antes;
    }

    public void Centro(Sprite sprite, Color color, float tamano, float altura = 120f)
    {
        centro.sprite = sprite;
        centro.color = color;
        centro.rectTransform.sizeDelta = new Vector2(tamano, tamano);
        centro.rectTransform.anchoredPosition = new Vector2(0f, altura);
        centro.enabled = sprite != null;
    }

    public void OcultarCentro()
    {
        centro.enabled = false;
    }

    public IEnumerator Titulo(string textoTitulo, string textoSubtitulo, float segundos)
    {
        titulo.text = textoTitulo;
        subtitulo.text = textoSubtitulo;

        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            SetAlphaTitulo(t / 0.6f);
            yield return null;
        }
        SetAlphaTitulo(1f);

        for (float t = 0f; t < segundos; t += Time.unscaledDeltaTime)
        {
            if (PulsoSaltar() || (t > 0.5f && PulsoAvanzar()))
                break;
            yield return null;
        }

        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            SetAlphaTitulo(1f - t / 0.6f);
            yield return null;
        }
        SetAlphaTitulo(0f);
    }

    private void SetAlphaTitulo(float a)
    {
        titulo.color = new Color(titulo.color.r, titulo.color.g, titulo.color.b, a);
        subtitulo.color = new Color(subtitulo.color.r, subtitulo.color.g, subtitulo.color.b, a);
    }

    public IEnumerator Creditos()
    {
        creditos.text =
            "<size=86><b>ITHARA</b></size>\n<size=46>AWAKEN THE DEVOURER</size>\n\n\n" +
            "<color=#E8B48A>LÍDER DEL PROYECTO Y GDD</color>\nDaniel Suárez Mora\n\n" +
            "<color=#E8B48A>PROGRAMACIÓN</color>\nNicolás Gaitán Suárez\n\n" +
            "<color=#E8B48A>ARTE: PERSONAJES Y MAPAS</color>\nDiego Alejandro Mojica Guevara\n\n" +
            "<color=#E8B48A>DOCUMENTO GOD Y APOYO</color>\nGabriel David Ramírez González\n\n\n" +
            "Unidades Tecnológicas de Santander\nTecnología en Desarrollo de Sistemas Informáticos\nDesarrollo de Videojuegos\n\n" +
            "Docente: Miguel Andrés Ardila Acevedo\n\nBucaramanga, 2026\n\n\n\n" +
            "<size=50>Gracias por jugar</size>";
        creditos.gameObject.SetActive(true);

        RectTransform r = creditos.rectTransform;
        float inicio = -700f;
        float fin = 1900f;
        float duracion = 24f;

        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            r.anchoredPosition = new Vector2(0f, Mathf.Lerp(inicio, fin, t / duracion));

            // Mantener ENTER o ESPACIO acelera; ESC termina
            Keyboard k = Keyboard.current;
            if (k != null && (k.enterKey.isPressed || k.spaceKey.isPressed))
            {
                t += Time.unscaledDeltaTime * 3f;
            }
            if (PulsoSaltar())
                break;

            yield return null;
        }
        creditos.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------ Barra del jefe y fragmentos

    public void MostrarBarraJefe(string nombre)
    {
        nombreJefe.text = nombre;
        rellenoJefe.anchorMax = new Vector2(1f, 1f);
        barraJefe.SetActive(true);
    }

    public void ActualizarBarraJefe(float fraccion)
    {
        rellenoJefe.anchorMax = new Vector2(Mathf.Clamp01(fraccion), 1f);
    }

    public void OcultarBarraJefe()
    {
        barraJefe.SetActive(false);
    }

    public void ActualizarFragmentos()
    {
        foreach (GameObject g in iconosFragmentos)
        {
            Destroy(g);
        }
        iconosFragmentos.Clear();

        foreach (string id in GuionHistoria.Fragmentos)
        {
            if (!ProgresoHistoria.Tiene("frag_" + id))
                continue;

            GameObject go = new GameObject(id, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(filaFragmentos, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.sizeDelta = new Vector2(58f, 58f);
            Image img = go.GetComponent<Image>();
            img.sprite = IconosHistoria.Obtener("frag_" + id);
            img.preserveAspect = true;
            img.raycastTarget = false;
            iconosFragmentos.Add(go);
        }
    }

    // ------------------------------------------------------------ Construcción de la interfaz

    private void CrearCapaHistoria()
    {
        Transform capa = NuevoCanvas("Capa historia", 1001).transform;

        fondo = NuevaImagen("Fondo", capa, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fondo.color = new Color(0f, 0f, 0f, 0f);

        centro = NuevaImagen("Imagen central", capa, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 360f));
        centro.rectTransform.anchoredPosition = new Vector2(0f, 120f);
        centro.preserveAspect = true;
        centro.enabled = false;

        titulo = NuevoTexto("Titulo", capa, 92, FontStyle.Bold, new Color(0.95f, 0.85f, 0.75f, 0f), TextAnchor.MiddleCenter);
        Anclar(titulo.rectTransform, new Vector2(0f, 0.52f), new Vector2(1f, 0.72f));
        subtitulo = NuevoTexto("Subtitulo", capa, 44, FontStyle.Italic, new Color(0.9f, 0.35f, 0.3f, 0f), TextAnchor.MiddleCenter);
        Anclar(subtitulo.rectTransform, new Vector2(0f, 0.42f), new Vector2(1f, 0.53f));
        SombraTexto(titulo);
        SombraTexto(subtitulo);

        // Caja de diálogo
        caja = new GameObject("Caja de dialogo", typeof(RectTransform));
        caja.transform.SetParent(capa, false);
        RectTransform rc = caja.GetComponent<RectTransform>();
        rc.anchorMin = rc.anchorMax = new Vector2(0.5f, 0f);
        rc.pivot = new Vector2(0.5f, 0f);
        rc.sizeDelta = new Vector2(1600f, 270f);
        rc.anchoredPosition = new Vector2(0f, 36f);

        cajaBorde = NuevaImagen("Borde", caja.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        cajaInterior = NuevaImagen("Interior", caja.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        cajaInterior.rectTransform.offsetMin = new Vector2(5f, 5f);
        cajaInterior.rectTransform.offsetMax = new Vector2(-5f, -5f);

        marcoRetrato = NuevaImagen("Marco retrato", caja.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(210f, 210f)).gameObject;
        marcoRetrato.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
        RectTransform rm = marcoRetrato.GetComponent<RectTransform>();
        rm.pivot = new Vector2(0f, 0.5f);
        rm.anchoredPosition = new Vector2(30f, 0f);
        retrato = NuevaImagen("Retrato", marcoRetrato.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        retrato.rectTransform.offsetMin = new Vector2(8f, 8f);
        retrato.rectTransform.offsetMax = new Vector2(-8f, -8f);
        retrato.preserveAspect = true;

        nombre = NuevoTexto("Nombre", caja.transform, 36, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
        Anclar(nombre.rectTransform, Vector2.zero, Vector2.one);
        nombre.rectTransform.offsetMin = new Vector2(270f, 0f);
        nombre.rectTransform.offsetMax = new Vector2(-40f, -26f);

        cuerpo = NuevoTexto("Texto", caja.transform, 38, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
        Anclar(cuerpo.rectTransform, Vector2.zero, Vector2.one);
        cuerpo.lineSpacing = 1.1f;

        pista = NuevoTexto("Pista", caja.transform, 24, FontStyle.Bold, Color.white, TextAnchor.LowerRight);
        Anclar(pista.rectTransform, Vector2.zero, Vector2.one);
        pista.rectTransform.offsetMin = new Vector2(0f, 14f);
        pista.rectTransform.offsetMax = new Vector2(-28f, 0f);
        pista.text = "ENTER ▶     ESC  saltar escena";

        caja.SetActive(false);

        creditos = NuevoTexto("Creditos", capa, 40, FontStyle.Normal, new Color(0.95f, 0.92f, 0.88f), TextAnchor.UpperCenter);
        RectTransform rcr = creditos.rectTransform;
        rcr.anchorMin = rcr.anchorMax = new Vector2(0.5f, 0f);
        rcr.pivot = new Vector2(0.5f, 1f);
        rcr.sizeDelta = new Vector2(1600f, 1800f);
        creditos.supportRichText = true;
        creditos.gameObject.SetActive(false);
    }

    private void CrearHud()
    {
        Transform capa = NuevoCanvas("HUD historia", 140).transform;

        // Barra del jefe
        barraJefe = new GameObject("Barra del jefe", typeof(RectTransform));
        barraJefe.transform.SetParent(capa, false);
        RectTransform rb = barraJefe.GetComponent<RectTransform>();
        rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 1f);
        rb.pivot = new Vector2(0.5f, 1f);
        rb.sizeDelta = new Vector2(920f, 90f);
        rb.anchoredPosition = new Vector2(0f, -24f);

        nombreJefe = NuevoTexto("Nombre", barraJefe.transform, 34, FontStyle.Bold, new Color(1f, 0.82f, 0.75f), TextAnchor.UpperCenter);
        Anclar(nombreJefe.rectTransform, Vector2.zero, Vector2.one);
        SombraTexto(nombreJefe);

        Image marco = NuevaImagen("Marco", barraJefe.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 34f));
        marco.rectTransform.pivot = new Vector2(0.5f, 0f);
        marco.color = new Color(0.1f, 0.02f, 0.03f, 0.95f);
        Image relleno = NuevaImagen("Relleno", marco.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        relleno.color = new Color(0.8f, 0.08f, 0.1f, 1f);
        rellenoJefe = relleno.rectTransform;
        rellenoJefe.offsetMin = new Vector2(4f, 4f);
        rellenoJefe.offsetMax = new Vector2(-4f, -4f);
        barraJefe.SetActive(false);

        // Fragmentos despertados
        GameObject fila = new GameObject("Fragmentos", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        fila.transform.SetParent(capa, false);
        filaFragmentos = fila.GetComponent<RectTransform>();
        filaFragmentos.anchorMin = filaFragmentos.anchorMax = new Vector2(0f, 1f);
        filaFragmentos.pivot = new Vector2(0f, 1f);
        filaFragmentos.anchoredPosition = new Vector2(28f, -120f);
        filaFragmentos.sizeDelta = new Vector2(400f, 58f);
        HorizontalLayoutGroup hl = fila.GetComponent<HorizontalLayoutGroup>();
        hl.spacing = 10f;
        hl.childControlWidth = hl.childControlHeight = false;
        hl.childForceExpandWidth = hl.childForceExpandHeight = false;

        ActualizarFragmentos();
    }

    private GameObject NuevoCanvas(string nombreCanvas, int orden)
    {
        GameObject go = new GameObject(nombreCanvas, typeof(RectTransform));
        go.transform.SetParent(transform, false);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orden;
        CanvasScaler escala = go.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        return go;
    }

    private static Image NuevaImagen(string nombreImagen, Transform padre, Vector2 anchorMin, Vector2 anchorMax, Vector2 posicion, Vector2 tamano)
    {
        GameObject go = new GameObject(nombreImagen, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.anchoredPosition = posicion;
        r.sizeDelta = tamano;
        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    private Text NuevoTexto(string nombreTexto, Transform padre, int tamano, FontStyle estilo, Color color, TextAnchor alineado)
    {
        GameObject go = new GameObject(nombreTexto, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        Text t = go.GetComponent<Text>();
        t.font = fuente;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.color = color;
        t.alignment = alineado;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    private static void Anclar(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = min;
        r.anchorMax = max;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    private static void SombraTexto(Text t)
    {
        Shadow s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.9f);
        s.effectDistance = new Vector2(3f, -3f);
    }
}
