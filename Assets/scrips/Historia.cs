using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Director de la historia de Ithara (GDD v1.1, secciones 3.2 a 3.5). Se crea solo en la escena del juego; no hay que configurar nada.
//
// Prólogo (las tres etapas del relicario):
//   - Al empezar: mensaje de voz de Adrian Voss.
//   - Etapa 3 (la guarida del culto): al entrar, el altar con dos pedestales (el Ojo de Ithara y la llave) y la alarma;
//     más adelante en la misma guarida, el Sumo Sacerdote y los adoradores lo encuentran y lo dejan ir.
//   - Portal final: la trampa, el Ojo roto, la fisura y el título TEMPORA (con la pantalla en negro).
// Tempora, niveles 1 a 5 (se reconocen por los fondos de los mapas, ver la tabla "Niveles"):
//   - Título y diálogo de entrada de cada nivel. Nivel 1: la bestia con reloj.
//   - El jefe de cada nivel se coloca al final del nivel (si no está ya dentro de él), recibe vida de jefe
//     y al acercarse habla antes de pelear. Muestra su barra de vida.
//   - Al derrotarlo: su revelación, la voz del fragmento que despierta, la silueta del Sumo Sacerdote contando
//     ("Uno"... "Cuatro") y un portal de salida que lleva al siguiente nivel. No se puede pasar al siguiente nivel sin vencerlo.
//   - Nivel 5: diálogo antes del combate final, la línea de las grietas al primer golpe, El Devoto y las cinco voces a mitad
//     del combate, y al ganar el regreso de Michael, el FIN y los créditos (luego vuelve al menú de inicio).
// Lo ya visto y los jefes vencidos se guardan (ProgresoHistoria): al morir no se repiten ni reaparecen.
// Las líneas de diálogo están en GuionHistoria.cs; los íconos generados, en IconosHistoria.cs.
public class Historia : MonoBehaviour
{
    private class Nivel
    {
        public int numero;
        public string nombre;
        public string[] claves;          // Partes del nombre de los fondos que forman el nivel
        public string[] clavesJefe;      // Partes del nombre del objeto del jefe
        public string nombreJefe;
        public float vidaJefe;
        public string retratoJefe;
        public string fragmento;

        public bool existe;
        public Bounds limites;
        public IJefeHistoria jefe;
        public MonoBehaviour jefeObjeto;
        public Vector3 posicionJefe;
        public GameObject portal;
    }

    private const string EscenaMenu = "MenuInicio";
    // El Sumo Sacerdote mide esto por la altura visible de Michael (en la escena del encuentro y en la silueta).
    // Los discípulos (adoradores) miden lo mismo que Michael.
    private const float AltoSumo = 2.6f;

    private static Historia instancia;

    private readonly Nivel[] niveles =
    {
        new Nivel { numero = 1, nombre = "RUTA DE ACERO", claves = new[] { "ruta de acero" },
            clavesJefe = new[] { "acolito", "acólito" }, nombreJefe = "ACÓLITO DE LA VIGILIA", vidaJefe = 120f, retratoJefe = "acolito", fragmento = "centinela" },
        new Nivel { numero = 2, nombre = "COMPLEJO INDUSTRIAL", claves = new[] { "complejo industrial", "industrial entre nubes" },
            clavesJefe = new[] { "vigilante" }, nombreJefe = "VIGILANTE", vidaJefe = 150f, retratoJefe = "vigilante", fragmento = "alguacil" },
        new Nivel { numero = 3, nombre = "PUERTO DE LA TORMENTA", claves = new[] { "puerto industrial" },
            clavesJefe = new[] { "oraculo", "oráculo" }, nombreJefe = "ORÁCULO MENOR", vidaJefe = 180f, retratoJefe = "oraculo", fragmento = "fugitivo" },
        new Nivel { numero = 4, nombre = "RUINAS BAJO EL OJO CARMESÍ", claves = new[] { "fortaleza en ruinas", "fondo1ampliado", "ojo carmes" },
            clavesJefe = new[] { "sacerdote" }, nombreJefe = "SACERDOTE", vidaJefe = 220f, retratoJefe = "sacerdote", fragmento = "fe" },
        new Nivel { numero = 5, nombre = "EL RELICARIO DE ITHARA", claves = new[] { "fondo5" },
            clavesJefe = null, nombreJefe = "SUMO SACERDOTE", vidaJefe = 400f, retratoJefe = "sumo", fragmento = "devoto" },
    };

    // Etapas del prólogo
    private bool hayPrologo;
    private Bounds prologo;
    private bool hayEtapa3;
    private Bounds etapa3; // La guarida del culto (Prologo-3 y prologo-3-2)

    private VidaPersonaje jugador;
    private Rigidbody2D rbJugador;
    private Collider2D colJugador;
    private SpriteRenderer spriteJugador;

    // Sprites tomados de la escena (para retratos y personajes de las escenas)
    private Sprite spriteMichael, spriteSumo, spriteAdorador, spriteBestia;

    private PantallaHistoria pantalla;
    private bool ocupado;
    private int nivelActual = -2;
    private float tiempoAvisoBloqueo = -10f;

