using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Arma el prólogo como tutorial: paredes invisibles en los bordes de cada mapa, un portal al final de cada uno
// (con fundido) que lleva a la entrada del siguiente, y avisos con los controles básicos.
// Se puede repetir: borra lo que creó la vez anterior.
public static class ArmarPrologo
{
    private const string NombreGrupo = "Prologo - portales y tutorial";
    private const string NombreGrupoViejo = "Prologo - limites, portales y tutorial"; // Nombre de la versión anterior (con paredes)
    private const string SiguienteDelUltimo = "Ruta de acero entre ruinas ardientes"; // Mapa al que lleva el último portal

    // En el orden en que se juegan (de izquierda a derecha en la escena)
    // Prólogo completo, en orden. Luego se pasa a "Ruta de acero entre ruinas ardientes".
    private static readonly string[] Mapas =
    {
        "Prologo-1", "prologo-1-2", "Progolo-2", "prologo-2-2", "Prologo-3", "prologo-3-2"
    };

    // Mapas del juego principal (la cámara los usa como límites, como al principio) y su tamaño de personaje
    private static readonly string[] MapasRuta =
    {
        "Ruta de acero entre ruinas ardientes", "ruta de acero entre ruinas ardientes 2"
    };

    private const float FactorPrologo = 2.5f; // Tamaño del personaje durante todo el prólogo
    private const float FactorRuta = 1f;      // Tamaño en la Ruta de acero (el tamaño con el que se diseñó ese mapa)

    private struct Aviso
    {
        public float desde, hasta; // Fracción del ancho del mapa
        public string titulo, texto;
        public bool dash, golpe, parry; // Habilidades que desbloquea al entrar

        public Aviso(float desde, float hasta, string titulo, string texto, bool dash = false, bool golpe = false, bool parry = false)
        {
            this.desde = desde;
            this.hasta = hasta;
            this.titulo = titulo;
            this.texto = texto;
            this.dash = dash;
            this.golpe = golpe;
            this.parry = parry;
        }
    }

    // Una etapa = dos mapas unidos que forman un solo mapa grande (ver UnirMapasPrologo). Los carteles se reparten por todo su ancho.
    private static readonly Aviso[][] Avisos =
    {
        // Etapa 1 (Prologo-1 + prologo-1-2): caminar, saltar y doble salto. Todo lo demás está bloqueado.
        new[]
        {
            new Aviso(0.03f, 0.22f, "MOVERSE", "A / D  (o las flechas)  para caminar"),
            new Aviso(0.22f, 0.45f, "SALTAR", "ESPACIO para saltar\nESPACIO otra vez en el aire para el doble salto"),
            new Aviso(0.45f, 0.78f, "PRACTICA", "Combina caminar, salto y doble salto\npara avanzar por la ciudad"),
            new Aviso(0.78f, 0.95f, "SIGUE ADELANTE", "Cruza el portal al final del mapa"),
        },
        // Etapa 2 (Progolo-2 + prologo-2-2): se desbloquea el dash
        new[]
        {
            new Aviso(0.03f, 0.45f, "¡NUEVA HABILIDAD: DASH!", "SHIFT = dash hacia adelante\nQ = dash hacia atrás", dash: true),
            new Aviso(0.45f, 0.78f, "PRACTICA EL DASH", "Usa SHIFT o Q para avanzar rápido\ny cruzar los huecos"),
            new Aviso(0.78f, 0.95f, "SIGUE ADELANTE", "Cruza el portal al final del mapa"),
        },
        // Etapa 3 (Prologo-3 + prologo-3-2): solo historia, sin ventanas de tutorial y sin habilidades nuevas
        new Aviso[0],
    };
    // Primer mapa del juego: una habilidad por zona, a medida que se avanza (el golpe primero, luego el parry).
    // Las zonas se miden desde el borde izquierdo del mapa, en unidades.
    private struct AvisoRutaZona
    {
        public float desde, hasta;
        public Aviso aviso;

        public AvisoRutaZona(float desde, float hasta, Aviso aviso)
        {
            this.desde = desde;
            this.hasta = hasta;
            this.aviso = aviso;
        }
    }

    private static readonly AvisoRutaZona[] ZonasRuta =
    {
        new AvisoRutaZona(0.2f, 1.5f, new Aviso(0f, 1f, "¡NUEVA HABILIDAD: GOLPE!", "J o clic izquierdo = golpear con el palo", golpe: true)),
        new AvisoRutaZona(1.5f, 2.8f, new Aviso(0f, 1f, "¡NUEVA HABILIDAD: PARRY!", "E = parry: devuelve al enemigo sus proyectiles", parry: true)),
    };

