using UnityEngine;

// Adapta el tamaño del personaje al mapa en el que está: los mapas del prólogo están dibujados mucho más grandes
// (puertas, edificios) que los del resto del juego, así que ahí el personaje se agranda; en "Ruta de acero entre ruinas ardientes"
// y el resto vuelve a su tamaño normal.
// El factor es ABSOLUTO (no se acumula): 1 = tamaño normal, 2.5 = dos veces y media. Repetir una transición no lo reduce de nuevo.
// Los teletransportes cambian el tamaño mientras la pantalla está oscura (ver Teleport). Caminando entre dos mapas el cambio es gradual.
// El salto, la velocidad, el dash y el alcance de los golpes se ajustan solos para que se sienta igual en cualquier tamaño.
// Se configura en el Inspector (lista de mapas y factor de cada uno) o con Herramientas > Armar Prólogo.
public class EscalaPorMapa : MonoBehaviour
{
    [System.Serializable]
    public struct Entrada
    {
        public SpriteRenderer mapa;   // El fondo del mapa
        public float factor;          // 1 = tamaño normal, 2.5 = dos veces y media más grande
    }

    [SerializeField] private Entrada[] mapas;
    [Tooltip("Tamaño en los mapas que no están en la lista, cuando el jugador llega por un teletransporte.")]
    [SerializeField] private float factorPorDefecto = 1f;
    [Tooltip("Cuánto cambia el factor por segundo si el jugador pasa de un mapa a otro caminando (los teletransportes cambian de golpe, con la pantalla oscura).")]
    [SerializeField] private float velocidadCambio = 1.5f;

    // Factor de tamaño actual del personaje (1 = normal)
    public static float Factor { get; private set; } = 1f;

    // Para velocidades y saltos: crece más despacio que el tamaño (la altura del salto sube con el cuadrado de la velocidad)
    public static float FactorMovimiento => Mathf.Sqrt(Factor);

    // La cámara se aleja un poco cuando el personaje es más grande, para que se vea más del mapa
    public static float FactorCamara => Mathf.Sqrt(Factor);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Factor = 1f;
    }

    private Vector3 escalaBase;
    private float piesBase;           // Distancia del centro del personaje a sus pies con el tamaño normal
    private float factorActual = 1f;
    private float factorObjetivo = 1f;
    private bool inicializado;

    private void Awake()
    {
        escalaBase = transform.localScale;
        factorActual = 1f;
        Factor = 1f;
    }

    private void OnDestroy()
    {
        Factor = 1f;
    }

    private void Inicializar()
    {
        // Los colliders ya existen aquí (la primera vez que corre Update)
        Physics2D.SyncTransforms();
        Collider2D col = GetComponent<Collider2D>();
        piesBase = col != null ? transform.position.y - col.bounds.min.y : 0.3f;
        inicializado = true;
    }

    // Lo llama Teleport con la pantalla oscura: el personaje toma YA el tamaño del mapa al que llegó
    public void ActualizarYa()
    {
        if (!inicializado)
        {
            Inicializar();
        }

        BuscarObjetivo(true);
        Aplicar(factorObjetivo);
    }

    private void Update()
    {
        if (!inicializado)
        {
            Inicializar();

            // Al empezar ya tiene el tamaño del mapa donde aparece
            BuscarObjetivo(false);
            Aplicar(factorObjetivo);
            return;
        }

        BuscarObjetivo(false);
        float nuevo = Mathf.MoveTowards(factorActual, factorObjetivo, velocidadCambio * Time.unscaledDeltaTime);
        Aplicar(nuevo);
    }

    // Mapa que contiene al jugador. Si no está en ninguno (cayendo, entre mapas) conserva el tamaño anterior,
    // salvo tras un teletransporte (forzar), que usa el factor por defecto.
    private void BuscarObjetivo(bool forzar)
    {
        if (mapas != null)
        {
            Vector3 p = transform.position;
            foreach (Entrada e in mapas)
            {
                if (e.mapa == null || e.mapa.sprite == null)
                    continue;

                Bounds b = e.mapa.bounds;
                if (p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y - 1f && p.y <= b.max.y + 1f)
                {
                    factorObjetivo = Mathf.Max(0.1f, e.factor);
                    return;
                }
            }
        }

        if (forzar)
        {
            factorObjetivo = Mathf.Max(0.1f, factorPorDefecto);
        }
    }

    private void Aplicar(float nuevo)
    {
        if (Mathf.Approximately(nuevo, factorActual) && Mathf.Approximately(nuevo, Factor))
            return;

        float cambio = nuevo - factorActual;
        factorActual = nuevo;
        Factor = nuevo;

        // Se escala a partir del tamaño base: nunca se multiplica sobre el tamaño anterior (no se deforma ni se acumula)
        transform.localScale = escalaBase * nuevo;

        // Al crecer, los pies bajarían dentro del suelo: se sube el centro lo mismo que crecen los pies.
        // Al achicarse no se baja nada (el personaje cae un poquito hasta el suelo y no se hunde en él).
        if (cambio > 0f)
        {
            transform.position += Vector3.up * (piesBase * cambio);
        }
    }
}
