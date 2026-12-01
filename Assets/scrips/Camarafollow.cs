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

    [Header("Mapa (límites automáticos)")]
    // Si se asigna, mientras el jugador está dentro de este mapa la cámara nunca muestra nada fuera de él
    // (si el mapa es más pequeño que la vista, la cámara se acerca). Fuera del mapa usa los límites de abajo.
    [SerializeField] private SpriteRenderer fondoMapa;
    // Varios mapas puestos uno al lado del otro: la cámara se limita al conjunto de todos ellos
    [SerializeField] private SpriteRenderer[] fondosMapa;

    [Header("Fuera de esos mapas")]
    // true: donde no hay mapa registrado arriba (el prólogo, por ejemplo) la cámara solo sigue al personaje, sin límites.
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
    }

    private void LateUpdate()
    {
        if (objetivo == null)
            return;

        // Posición calculada respecto al jugador
        Vector3 posicionDeseada = objetivo.position + offset;

        Bounds mapa;
        bool usaMapa = cam != null && ObtenerLimitesMapa(out mapa) && JugadorDentro(mapa);

        if (usaMapa)
        {
            ObtenerLimitesMapa(out mapa);

            // Si el mapa es más angosto o bajo que la vista normal, se acerca la cámara para no mostrar nada de afuera
            float tamanoMaximo = Mathf.Min(mapa.extents.y, mapa.extents.x / cam.aspect);
            cam.orthographicSize = Mathf.Min(tamanoOriginal, tamanoMaximo);

            float mitadAlto = cam.orthographicSize;
            float mitadAncho = mitadAlto * cam.aspect;

            posicionDeseada.x = Mathf.Clamp(posicionDeseada.x, mapa.min.x + mitadAncho, mapa.max.x - mitadAncho);
            posicionDeseada.y = Mathf.Clamp(posicionDeseada.y, mapa.min.y + mitadAlto, mapa.max.y - mitadAlto);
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

    // Une los límites de todos los mapas asignados (uno o varios)
    private bool ObtenerLimitesMapa(out Bounds limites)
    {
        bool hay = false;
        limites = new Bounds();

        if (fondoMapa != null && fondoMapa.sprite != null)
        {
            limites = fondoMapa.bounds;
            hay = true;
        }

        if (fondosMapa != null)
        {
            foreach (SpriteRenderer fondo in fondosMapa)
            {
                if (fondo == null || fondo.sprite == null)
                    continue;

                if (!hay)
                {
                    limites = fondo.bounds;
                    hay = true;
                }
                else
                {
                    limites.Encapsulate(fondo.bounds);
                }
            }
        }

        return hay;
    }

    private bool JugadorDentro(Bounds mapa)
    {
        Vector3 p = objetivo.position;
        return p.x >= mapa.min.x && p.x <= mapa.max.x && p.y >= mapa.min.y - 1f && p.y <= mapa.max.y + 1f;
    }
}