    [MenuItem("Herramientas/Armar Prólogo (Portales y Tutorial)")]
    public static void Armar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Prólogo", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        // Se buscan los mapas por nombre de imagen
        List<SpriteRenderer> todos = Object.FindObjectsByType<SpriteRenderer>().ToList();
        List<SpriteRenderer> prologo = new List<SpriteRenderer>();
        foreach (string nombre in Mapas)
        {
            SpriteRenderer sr = todos.FirstOrDefault(s => s.sprite != null && Base(s.gameObject.name).Equals(nombre, System.StringComparison.OrdinalIgnoreCase));
            if (sr == null)
            {
                EditorUtility.DisplayDialog("Prólogo", "No encontré el mapa '" + nombre + "_0' en la escena.", "Ok");
                return;
            }
            prologo.Add(sr);
        }

        SpriteRenderer despues = todos.FirstOrDefault(s => s.sprite != null && Base(s.gameObject.name).Equals(SiguienteDelUltimo, System.StringComparison.OrdinalIgnoreCase));

        // Se borra lo de la ejecución anterior, incluida la versión vieja que traía paredes
        foreach (string nombreGrupo in new[] { NombreGrupo, NombreGrupoViejo })
        {
            GameObject anterior = GameObject.Find(nombreGrupo);
            if (anterior != null)
            {
                Undo.DestroyObjectImmediate(anterior);
            }
        }
        Physics2D.SyncTransforms();

        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Armar prólogo");

        // Etapas: cada una son dos mapas unidos (A + B) que se juegan como un solo mapa grande.
        // El portal solo va al final de la etapa, no entre sus dos mapas. Las paredes las pones tú.
        int etapas = prologo.Count / 2;
        float[] dentroIzq = new float[etapas];
        float[] dentroDer = new float[etapas];
        for (int e = 0; e < etapas; e++)
        {
            dentroIzq[e] = prologo[2 * e].bounds.min.x + 0.7f;
            dentroDer[e] = prologo[2 * e + 1].bounds.max.x - 0.7f;
        }

        // Entradas (donde aparece el jugador al empezar cada etapa)
        List<Transform> entradas = new List<Transform>();
        List<string> sinPiso = new List<string>();
        for (int e = 0; e < etapas; e++)
        {
            Bounds b = prologo[2 * e].bounds;
            float x = dentroIzq[e] + 2.5f;
            float y = Suelo(b, x, jugador, out bool estimado) + 0.9f; // Cae un poquito: el personaje es grande en el prólogo
            if (estimado)
            {
                sinPiso.Add(prologo[2 * e].gameObject.name);
            }
            entradas.Add(Crear("Entrada " + (e + 1) + " - " + prologo[2 * e].gameObject.name, grupo.transform, new Vector3(x, y, 0f)).transform);
        }

        Transform entradaFinal = null;
        if (despues != null)
        {
            Bounds b = despues.bounds;
            float x = b.min.x + 1.5f;
            // Este mapa es muy alto y tiene cubiertas arriba: se usa el piso de más abajo, no la primera superficie desde arriba
            float y = SueloMasBajo(b, x, jugador, out bool estimado) + 0.6f;
            if (estimado)
            {
                sinPiso.Add(despues.gameObject.name);
            }
            entradaFinal = Crear("Entrada - " + despues.gameObject.name, grupo.transform, new Vector3(x, y, 0f)).transform;
        }

        int portales = 0;
        int avisos = 0;
        for (int e = 0; e < etapas; e++)
        {
            Bounds a = prologo[2 * e].bounds;
            Bounds bFinal = prologo[2 * e + 1].bounds;
            float centroY = (Mathf.Min(a.min.y, bFinal.min.y) + Mathf.Max(a.max.y, bFinal.max.y)) / 2f;
            float altoTotal = Mathf.Max(a.max.y, bFinal.max.y) - Mathf.Min(a.min.y, bFinal.min.y);

            GameObject carpeta = Crear("Etapa " + (e + 1) + " - " + prologo[2 * e].gameObject.name + " + " + prologo[2 * e + 1].gameObject.name,
                grupo.transform, Vector3.zero);

            // Portal solo al final de la etapa
            Transform destino = e + 1 < etapas ? entradas[e + 1] : entradaFinal;
            if (destino != null)
            {
                float x = dentroDer[e] - 1.0f;
                float piso = Suelo(bFinal, x, jugador, out bool _);

                GameObject portal = Crear("Portal al final de la etapa", carpeta.transform, new Vector3(x, piso + 4f, 0f));
                BoxCollider2D col = portal.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.2f, 8f);

                // Mismo Teleport que usa la tapa del tanque
                Teleport paso = portal.AddComponent<Teleport>();
                SerializedObject so = new SerializedObject(paso);
                so.FindProperty("destinoB").objectReferenceValue = destino;
                so.ApplyModifiedPropertiesWithoutUndo();
                portales++;
            }

