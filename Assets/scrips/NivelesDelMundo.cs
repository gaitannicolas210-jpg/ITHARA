using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Detecta solo los NIVELES del juego a partir de los fondos de los mapas que hay en la escena:
//  - Los mapas que se tocan (uno al lado del otro) forman un mismo nivel, como las dos mitades de cada etapa del prólogo
//    o la Ruta de acero con los mapas que la siguen.
//  - Un portal de un solo sentido entre dos mapas vecinos (los del final de cada etapa del prólogo) los separa en niveles
//    distintos. Los tubos de ida y vuelta (Ruta de acero <-> mapa 2) no separan nada: son atajos dentro del mismo nivel.
// Con eso:
//  - La cámara (Camarafollow) solo muestra el nivel en el que está el jugador.
//  - Se ponen paredes invisibles en el borde izquierdo y derecho de cada nivel para no caer al vacío.
//  - Checkpoints: al cruzar un portal a otro nivel se guarda su entrada, y la primera vez que el jugador pisa suelo firme
//    en cada mapa nuevo se guarda ese lugar. Al morir se reaparece en el último.
// Se crea solo en las escenas que tienen jugador; no hay que configurar nada.
public class NivelesDelMundo : MonoBehaviour
{
    private const float AnchoMinimoMapa = 8f;   // Sprites más angostos que esto no son fondos de mapa (personajes, objetos...)
    private const float AltoMinimoMapa = 4f;
    private const float ToleranciaVecinos = 0.5f; // Dos mapas separados por menos de esto cuentan como pegados
    private const float GrosorPared = 1f;

    public class Nivel
    {
        public int indice;
        public Bounds limites;
        public readonly List<Bounds> mapas = new List<Bounds>();
    }

    private static NivelesDelMundo instancia;

    private readonly List<Nivel> niveles = new List<Nivel>();
    private readonly List<(string id, Bounds limites)> mapasDetectados = new List<(string, Bounds)>();
    private PhysicsMaterial2D sinFriccion;

    // Jugador (para los checkpoints por mapa)
    private VidaPersonaje jugador;
    private Rigidbody2D rbJugador;
    private Collider2D colJugador;
    private Escalada escalada;
    private bool primeraRevision = true;

    public static IReadOnlyList<Nivel> Niveles => Instancia != null ? Instancia.niveles : (IReadOnlyList<Nivel>)new Nivel[0];