    // Objetos de las escenas del prólogo y del nivel 1
    private GameObject ojoAltar, llaveAltar;
    private Vector3 posicionAltar;
    private readonly List<SpriteRenderer> personajesEncuentro = new List<SpriteRenderer>();
    private Vector3 posicionEncuentro;
    private Vector3 posicionReloj;
    private bool altarCreado, encuentroCreado, relojCreado;

    // ------------------------------------------------------------ Creación automática

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Crear()
    {
        SceneManager.sceneLoaded -= CrearSiHayJugador;
        SceneManager.sceneLoaded += CrearSiHayJugador;
        CrearSiHayJugador(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void CrearSiHayJugador(Scene escena, LoadSceneMode modo)
    {
        if (instancia == null && FindAnyObjectByType<VidaPersonaje>() != null)
        {
            new GameObject("Historia").AddComponent<Historia>();
        }
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;

        jugador = FindAnyObjectByType<VidaPersonaje>();
        rbJugador = jugador.GetComponent<Rigidbody2D>();
        colJugador = jugador.GetComponent<Collider2D>();
        spriteJugador = jugador.GetComponent<SpriteRenderer>();
        spriteMichael = spriteJugador != null ? spriteJugador.sprite : null;

        DetectarMapas();
        BuscarJefes();
        PrepararRetratos();
        PrepararJefes();
        CrearParedesEntreNiveles();
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
            if (ocupado)
            {
                Time.timeScale = 1f;
            }
        }
    }

    // ------------------------------------------------------------ Lo que usan otros scripts

    // Teleport: no deja ir a un nivel si el jefe del nivel anterior sigue vivo
    public static bool PuedeCruzar(Vector3 destino)
    {
        if (instancia == null)
            return true;

        int n = instancia.NivelEn(destino.x);
        if (n >= 2 && !ProgresoHistoria.Tiene("jefe_" + (n - 1)))
        {
            instancia.AvisarBloqueo(n - 1);
            return false;
        }
        return true;
    }

    // Teleport: escena con la pantalla en negro mientras se cruza un portal (la trampa del final del prólogo)
    public static IEnumerator AlCruzarPortal(Vector3 desde, Vector3 hasta)
    {
        if (instancia == null)
            yield break;

        if (instancia.NivelEn(desde.x) == 0 && instancia.NivelEn(hasta.x) == 1 && !ProgresoHistoria.Tiene("prologo_trampa"))
        {
            yield return instancia.Secuencia(instancia.Trampa());
        }
    }

    // ------------------------------------------------------------ Detección de mapas, jefes y retratos

    private void DetectarMapas()
    {
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (sr.sprite == null || !sr.gameObject.activeInHierarchy)
                continue;

            Bounds b = sr.bounds;
            if (b.size.x < 8f || b.size.y < 4f)
                continue;

            string nombre = (sr.gameObject.name + " " + sr.sprite.name).ToLowerInvariant();

            if (nombre.Contains("prologo") || nombre.Contains("progolo"))
            {
                Sumar(ref prologo, ref hayPrologo, b);
                if (nombre.Contains("prologo-3"))
                {
                    Sumar(ref etapa3, ref hayEtapa3, b);
                }
                continue;
            }

            foreach (Nivel n in niveles)
            {
                foreach (string clave in n.claves)
                {
                    if (nombre.Contains(clave))
                    {
                        Sumar(ref n.limites, ref n.existe, b);
                        goto siguiente;
                    }
                }
            }
            siguiente:;
        }
    }

    private static void Sumar(ref Bounds total, ref bool hay, Bounds b)
    {
        if (!hay)
        {
            total = b;
            hay = true;
        }
        else
        {
            total.Encapsulate(b);
        }
    }

    // 0 = prólogo, 1 a 5 = niveles de Tempora, -1 = fuera de todo
    private int NivelEn(float x)
    {
        int encontrado = -1;
        float mejorInicio = float.NegativeInfinity;
        foreach (Nivel n in niveles)
        {
            if (n.existe && x >= n.limites.min.x - 0.01f && x <= n.limites.max.x + 0.5f && n.limites.min.x > mejorInicio)
            {
                encontrado = n.numero;
                mejorInicio = n.limites.min.x;
            }
        }
        if (encontrado > 0)
            return encontrado;

        if (hayPrologo && x >= prologo.min.x - 1f && x <= prologo.max.x + 0.5f)
            return 0;

        return -1;
    }

    private Nivel NivelNum(int numero)
    {
        return numero >= 1 && numero <= niveles.Length ? niveles[numero - 1] : null;
    }