            // Carteles del tutorial repartidos por todo el mapa grande
            foreach (Aviso av in Avisos[e])
            {
                float ancho = dentroDer[e] - dentroIzq[e];
                float x0 = dentroIzq[e] + av.desde * ancho;
                float x1 = dentroIzq[e] + av.hasta * ancho;

                GameObject zona = Crear("Aviso - " + av.titulo, carpeta.transform, new Vector3((x0 + x1) / 2f, centroY, 0f));
                BoxCollider2D col = zona.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(x1 - x0, altoTotal);

                TutorialAviso aviso = zona.AddComponent<TutorialAviso>();
                SerializedObject so = new SerializedObject(aviso);
                so.FindProperty("titulo").stringValue = av.titulo;
                so.FindProperty("texto").stringValue = av.texto;
                so.FindProperty("desbloqueaDash").boolValue = av.dash;
                so.FindProperty("desbloqueaGolpe").boolValue = av.golpe;
                so.FindProperty("desbloqueaParry").boolValue = av.parry;
                so.ApplyModifiedPropertiesWithoutUndo();
                avisos++;
            }
        }
        // Primer mapa del juego: golpe y parry se enseñan y desbloquean uno tras otro, cada uno en su zona
        if (despues != null)
        {
            Bounds b = despues.bounds;
            foreach (AvisoRutaZona z in ZonasRuta)
            {
                float x0 = b.min.x + z.desde;
                float x1 = b.min.x + z.hasta;

                GameObject zona = Crear("Aviso - " + z.aviso.titulo, grupo.transform, new Vector3((x0 + x1) / 2f, b.center.y, 0f));
                BoxCollider2D col = zona.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(x1 - x0, b.size.y);

                TutorialAviso aviso = zona.AddComponent<TutorialAviso>();
                SerializedObject so = new SerializedObject(aviso);
                so.FindProperty("titulo").stringValue = z.aviso.titulo;
                so.FindProperty("texto").stringValue = z.aviso.texto;
                so.FindProperty("desbloqueaDash").boolValue = z.aviso.dash;
                so.FindProperty("desbloqueaGolpe").boolValue = z.aviso.golpe;
                so.FindProperty("desbloqueaParry").boolValue = z.aviso.parry;
                so.ApplyModifiedPropertiesWithoutUndo();
                avisos++;
            }
        }

        // Cámara como al principio (solo conoce los mapas de la Ruta) y tamaño del personaje por mapa
        bool camaraRestaurada = RestaurarCamara();
        int conEscala = ConfigurarEscala(jugador);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        string aviso2 = sinPiso.Count > 0
            ? " OJO: no encontré piso en " + string.Join(", ", sinPiso) + " (usé una altura estimada): corre antes 'Poner Pisos y Plataformas'."
            : "";
        Debug.Log($"Prólogo armado: {prologo.Count} mapas (sin paredes), {portales} portales y {avisos} zonas de tutorial. " +
                  $"Tamaño del personaje configurado en {conEscala} mapas (prólogo x{FactorPrologo}, Ruta x{FactorRuta}). " +
                  (camaraRestaurada ? "Cámara restaurada a los mapas de la Ruta." : "No pude restaurar la cámara (no encontré Main Camera o los mapas de la Ruta).") +
                  (despues == null ? " " : "") +
                  (despues == null ? " No encontré el mapa que sigue al último, así que el último portal no se creó." : "") +
                  aviso2 + " Guarda la escena con Ctrl+S.");
    }

    // La cámara vuelve a conocer solo los mapas de la Ruta (como al principio). En el prólogo y demás zonas sigue al personaje sin límites.
    public static bool RestaurarCamara()
    {
        Camera camara = Camera.main;
        Camarafollow seguimiento = camara != null ? camara.GetComponent<Camarafollow>() : null;
        if (seguimiento == null)
            return false;

        List<SpriteRenderer> ruta = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (sr.sprite == null)
                continue;

            string nombre = Base(sr.gameObject.name);
            if (MapasRuta.Any(n => n.Equals(nombre, System.StringComparison.OrdinalIgnoreCase)))
            {
                ruta.Add(sr);
            }
        }

        if (ruta.Count == 0)
            return false;

        SerializedObject so = new SerializedObject(seguimiento);
        EscribirLista(so.FindProperty("fondosMapa"), ruta.OrderBy(s => s.bounds.center.x).ToArray());
        Undo.RecordObject(seguimiento, "Restaurar cámara");
        so.ApplyModifiedProperties();
        return true;
    }

    // Tamaño del personaje: prólogo x2.5 (completo) y Ruta x1. Es el único lugar que escribe esa lista.
    public static int ConfigurarEscala(VidaPersonaje jugador)
    {
        if (jugador == null)
            return 0;

        EscalaPorMapa escala = jugador.GetComponent<EscalaPorMapa>();
        if (escala == null)
        {
            escala = Undo.AddComponent<EscalaPorMapa>(jugador.gameObject);
        }

        SerializedObject so = new SerializedObject(escala);
        SerializedProperty lista = so.FindProperty("mapas");

        // Se conservan los factores que ya hayas cambiado a mano en el Inspector
        Dictionary<Object, float> previos = new Dictionary<Object, float>();
        for (int i = 0; i < lista.arraySize; i++)
        {
            SerializedProperty e = lista.GetArrayElementAtIndex(i);
            Object mapa = e.FindPropertyRelative("mapa").objectReferenceValue;
            if (mapa != null)
            {
                previos[mapa] = e.FindPropertyRelative("factor").floatValue;
            }
        }

        List<(SpriteRenderer sr, float factor)> nuevos = new List<(SpriteRenderer, float)>();
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (sr.sprite == null)
                continue;

            string nombre = Base(sr.gameObject.name);
            float factor;
            if (Mapas.Any(n => n.Equals(nombre, System.StringComparison.OrdinalIgnoreCase)))
            {
                factor = FactorPrologo;
            }
            else if (MapasRuta.Any(n => n.Equals(nombre, System.StringComparison.OrdinalIgnoreCase)))
            {
                factor = FactorRuta;
            }
            else
            {
                continue;
            }

            nuevos.Add((sr, previos.TryGetValue(sr, out float anterior) ? anterior : factor));
        }

        lista.arraySize = nuevos.Count;
        for (int i = 0; i < nuevos.Count; i++)
        {
            SerializedProperty e = lista.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("mapa").objectReferenceValue = nuevos[i].sr;
            e.FindPropertyRelative("factor").floatValue = nuevos[i].factor;
        }

        so.ApplyModifiedProperties();
        return nuevos.Count;
    }

    private static string Base(string nombre)
    {
        return Regex.Replace(nombre, @"_\d+$", "");
    }

    private static GameObject Crear(string nombre, Transform padre, Vector3 posicion)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = posicion;
        return go;
    }

    private static void CrearPared(string nombre, Transform padre, Bounds mapa, float x)
    {
        GameObject pared = Crear(nombre, padre, new Vector3(x, mapa.center.y, 0f));
        BoxCollider2D col = pared.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.6f, mapa.size.y + 6f);
    }

    private static void EscribirLista(SerializedProperty lista, SpriteRenderer[] valores)
    {
        lista.arraySize = valores.Length;
        for (int i = 0; i < valores.Length; i++)
        {
            lista.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
        }
    }

    // Como Suelo, pero devuelve el collider sólido más bajo bajo esa x (el piso del fondo)
    private static float SueloMasBajo(Bounds mapa, float x, VidaPersonaje jugador, out bool estimado)
    {
        estimado = false;

        RaycastHit2D[] impactos = Physics2D.RaycastAll(new Vector2(x, mapa.max.y), Vector2.down, mapa.size.y + 2f);
        foreach (RaycastHit2D impacto in impactos.OrderByDescending(i => i.distance))
        {
            if (impacto.collider == null || impacto.collider.isTrigger)
                continue;

            if (jugador != null && impacto.collider.transform.IsChildOf(jugador.transform))
                continue;

            return impacto.point.y;
        }

        estimado = true;
        return mapa.max.y - 0.885f * mapa.size.y;
    }

    // Altura del piso bajo una x: se baja desde arriba del mapa hasta el primer collider sólido
    private static float Suelo(Bounds mapa, float x, VidaPersonaje jugador, out bool estimado)
    {
        estimado = false;

        RaycastHit2D[] impactos = Physics2D.RaycastAll(new Vector2(x, mapa.max.y), Vector2.down, mapa.size.y + 2f);
        foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
        {
            if (impacto.collider == null || impacto.collider.isTrigger)
                continue;

            if (jugador != null && impacto.collider.transform.IsChildOf(jugador.transform))
                continue;

            return impacto.point.y;
        }

        estimado = true;
        return mapa.max.y - 0.885f * mapa.size.y;
    }
}