    public static NivelesDelMundo Instancia
    {
        get
        {
            if (instancia == null && FindAnyObjectByType<VidaPersonaje>() != null)
            {
                new GameObject("Niveles del mundo").AddComponent<NivelesDelMundo>();
            }
            return instancia;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        SceneManager.sceneLoaded -= CrearSiHayJugador;
        SceneManager.sceneLoaded += CrearSiHayJugador;
        CrearSiHayJugador(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void CrearSiHayJugador(Scene escena, LoadSceneMode modo)
    {
        // El acceso crea el objeto si hace falta (solo en escenas con jugador, no en el menú de inicio)
        _ = Instancia;
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        Detectar();
        CrearParedes();
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
        }
    }

    private void Start()
    {
        jugador = FindAnyObjectByType<VidaPersonaje>();
        if (jugador != null)
        {
            rbJugador = jugador.GetComponent<Rigidbody2D>();
            colJugador = jugador.GetComponent<Collider2D>();
            escalada = jugador.GetComponent<Escalada>();
        }
    }

    // Checkpoint por mapa: la primera vez que el jugador pisa suelo firme en un mapa nuevo, ese lugar queda guardado
    private void Update()
    {
        if (jugador == null || jugador.EstaMuerto || jugador.EstaEnKnockback || Time.timeScale == 0f)
            return;

        int mapa = MapaEn(jugador.transform.position);
        if (mapa < 0)
            return;

        string id = mapasDetectados[mapa].id;

        // Donde empieza la escena (o donde reapareció) no hace falta guardar nada
        if (primeraRevision)
        {
            primeraRevision = false;
            SistemaCheckpoint.MarcarMapaVisitado(id);
            return;
        }

        if (SistemaCheckpoint.MapaVisitado(id) || !PisandoSuelo())
            return;

        SistemaCheckpoint.MarcarMapaVisitado(id);
        SistemaCheckpoint.RegistrarNivel(jugador.transform.position);
        Debug.Log("Checkpoint guardado al llegar a un mapa nuevo (" + id + ").");
    }

    // Mapa que contiene la posición; si dos mapas se enciman en el borde, el que tiene el centro más cerca
    private int MapaEn(Vector3 p)
    {
        int mejor = -1;
        float distancia = float.MaxValue;
        for (int i = 0; i < mapasDetectados.Count; i++)
        {
            Bounds b = mapasDetectados[i].limites;
            if (p.x < b.min.x || p.x > b.max.x || p.y < b.min.y || p.y > b.max.y)
                continue;

            float d = Mathf.Abs(p.x - b.center.x);
            if (d < distancia)
            {
                distancia = d;
                mejor = i;
            }
        }
        return mejor;
    }

    // Parado sobre algo sólido (no saltando, cayendo ni trepando): así nunca se guarda un checkpoint en el aire
    private bool PisandoSuelo()
    {
        if (rbJugador == null || colJugador == null)
            return false;

        if (Mathf.Abs(rbJugador.linearVelocity.y) > 0.05f || (escalada != null && escalada.EstaEscalando))
            return false;

        Bounds cuerpo = colJugador.bounds;
        RaycastHit2D[] golpes = Physics2D.RaycastAll(new Vector2(cuerpo.center.x, cuerpo.min.y + 0.05f), Vector2.down, 0.15f);
        foreach (RaycastHit2D golpe in golpes)
        {
            if (golpe.collider == null || golpe.collider.isTrigger || golpe.collider.attachedRigidbody == rbJugador)
                continue;

            if (golpe.normal.y > 0.5f)
                return true;
        }
        return false;
    }

    // ------------------------------------------------------------ Consultas

    // Nivel que contiene la posición (o -1 si está fuera de todos). Si hay dudas (dos mapas que se enciman), prefiere el anterior.
    public static int NivelEn(Vector3 p, int preferido = -1)
    {
        IReadOnlyList<Nivel> lista = Niveles;

        if (preferido >= 0 && preferido < lista.Count && Contiene(lista[preferido], p))
            return preferido;

        for (int i = 0; i < lista.Count; i++)
        {
            if (Contiene(lista[i], p))
                return i;
        }
        return -1;
    }

    // Altura que cubren los mapas del nivel en el tramo horizontal [xMin, xMax] (lo que la cámara puede mostrar sin ver el vacío)
    public static bool AlturaVisible(int nivel, float xMin, float xMax, out float abajo, out float arriba)
    {
        abajo = float.MinValue;
        arriba = float.MaxValue;

        IReadOnlyList<Nivel> lista = Niveles;
        if (nivel < 0 || nivel >= lista.Count)
            return false;

        Nivel n = lista[nivel];
        const int Muestras = 6;
        bool alguna = false;

        for (int i = 0; i <= Muestras; i++)
        {
            float x = Mathf.Lerp(xMin, xMax, i / (float)Muestras);
            float bajo = float.MaxValue;
            float alto = float.MinValue;

            foreach (Bounds b in n.mapas)
            {
                if (x < b.min.x || x > b.max.x)
                    continue;

                bajo = Mathf.Min(bajo, b.min.y);
                alto = Mathf.Max(alto, b.max.y);
            }

            if (bajo > alto)
                continue; // En esta x no hay mapa (no debería pasar dentro del nivel)

            abajo = Mathf.Max(abajo, bajo);
            arriba = Mathf.Min(arriba, alto);
            alguna = true;
        }

        if (!alguna)
        {
            abajo = n.limites.min.y;
            arriba = n.limites.max.y;
        }
        return true;
    }

    private static bool Contiene(Nivel n, Vector3 p)
    {
        foreach (Bounds b in n.mapas)
        {
            if (p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y - 1f && p.y <= b.max.y + 1f)
                return true;
        }
        return false;
    }

    // ------------------------------------------------------------ Checkpoints

    // Lo llama Teleport después de mover al jugador: si llegó a otro nivel, su entrada queda como checkpoint
    public static void AlTeletransportar(Vector3 desde, Vector3 hasta)
    {
        int origen = NivelEn(desde);
        int destino = NivelEn(hasta, origen);
        if (destino < 0 || destino == origen)
            return;

        SistemaCheckpoint.RegistrarNivel(hasta);
        Debug.Log("Checkpoint guardado al llegar al nivel " + (destino + 1) + ".");

        // El mapa al que llegó ya tiene su checkpoint (la entrada del portal): no se guarda otro al aterrizar
        if (Instancia != null)
        {
            int mapa = Instancia.MapaEn(hasta);
            if (mapa >= 0)
            {
                SistemaCheckpoint.MarcarMapaVisitado(Instancia.mapasDetectados[mapa].id);
            }
        }
    }

    // ------------------------------------------------------------ Detección de niveles

    private void Detectar()
    {
        niveles.Clear();
        mapasDetectados.Clear();

        // 1. Fondos de los mapas
        List<SpriteRenderer> mapas = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>())
        {
            if (sr == null || sr.sprite == null || !sr.enabled || !sr.gameObject.activeInHierarchy)
                continue;

            if (sr.GetComponentInParent<VidaPersonaje>() != null || sr.GetComponentInParent<Rigidbody2D>() != null)
                continue; // El jugador, enemigos y objetos que se mueven no son mapas

            Bounds b = sr.bounds;
            if (b.size.x < AnchoMinimoMapa || b.size.y < AltoMinimoMapa)
                continue;

            mapas.Add(sr);
        }

        if (mapas.Count == 0)
            return;

        foreach (SpriteRenderer sr in mapas)
        {
            mapasDetectados.Add((sr.gameObject.name + "@" + Mathf.RoundToInt(sr.bounds.center.x), sr.bounds));
        }

        // 2. Portales: en qué mapas empieza y termina cada uno
        List<(HashSet<int> desde, HashSet<int> hasta)> portales = new List<(HashSet<int>, HashSet<int>)>();
        foreach (Teleport t in FindObjectsByType<Teleport>())
        {
            if (t == null || t.Destino == null)
                continue;

            HashSet<int> desde = MapasEn(mapas, t.transform.position);
            HashSet<int> hasta = MapasEn(mapas, t.Destino.position);

            // Los mapas que contienen las dos puntas no cuentan (el portal no cruza de uno a otro ahí)
            HashSet<int> comunes = new HashSet<int>(desde);
            comunes.IntersectWith(hasta);
            desde.ExceptWith(comunes);
            hasta.ExceptWith(comunes);

            if (desde.Count > 0 && hasta.Count > 0)
            {
                portales.Add((desde, hasta));
            }
        }

        // 3. Une los mapas vecinos salvo que entre ellos haya un portal de un solo sentido
        int[] padre = new int[mapas.Count];
        for (int i = 0; i < padre.Length; i++)
        {
            padre[i] = i;
        }

        for (int a = 0; a < mapas.Count; a++)
        {
            for (int b = a + 1; b < mapas.Count; b++)
            {
                if (!SonVecinos(mapas[a].bounds, mapas[b].bounds))
                    continue;

                bool ida = HayPortal(portales, a, b);
                bool vuelta = HayPortal(portales, b, a);
                if (ida != vuelta)
                    continue; // Portal de un solo sentido: son niveles distintos

                Unir(padre, a, b);
            }
        }

        // 4. Arma los niveles, ordenados de izquierda a derecha
        Dictionary<int, Nivel> porRaiz = new Dictionary<int, Nivel>();
        for (int i = 0; i < mapas.Count; i++)
        {
            int raiz = Raiz(padre, i);
            Bounds b = mapas[i].bounds;

            if (!porRaiz.TryGetValue(raiz, out Nivel n))
            {
                n = new Nivel { limites = b };
                porRaiz[raiz] = n;
            }
            else
            {
                n.limites.Encapsulate(b);
            }
            n.mapas.Add(b);
        }

        niveles.AddRange(porRaiz.Values);
        niveles.Sort((x, y) => x.limites.min.x.CompareTo(y.limites.min.x));
        for (int i = 0; i < niveles.Count; i++)
        {
            niveles[i].indice = i;
        }
    }

    private static HashSet<int> MapasEn(List<SpriteRenderer> mapas, Vector3 p)
    {
        HashSet<int> resultado = new HashSet<int>();
        for (int i = 0; i < mapas.Count; i++)
        {
            Bounds b = mapas[i].bounds;
            if (p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.y - 1f && p.y <= b.max.y + 1f)
            {
                resultado.Add(i);
            }
        }
        return resultado;
    }

    private static bool HayPortal(List<(HashSet<int> desde, HashSet<int> hasta)> portales, int de, int a)
    {
        foreach (var p in portales)
        {
            if (p.desde.Contains(de) && p.hasta.Contains(a))
                return true;
        }
        return false;
    }

    private static bool SonVecinos(Bounds a, Bounds b)
    {
        a.Expand(ToleranciaVecinos * 2f);
        return a.Intersects(b);
    }

    private static int Raiz(int[] padre, int i)
    {
        while (padre[i] != i)
        {
            padre[i] = padre[padre[i]];
            i = padre[i];
        }
        return i;
    }

    private static void Unir(int[] padre, int a, int b)
    {
        padre[Raiz(padre, a)] = Raiz(padre, b);
    }

    // ------------------------------------------------------------ Paredes invisibles

    private void CrearParedes()
    {
        sinFriccion = new PhysicsMaterial2D("Pared invisible") { friction = 0f, bounciness = 0f };

        foreach (Nivel n in niveles)
        {
            Bounds b = n.limites;
            float alto = b.size.y + 20f; // Más alta que el mapa para que no se pueda saltar por encima

            // Si del otro lado empieza otro nivel, la pared es delgada para no meterse en él
            float izq = HayOtroNivel(n, b.min.x - GrosorPared) ? 0.2f : GrosorPared;
            float der = HayOtroNivel(n, b.max.x + GrosorPared) ? 0.2f : GrosorPared;

            CrearPared("Pared izquierda - nivel " + (n.indice + 1), new Vector2(b.min.x - izq / 2f, b.center.y), izq, alto);
            CrearPared("Pared derecha - nivel " + (n.indice + 1), new Vector2(b.max.x + der / 2f, b.center.y), der, alto);
        }
    }

    private bool HayOtroNivel(Nivel propio, float x)
    {
        foreach (Nivel n in niveles)
        {
            if (n != propio && x >= n.limites.min.x && x <= n.limites.max.x)
                return true;
        }
        return false;
    }

    private void CrearPared(string nombre, Vector2 centro, float grosor, float alto)
    {
        GameObject pared = new GameObject(nombre);
        pared.transform.SetParent(transform, false);
        pared.transform.position = centro;

        BoxCollider2D col = pared.AddComponent<BoxCollider2D>();
        col.size = new Vector2(grosor, alto);
        col.sharedMaterial = sinFriccion; // Sin fricción: el personaje no se queda pegado a la pared al caer
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        foreach (Nivel n in niveles)
        {
            Gizmos.DrawWireCube(n.limites.center, n.limites.size);
        }
    }
}