    private void BuscarJefes()
    {
        BossFinal final = FindAnyObjectByType<BossFinal>();
        if (final != null)
        {
            niveles[4].jefe = final;
            niveles[4].jefeObjeto = final;
            spriteSumo = SpriteDe(final);
        }

        List<MonoBehaviour> candidatos = new List<MonoBehaviour>();
        candidatos.AddRange(FindObjectsByType<Acolito>(FindObjectsSortMode.None));
        candidatos.AddRange(FindObjectsByType<Enemigo>(FindObjectsSortMode.None));

        foreach (MonoBehaviour m in candidatos)
        {
            string nombre = m.gameObject.name.ToLowerInvariant();

            // El Acólito (y su sprite) también hace de adorador en las escenas del prólogo
            if (m is Acolito && (nombre.Contains("acolito") || nombre.Contains("acólito")) && spriteAdorador == null)
            {
                spriteAdorador = SpriteDe(m);
            }

            for (int i = 0; i < 4; i++)
            {
                Nivel n = niveles[i];
                if (n.jefeObjeto != null)
                    continue;

                foreach (string clave in n.clavesJefe)
                {
                    if (nombre.Contains(clave))
                    {
                        n.jefe = (IJefeHistoria)m;
                        n.jefeObjeto = m;
                        goto siguiente;
                    }
                }
            }
            siguiente:;
        }

        Bestia bestia = FindAnyObjectByType<Bestia>();
        if (bestia != null)
        {
            spriteBestia = SpriteDe(bestia);
        }
    }

