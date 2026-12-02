using UnityEngine;

public class Camarafollow : MonoBehaviour
{
    [Header("Objetivo")]
    [SerializeField] private Transform objetivo; // Arrastra a MichaelPotter aquí
    [SerializeField] private float suavizado = 0.125f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1f, -10f);

    [Header("Zoom")]
    // Mitad de la altura que muestra la cámara en unidades: MÁS PEQUEÑO = MÁS CERCA (el personaje se ve más grande).
    // Se puede cambiar con el juego corriendo para encontrar el valor que más te guste. Con 0 usa el tamaño del componente Camera.
    [SerializeField] private float tamanoCamara = 2.5f;
    // Si el personaje cambia de tamaño (EscalaPorMapa), la cámara se aleja un poco cuando es más grande. Desmárcalo para un zoom fijo.
    [SerializeField] private bool zoomSegunTamanoPersonaje = true;

    [Header("Niveles (límites automáticos)")]
    // La cámara detecta sola los niveles (ver NivelesDelMundo) y nunca muestra nada fuera del nivel en el que está el jugador:
    // ni el vacío de los bordes ni el mapa siguiente antes de cruzar el portal.
    [SerializeField] private bool limitarAlNivel = true;

    // Ya no hacen falta (los niveles se detectan solos). Se conservan para que las herramientas viejas del menú sigan funcionando.
    [HideInInspector] [SerializeField] private SpriteRenderer fondoMapa;
    [HideInInspector] [SerializeField] private SpriteRenderer[] fondosMapa;

    [Header("Fuera de los niveles")]
    // true: donde no hay ningún mapa la cámara solo sigue al personaje, sin límites.
    // false: usa los límites de abajo.
    [SerializeField] private bool seguirLibreFueraDeMapas = true;

    [Header("Límites Horizontales (Lados)")]
    [SerializeField] private bool limitarX = true;
    [SerializeField] private float limiteIzquierdoX = -8f;
    [SerializeField] private float limiteDerechoX = 25f;

    [Header("Límites Verticales (Arriba / Abajo)")]
    [SerializeField] private bool limitarY = true;
    [SerializeField] private float limiteInferiorY = 0f;
    [SerializeField] private float limiteSuperiorY = 2f; // Altura máxima para no ver el cielo azul

    private Camera cam;
    private float tamanoInicial;
    private bool primerCuadro = true;
    private int nivelActual = -1; // Se conserva aunque el jugador salga un momento del mapa (por ejemplo, al caer)

    // Zoom actual: el del Inspector, o el que traía la cámara si se deja en 0
    private float tamanoOriginal
    {
        get
        {
            float tamano = tamanoCamara > 0f ? tamanoCamara : tamanoInicial;
            return zoomSegunTamanoPersonaje ? tamano * EscalaPorMapa.FactorCamara : tamano;
        }
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null)
        {
            tamanoInicial = cam.orthographicSize;
        }
    }

    // Coloca la cámara directo sobre el jugador en el próximo cuadro (lo usan los teletransportes mientras la pantalla está oscura)
    public void Reencuadrar()
    {
        primerCuadro = true;
        nivelActual = -1; // El nivel se vuelve a buscar desde la nueva posición
    }

    private void LateUpdate()
    {
        if (objetivo == null)
            return;

        // Posición calculada respecto al jugador
        Vector3 posicionDeseada = objetivo.position + offset;

        if (limitarAlNivel && cam != null)
        {
            int nivel = NivelesDelMundo.NivelEn(objetivo.position, nivelActual);
            if (nivel >= 0)
            {
                nivelActual = nivel;
            }
        }
        else
        {
            nivelActual = -1;
        }

        if (nivelActual >= 0 && nivelActual < NivelesDelMundo.Niveles.Count)
        {
            Bounds mapa = NivelesDelMundo.Niveles[nivelActual].limites;

            // Si el nivel es más angosto o bajo que la vista normal, se acerca la cámara para no mostrar nada de afuera
            float tamanoMaximo = Mathf.Min(mapa.extents.y, mapa.extents.x / cam.aspect);
            cam.orthographicSize = Mathf.Min(tamanoOriginal, tamanoMaximo);

            float mitadAlto = cam.orthographicSize;
            float mitadAncho = mitadAlto * cam.aspect;

            posicionDeseada.x = Mathf.Clamp(posicionDeseada.x, mapa.min.x + mitadAncho, mapa.max.x - mitadAncho);

            // Arriba y abajo: solo hasta donde llegan los mapas que se ven en este tramo (los mapas vecinos pueden tener otra altura)
            float abajo = mapa.min.y;
            float arriba = mapa.max.y;
            if (NivelesDelMundo.AlturaVisible(nivelActual, posicionDeseada.x - mitadAncho, posicionDeseada.x + mitadAncho, out float a, out float b)
                && b - a >= mitadAlto * 2f)
            {
                abajo = a;
                arriba = b;
            }
            posicionDeseada.y = Mathf.Clamp(posicionDeseada.y, abajo + mitadAlto, arriba - mitadAlto);
        }
        else
        {
            if (cam != null)
            {
                cam.orthographicSize = tamanoOriginal;
            }

            if (!seguirLibreFueraDeMapas)
            {
                // Limitar movimiento horizontal
                if (limitarX)
                {
                    posicionDeseada.x = Mathf.Clamp(posicionDeseada.x, limiteIzquierdoX, limiteDerechoX);
                }

                // Limitar movimiento vertical (al saltar o caer)
                if (limitarY)
                {
                    posicionDeseada.y = Mathf.Clamp(posicionDeseada.y, limiteInferiorY, limiteSuperiorY);
                }
            }
        }

        // Mantener la cámara siempre en su plano Z
        posicionDeseada.z = -10f;

        // Un teletransporte (salto enorme) coloca la cámara directo, sin recorrer el mapa
        if (Vector2.Distance(transform.position, posicionDeseada) > 20f)
        {
            primerCuadro = true;
        }

        // Desplazamiento suave (en el primer cuadro se coloca directo, así el juego empieza ya encuadrado en el jugador)
        transform.position = primerCuadro ? posicionDeseada : Vector3.Lerp(transform.position, posicionDeseada, suavizado);
        primerCuadro = false;
    }
}