    private static Sprite SpriteDe(Component c)
    {
        SpriteRenderer sr = c.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = c.GetComponentInChildren<SpriteRenderer>();
        }
        return sr != null ? sr.sprite : null;
    }

    private void PrepararRetratos()
    {
        pantalla = PantallaHistoria.Instancia;

        pantalla.RegistrarRetrato("michael", spriteMichael, Color.white);
        pantalla.RegistrarRetrato("telefono", IconosHistoria.Obtener("telefono"), Color.white);
        pantalla.RegistrarRetrato("sumo", spriteSumo, Color.white);
        pantalla.RegistrarRetrato("adorador", spriteAdorador, new Color(0.85f, 0.75f, 0.75f));

        foreach (Nivel n in niveles)
        {
            if (n.jefeObjeto != null && n.numero < 5)
            {
                pantalla.RegistrarRetrato(n.retratoJefe, SpriteDe(n.jefeObjeto), Color.white);
            }
        }

        // Las voces interiores son reflejos de Michael, cada uno de un color
        pantalla.RegistrarRetrato("quiebre", spriteMichael, new Color(0.6f, 0.4f, 1f, 0.85f));
        foreach (string id in GuionHistoria.Fragmentos)
        {
            Color c = GuionHistoria.ColorFragmento(id);
            pantalla.RegistrarRetrato(id, spriteMichael, new Color(c.r, c.g, c.b, 0.9f));
        }
    }

    // Coloca a cada jefe al final de su nivel, le da vida de jefe, y quita a los que ya fueron derrotados
    private void PrepararJefes()
    {
        foreach (Nivel n in niveles)
        {
            if (n.jefeObjeto == null)
                continue;

            Transform t = n.jefeObjeto.transform;

            if (n.existe)
            {
                // Si ya está en el último tramo de su nivel se respeta donde lo pusieron; si no, va al final del nivel
                float inicioTramoFinal = Mathf.Lerp(n.limites.min.x, n.limites.max.x, 0.6f);
                bool alFinal = t.position.x > inicioTramoFinal && t.position.x < n.limites.max.x - 1f;
                if (!alFinal && BuscarArena(n.limites, out Vector2 suelo))
                {
                    n.jefe.ColocarEn(PosicionSobreSuelo(n.jefeObjeto.gameObject, suelo));
                }
            }

            n.posicionJefe = t.position;
            n.jefe.ConfigurarJefe(n.nombreJefe, n.vidaJefe);

            if (ProgresoHistoria.Tiene("jefe_" + n.numero))
            {
                Destroy(n.jefeObjeto.gameObject);
                n.jefeObjeto = null;
                n.jefe = null;

                if (n.numero < 5)
                {
                    CrearPortalSalida(n);
                }
            }
        }
    }

    // Paredes invisibles entre los niveles de Tempora: al siguiente se pasa por el portal que aparece al vencer al jefe
    private void CrearParedesEntreNiveles()
    {
        for (int i = 0; i < niveles.Length - 1; i++)
        {
            Nivel a = niveles[i];
            Nivel b = niveles[i + 1];
            if (!a.existe || !b.existe)
                continue;

            float x = (a.limites.max.x + b.limites.min.x) / 2f;
            float abajo = Mathf.Min(a.limites.min.y, b.limites.min.y) - 10f;
            float arriba = Mathf.Max(a.limites.max.y, b.limites.max.y) + 10f;

            GameObject pared = new GameObject("Paso cerrado entre el nivel " + a.numero + " y el " + b.numero);
            pared.transform.SetParent(transform);
            pared.transform.position = new Vector3(x, (abajo + arriba) / 2f, 0f);
            BoxCollider2D col = pared.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, arriba - abajo);
        }
    }

    // ------------------------------------------------------------ Bucle principal

    private void Update()
    {
        if (jugador == null)
            return;

        int n = NivelEn(jugador.transform.position.x);

        if (ocupado || jugador.EstaMuerto || Time.timeScale == 0f || VentanaAviso.EstaAbierta || MenuPausa.Abierto)
        {
            ActualizarBarraJefe(n);
            return;
        }

        // Entrada a un nivel
        if (n != nivelActual)
        {
            nivelActual = n;
            if (n == 0 && !ProgresoHistoria.Tiene("prologo_voss"))
            {
                Lanzar(InicioPrologo());
                return;
            }
            if (n >= 1 && !ProgresoHistoria.Tiene("nivel_" + n))
            {
                Lanzar(EntradaNivel(n));
                return;
            }
        }

        if (n == 0)
        {
            RevisarPrologo();
        }
        else if (n >= 1)
        {
            if (n == 1)
            {
                RevisarReloj();
            }
            RevisarJefe(NivelNum(n));
        }

        ActualizarBarraJefe(n);
    }

    private void Lanzar(IEnumerator cuerpo)
    {
        if (!ocupado)
        {
            StartCoroutine(Secuencia(cuerpo));
        }
    }

    // Detiene el juego mientras dura la escena
    private IEnumerator Secuencia(IEnumerator cuerpo)
    {
        ocupado = true;
        Time.timeScale = 0f;
        pantalla.OcultarBarraJefe();

        yield return cuerpo;

        // Un cuadro más en pausa: la tecla que cerró el diálogo no debe hacer saltar o atacar al personaje
        yield return null;
        Time.timeScale = 1f;
        ocupado = false;
    }

    private void AvisarBloqueo(int nivelJefe)
    {
        if (Time.unscaledTime < tiempoAvisoBloqueo + 4f)
            return;
        tiempoAvisoBloqueo = Time.unscaledTime;

        Nivel n = NivelNum(nivelJefe);
        string jefe = n != null ? n.nombreJefe : "al jefe";
        CartelTutorial.MostrarTemporal("EL CAMINO ESTÁ CERRADO", "Derrota a " + jefe + " para seguir adelante.", 4f);
    }

    // ------------------------------------------------------------ Prólogo

    private IEnumerator InicioPrologo()
    {
        ProgresoHistoria.Marcar("prologo_voss");

        pantalla.FondoInmediato(Color.black, 1f);
        yield return pantalla.Titulo("PRÓLOGO", "El encargo", 2.5f);

        pantalla.Centro(IconosHistoria.Obtener("telefono"), Color.white, 260f);
        yield return pantalla.Dialogo("prologo_voss");
        pantalla.OcultarCentro();

        yield return pantalla.Fondo(Color.black, 0f, 1f);
    }

    private void RevisarPrologo()
    {
        float x = jugador.transform.position.x;

        // Todo pasa en la guarida (etapa 3): primero el altar con las dos reliquias...
        if (hayEtapa3 && x >= etapa3.min.x && !altarCreado)
        {
            CrearAltar();
        }
        if (altarCreado && !ProgresoHistoria.Tiene("prologo_altar") && x >= posicionAltar.x - 1.2f
            && Mathf.Abs(jugador.transform.position.y - posicionAltar.y) < 4f)
        {
            Lanzar(Altar());
            return;
        }

        // ...y más adelante, ya con la alarma sonando, los del culto lo encuentran
        if (!ProgresoHistoria.Tiene("prologo_altar"))
            return;

        if (hayEtapa3 && x >= etapa3.min.x && !encuentroCreado && !ProgresoHistoria.Tiene("prologo_encuentro"))
        {
            CrearEncuentro();
        }
        if (encuentroCreado && !ProgresoHistoria.Tiene("prologo_encuentro") && x >= posicionEncuentro.x - 5f)
        {
            Lanzar(Encuentro());
        }
    }

    private void CrearAltar()
    {
        altarCreado = true;
        if (!BuscarSueloCerca(etapa3, etapa3.min.x + 8f, 1f, out Vector2 suelo))
            return;

        float alto = AlturaJugador();
        posicionAltar = suelo;

        CrearSprite("Pedestal (Ojo)", IconosHistoria.Obtener("pedestal"), suelo + new Vector2(-0.45f * alto, 0f), alto * 0.45f, Color.white, true);
        CrearSprite("Pedestal (llave)", IconosHistoria.Obtener("pedestal"), suelo + new Vector2(0.45f * alto, 0f), alto * 0.45f, Color.white, true);

        if (!ProgresoHistoria.Tiene("prologo_altar"))
        {
            ojoAltar = CrearSprite("Ojo de Ithara", IconosHistoria.Obtener("ojo"), suelo + new Vector2(-0.45f * alto, alto * 0.47f), alto * 0.22f, Color.white, true);
            llaveAltar = CrearSprite("Fragmento-llave", IconosHistoria.Obtener("llave"), suelo + new Vector2(0.45f * alto, alto * 0.47f), alto * 0.14f, Color.white, true);
        }
    }

    private IEnumerator Altar()
    {
        ProgresoHistoria.Marcar("prologo_altar");
        yield return pantalla.Dialogo("prologo_altar");

        if (ojoAltar != null) Destroy(ojoAltar);
        if (llaveAltar != null) Destroy(llaveAltar);

        // Suena la alarma
        for (int i = 0; i < 3; i++)
        {
            yield return pantalla.Destello(new Color(0.9f, 0.05f, 0.05f), 0.45f);
        }
        yield return pantalla.Titulo("¡ALARMA!", "Huye del relicario", 1.6f);
        yield return pantalla.Dialogo("prologo_alarma");
    }

    private void CrearEncuentro()
    {
        encuentroCreado = true;
        // Más adelante dentro de la misma guarida (pasada la mitad)
        float xEncuentro = Mathf.Lerp(etapa3.min.x, etapa3.max.x, 0.55f);
        if (!BuscarSueloCerca(etapa3, xEncuentro, 1f, out Vector2 suelo))
            return;

        // Los discípulos miden lo mismo que Michael; el Sumo Sacerdote, bastante más
        float alto = AlturaVisibleMichael();
        posicionEncuentro = suelo;

        personajesEncuentro.Add(CrearPersonaje("Sumo Sacerdote (escena)", spriteSumo, suelo, alto * AltoSumo, true));
        personajesEncuentro.Add(CrearPersonaje("Adorador (escena)", spriteAdorador, suelo + new Vector2(alto * 1.3f, 0f), alto, true));
        personajesEncuentro.Add(CrearPersonaje("Adorador (escena)", spriteAdorador, suelo + new Vector2(alto * 2.1f, 0f), alto, true));
    }

    private IEnumerator Encuentro()
    {
        ProgresoHistoria.Marcar("prologo_encuentro");
        yield return pantalla.Dialogo("prologo_encuentro");

        // Lo dejan ir: los personajes se desvanecen
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
        {
            foreach (SpriteRenderer sr in personajesEncuentro)
            {
                if (sr != null)
                {
                    Color c = sr.color;
                    sr.color = new Color(c.r, c.g, c.b, 1f - t);
                }
            }
            yield return null;
        }
        foreach (SpriteRenderer sr in personajesEncuentro)
        {
            if (sr != null) Destroy(sr.gameObject);
        }
        personajesEncuentro.Clear();
    }

    // Final del prólogo (la pantalla ya está en negro: la oscureció el portal)
    private IEnumerator Trampa()
    {
        ProgresoHistoria.Marcar("prologo_trampa");

        pantalla.FondoInmediato(Color.black, 1f);
        pantalla.Centro(IconosHistoria.Obtener("ojo"), Color.white, 240f);
        yield return pantalla.Dialogo("prologo_trampa");

        pantalla.Centro(IconosHistoria.Obtener("ojo_roto"), Color.white, 240f);
        yield return pantalla.Destello(new Color(1f, 0.1f, 0.05f), 1.2f);
        yield return pantalla.Dialogo("prologo_fisura");
        pantalla.OcultarCentro();

        yield return pantalla.Destello(new Color(0.8f, 0f, 0.05f), 1.5f);
        yield return pantalla.Titulo("TEMPORA", "", 3f);

        pantalla.FondoInmediato(Color.black, 0f); // Debajo sigue el negro del portal, que se aclara solo
    }

    // ------------------------------------------------------------ Niveles

    private IEnumerator EntradaNivel(int numero)
    {
        ProgresoHistoria.Marcar("nivel_" + numero);
        Nivel n = NivelNum(numero);

        yield return pantalla.Titulo("NIVEL " + numero, n.nombre, 2.8f);

        string escena = "n" + numero + "_intro";
        if (GuionHistoria.Existe(escena))
        {
            yield return pantalla.Dialogo(escena);
        }

        // Checkpoint en la entrada del nivel
        SistemaCheckpoint.RegistrarNivel(jugador.transform.position);
    }

    // Nivel 1: el cadáver de una bestia que lleva un reloj
    private void RevisarReloj()
    {
        Nivel n = NivelNum(1);
        if (!relojCreado)
        {
            relojCreado = true;
            if (BuscarSueloCerca(n.limites, n.limites.min.x + 6.5f, 1f, out Vector2 suelo))
            {
                float alto = AlturaJugador();
                posicionReloj = suelo;
                if (spriteBestia != null)
                {
                    GameObject cuerpo = CrearSprite("Bestia muerta (con reloj)", spriteBestia, suelo, alto * 1.1f, new Color(0.55f, 0.6f, 0.58f), false);
                    cuerpo.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    SpriteRenderer sr = cuerpo.GetComponent<SpriteRenderer>();
                    cuerpo.transform.position = new Vector3(suelo.x, suelo.y + sr.bounds.extents.y * 0.6f, 0f);
                }
                CrearSprite("Reloj", IconosHistoria.Obtener("reloj"), suelo + new Vector2(alto * 0.45f, alto * 0.05f), alto * 0.16f, Color.white, true);
            }
            else
            {
                posicionReloj = new Vector3(float.MaxValue, 0f, 0f);
            }
        }

        if (!ProgresoHistoria.Tiene("n1_reloj") && Mathf.Abs(jugador.transform.position.x - posicionReloj.x) < 1.5f
            && Mathf.Abs(jugador.transform.position.y - posicionReloj.y) < 2.5f)
        {
            ProgresoHistoria.Marcar("n1_reloj");
            Lanzar(pantalla.Dialogo("n1_reloj"));
        }
    }

    // ------------------------------------------------------------ Jefes

    private void RevisarJefe(Nivel n)
    {
        if (n == null || n.jefe == null || n.jefeObjeto == null)
            return;

        Vector3 pj = jugador.transform.position;
        Vector3 pb = n.jefeObjeto.transform.position;
        float distancia = n.numero == 5 ? 15f : 10f;

        // Presentación antes de pelear
        if (!ProgresoHistoria.Tiene("jefe_" + n.numero + "_intro") && !n.jefe.EstaMuerto
            && Mathf.Abs(pj.x - pb.x) < distancia && Mathf.Abs(pj.y - pb.y) < 6f)
        {
            ProgresoHistoria.Marcar("jefe_" + n.numero + "_intro");
            Lanzar(pantalla.Dialogo("n" + n.numero + "_jefe"));
            return;
        }

        // Nivel 5: momentos dentro del combate final
        if (n.numero == 5 && !n.jefe.EstaMuerto)
        {
            if (!ProgresoHistoria.Tiene("n5_grieta") && n.jefe.VidaFraccion < 0.97f)
            {
                ProgresoHistoria.Marcar("n5_grieta");
                Lanzar(pantalla.Dialogo("n5_grieta"));
                return;
            }
            if (!ProgresoHistoria.Tiene("n5_devoto") && n.jefe.VidaFraccion <= 0.5f)
            {
                ProgresoHistoria.Marcar("n5_devoto");
                Lanzar(Devoto());
                return;
            }
        }

        if (n.jefe.EstaMuerto)
        {
            n.posicionJefe = n.jefeObjeto.transform.position;
            n.jefe = null;
            n.jefeObjeto = null;
            Lanzar(n.numero == 5 ? Final(n) : Derrota(n));
        }
    }

    private void ActualizarBarraJefe(int nivel)
    {
        Nivel n = NivelNum(nivel);
        bool mostrar = !ocupado && n != null && n.jefe != null && n.jefeObjeto != null && !(n.jefeObjeto is BossFinal)
            && !n.jefe.EstaMuerto && ProgresoHistoria.Tiene("jefe_" + n.numero + "_intro")
            && Mathf.Abs(jugador.transform.position.x - n.jefeObjeto.transform.position.x) < 14f;

        if (mostrar)
        {
            pantalla.MostrarBarraJefe(n.nombreJefe);
            pantalla.ActualizarBarraJefe(n.jefe.VidaFraccion);
        }
        else
        {
            pantalla.OcultarBarraJefe();
        }
    }

    private IEnumerator Derrota(Nivel n)
    {
        // Deja ver la animación de muerte
        Time.timeScale = 1f;
        yield return new WaitForSecondsRealtime(1.4f);
        Time.timeScale = 0f;

        yield return pantalla.Dialogo("n" + n.numero + "_derrota");

        // Escena interior (nivel 1): Michael frente a una silueta en un vacío negro
        string interior = "n" + n.numero + "_interior";
        if (GuionHistoria.Existe(interior))
        {
            yield return pantalla.Fondo(Color.black, 0.95f, 0.8f);
            pantalla.Centro(spriteMichael, GuionHistoria.ColorFragmento(n.fragmento), 340f);
            yield return pantalla.Dialogo(interior);
            pantalla.OcultarCentro();
            yield return pantalla.Fondo(Color.black, 0f, 0.6f);
        }

        yield return DespertarFragmento(n.fragmento);

        // La silueta del Sumo Sacerdote cuenta los fragmentos
        yield return Silueta("n" + n.numero + "_silueta");

        ProgresoHistoria.Marcar("jefe_" + n.numero);
        CrearPortalSalida(n);
        SistemaCheckpoint.RegistrarNivel(jugador.transform.position);
        CartelTutorial.MostrarTemporal("CAMINO ABIERTO", "Entra en la fisura roja para seguir al siguiente nivel.", 5f);
    }

    private IEnumerator DespertarFragmento(string id)
    {
        ProgresoHistoria.Marcar("frag_" + id);
        pantalla.ActualizarFragmentos();

        yield return pantalla.Fondo(Color.black, 0.75f, 0.5f);
        pantalla.Centro(IconosHistoria.Obtener("frag_" + id), Color.white, 200f, 330f);
        yield return pantalla.Titulo(GuionHistoria.NombreFragmento(id), "Fragmento despertado · " + GuionHistoria.DescripcionFragmento(id), 2.6f);
        pantalla.OcultarCentro();
        yield return pantalla.Fondo(Color.black, 0f, 0.5f);
    }

    private IEnumerator Silueta(string escena)
    {
        Camera cam = Camera.main;
        GameObject silueta = null;
        if (cam != null && spriteSumo != null)
        {
            Vector3 p = cam.ViewportToWorldPoint(new Vector3(0.82f, 0.62f, 0f));
            p.z = 0f;
            silueta = CrearSprite("Silueta del Sumo Sacerdote", spriteSumo, p, AlturaVisibleMichael() * AltoSumo, new Color(0.12f, 0.01f, 0.02f, 0f), false);
            SpriteRenderer sr = silueta.GetComponent<SpriteRenderer>();
            sr.sortingOrder = 50;

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                sr.color = new Color(0.12f, 0.01f, 0.02f, t * 0.9f);
                yield return null;
            }
        }

        yield return pantalla.Dialogo(escena);

        if (silueta != null)
        {
            SpriteRenderer sr = silueta.GetComponent<SpriteRenderer>();
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime)
            {
                sr.color = new Color(0.12f, 0.01f, 0.02f, (1f - t) * 0.9f);
                yield return null;
            }
            Destroy(silueta);
        }
    }

    private IEnumerator Devoto()
    {
        yield return pantalla.Destello(new Color(0.7f, 0f, 0.05f), 0.8f);
        yield return pantalla.Fondo(new Color(0.15f, 0f, 0.02f), 0.6f, 0.6f);
        yield return pantalla.Dialogo("n5_devoto");
        yield return DespertarFragmento("devoto");
        yield return pantalla.Fondo(Color.black, 0f, 0.5f);
    }

    private IEnumerator Final(Nivel n)
    {
        Time.timeScale = 1f;
        yield return new WaitForSecondsRealtime(1.8f);
        Time.timeScale = 0f;

        ProgresoHistoria.Marcar("jefe_5");
        yield return pantalla.Dialogo("n5_derrota");

        // El fragmento se activa: destello blanco y regreso
        yield return pantalla.Fondo(Color.white, 1f, 1.2f);
        yield return new WaitForSecondsRealtime(0.6f);
        yield return pantalla.Fondo(Color.black, 1f, 1.5f);

        // Escena final (aquí puede ir la cinemática final)
        yield return pantalla.Dialogo("final");
        yield return new WaitForSecondsRealtime(1f);
        yield return pantalla.Titulo("FIN", "", 3f);
        yield return pantalla.Creditos();

        // Terminado: la próxima partida empieza de cero
        SistemaCheckpoint.Borrar();
        Habilidades.Reiniciar();
        Time.timeScale = 1f;

        if (Application.CanStreamedLevelBeLoaded(EscenaMenu))
        {
            SceneManager.LoadScene(EscenaMenu);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // ------------------------------------------------------------ Portal de salida de cada nivel

    private void CrearPortalSalida(Nivel n)
    {
        if (n.portal != null || n.numero >= 5)
            return;

        Vector3 p = n.posicionJefe;
        if (n.existe && BuscarSueloCerca(n.limites, p.x, 1f, out Vector2 suelo))
        {
            p = suelo;
        }

        float alto = AlturaJugador() * 1.9f;
        GameObject portal = CrearSprite("Fisura hacia el nivel " + (n.numero + 1), IconosHistoria.Obtener("portal"), (Vector2)p, alto, Color.white, true);
        portal.transform.position = new Vector3(p.x, p.y + alto / 2f, 0f);

        BoxCollider2D col = portal.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        PortalHistoria script = portal.AddComponent<PortalHistoria>();
        script.Configurar(this, n.numero);
        n.portal = portal;
    }

    public void CruzarPortal(int nivel)
    {
        if (ocupado || jugador == null || jugador.EstaMuerto)
            return;
        Lanzar(IrAlNivel(nivel + 1));
    }

    private IEnumerator IrAlNivel(int numero)
    {
        Nivel n = NivelNum(numero);
        if (n == null || !n.existe)
            yield break;

        yield return pantalla.Fondo(Color.black, 1f, 0.6f);

        if (BuscarSueloCerca(n.limites, n.limites.min.x + 2.5f, 1f, out Vector2 suelo))
        {
            Vector3 destino = PosicionSobreSuelo(jugador.gameObject, suelo);
            Teleport.MoverJugador(rbJugador, jugador.transform, destino);
            SistemaCheckpoint.RegistrarNivel(destino);
        }

        yield return new WaitForSecondsRealtime(0.3f);
        yield return pantalla.Fondo(Color.black, 0f, 0.6f);
    }

    // ------------------------------------------------------------ Utilidades

    private float AlturaJugador()
    {
        return colJugador != null ? Mathf.Max(0.3f, colJugador.bounds.size.y) : 1f;
    }

    // Busca un piso firme cerca de x (probando a uno y otro lado). direccion: hacia dónde se prueba primero (+1 derecha, -1 izquierda).
    // Elige la superficie más baja de esa columna (el piso principal), evitando zonas de daño.
    private bool BuscarSueloCerca(Bounds zona, float x, float direccion, out Vector2 suelo)
    {
        float[] desplazamientos = { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f };
        foreach (float d in desplazamientos)
        {
            float xx = Mathf.Clamp(x + d * direccion, zona.min.x + 0.8f, zona.max.x - 0.8f);
            if (BuscarSuelo(zona, xx, out suelo))
                return true;
        }
        suelo = Vector2.zero;
        return false;
    }

    // Arena del jefe: el piso más ancho de la segunda mitad del nivel (a igual ancho, el más bajo)
    private bool BuscarArena(Bounds zona, out Vector2 suelo)
    {
        suelo = Vector2.zero;
        float mejor = float.NegativeInfinity;
        float desde = Mathf.Lerp(zona.min.x, zona.max.x, 0.5f);

        for (float x = zona.max.x - 2f; x >= desde; x -= 0.5f)
        {
            RaycastHit2D[] golpes = Physics2D.RaycastAll(new Vector2(x, zona.max.y - 0.1f), Vector2.down, zona.size.y);
            foreach (RaycastHit2D g in golpes)
            {
                if (!EsPisoValido(g, zona))
                    continue;

                Bounds b = g.collider.bounds;
                float ancho = Mathf.Min(b.max.x, zona.max.x) - Mathf.Max(b.min.x, zona.min.x);
                float puntaje = Mathf.Min(ancho, 8f) - 0.05f * (g.point.y - zona.min.y);
                if (puntaje > mejor)
                {
                    mejor = puntaje;
                    float cx = Mathf.Clamp(b.center.x, Mathf.Max(b.min.x, desde) + 0.8f, Mathf.Min(b.max.x, zona.max.x) - 0.8f);
                    suelo = new Vector2(cx, g.point.y);
                }
            }
        }
        return mejor > float.NegativeInfinity;
    }

    private static bool EsPisoValido(RaycastHit2D g, Bounds zona)
    {
        if (g.collider == null || g.collider.isTrigger || g.distance <= 0f || g.normal.y < 0.5f)
            return false;
        if (g.collider.attachedRigidbody != null && g.collider.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
            return false;
        if (g.point.y < zona.min.y + 0.3f)
            return false;
        return !HayPeligro(g.point + Vector2.up * 0.3f);
    }

    private bool BuscarSuelo(Bounds zona, float x, out Vector2 suelo)
    {
        suelo = Vector2.zero;
        bool hay = false;

        Vector2 origen = new Vector2(x, zona.max.y - 0.1f);
        RaycastHit2D[] golpes = Physics2D.RaycastAll(origen, Vector2.down, zona.size.y);
        foreach (RaycastHit2D g in golpes)
        {
            if (g.collider == null || g.collider.isTrigger || g.distance <= 0f || g.normal.y < 0.5f)
                continue;
            if (g.collider.attachedRigidbody != null && g.collider.attachedRigidbody.bodyType == RigidbodyType2D.Dynamic)
                continue;
            if (g.point.y < zona.min.y + 0.3f)
                continue;
            if (HayPeligro(g.point + Vector2.up * 0.3f))
                continue;

            if (!hay || g.point.y < suelo.y)
            {
                suelo = g.point;
                hay = true;
            }
        }
        return hay;
    }

    private static bool HayPeligro(Vector2 punto)
    {
        foreach (Collider2D c in Physics2D.OverlapCircleAll(punto, 0.4f))
        {
            if (c != null && c.GetComponent<Peligro>() != null)
                return true;
        }
        return false;
    }

    // Posición del objeto para que sus pies queden sobre el suelo
    private static Vector3 PosicionSobreSuelo(GameObject objeto, Vector2 suelo)
    {
        Collider2D col = objeto.GetComponent<Collider2D>();
        float pies = col != null ? objeto.transform.position.y - col.bounds.min.y : 0.5f;
        return new Vector3(suelo.x, suelo.y + pies + 0.05f, objeto.transform.position.z);
    }

    // Sprite decorativo apoyado en el suelo (abajo = true) o centrado en el punto, con la altura indicada en unidades
    private GameObject CrearSprite(string nombre, Sprite sprite, Vector2 punto, float alto, Color color, bool abajo)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        if (spriteJugador != null)
        {
            sr.sortingLayerID = spriteJugador.sortingLayerID;
            sr.sortingOrder = spriteJugador.sortingOrder - 1;
        }

        // Se mide la parte visible del dibujo (sin el borde transparente de la imagen), así todos los personajes
        // se comparan por lo que realmente se ve
        LimitesVisibles(sprite, out float abajoVisible, out float altoSprite);
        float escala = altoSprite > 0f ? alto / altoSprite : 1f;
        go.transform.localScale = new Vector3(escala, escala, 1f);

        float subir = abajo ? -abajoVisible * escala : 0f;
        go.transform.position = new Vector3(punto.x, punto.y + subir, 0f);
        return go;
    }

    // Altura visible (y dónde empieza por abajo) de un sprite, en unidades locales: usa el contorno ajustado del sprite
    private static void LimitesVisibles(Sprite sprite, out float abajo, out float alto)
    {
        abajo = 0f;
        alto = 1f;
        if (sprite == null)
            return;

        Vector2[] vertices = sprite.vertices;
        if (vertices == null || vertices.Length == 0)
        {
            abajo = sprite.bounds.min.y;
            alto = sprite.bounds.size.y;
            return;
        }

        float min = float.PositiveInfinity, max = float.NegativeInfinity;
        foreach (Vector2 v in vertices)
        {
            min = Mathf.Min(min, v.y);
            max = Mathf.Max(max, v.y);
        }
        abajo = min;
        alto = Mathf.Max(0.01f, max - min);
    }

    // Altura visible de Michael en el mundo ahora mismo (con su escala del mapa)
    private float AlturaVisibleMichael()
    {
        if (spriteJugador == null || spriteJugador.sprite == null)
            return AlturaJugador();

        LimitesVisibles(spriteJugador.sprite, out _, out float alto);
        return alto * Mathf.Abs(spriteJugador.transform.lossyScale.y);
    }

    // Personaje quieto de una escena, mirando hacia el jugador (que llega por la izquierda)
    private SpriteRenderer CrearPersonaje(string nombre, Sprite sprite, Vector2 suelo, float alto, bool mirarIzquierda)
    {
        if (sprite == null)
        {
            sprite = IconosHistoria.Obtener("silueta");
        }
        GameObject go = CrearSprite(nombre, sprite, suelo, alto, Color.white, true);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        sr.flipX = mirarIzquierda;
        return sr;
    }
}
