using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pone un teleport al final del recorrido jugable de cada mapa grande (los que van después del prólogo) que lleva
// al inicio del mapa que sigue. Es el mismo Teleport del prólogo y de la tapa del tanque: la pantalla se oscurece,
// el jugador cambia de mapa en negro y la imagen vuelve poco a poco.
//
// Orden actual del proyecto (de izquierda a derecha en la escena). Cada "mapa grande" son los dos dibujos que se ven unidos:
//   1. Ruta de acero            = Ruta de acero entre ruinas ardientes + ... 2
//   2. Complejo industrial      = Plataformas Complejo industrial + Extensión industrial entre nubes2.0
//   3. Puerto industrial        = Puerto industrial bajo un cielo tormentoso + Continuación del puerto industrial en píxeles
//   4. Fortaleza y puente       = Fortaleza en ruinas bajo la tormenta + fondo1Ampliado
//   5. Ruinas bajo el ojo carmesí = Ruinas bajo el ojo carmesí + fondo5 ampliado5
// Solo toca lo que crea esta herramienta (el grupo "Teleports entre mapas"): no mueve nada de lo que ya tienes.
// Se puede repetir: borra el grupo anterior y lo vuelve a crear.
public static class PonerTeleportsMapas
{
    private const string NombreGrupo = "Teleports entre mapas";

    private struct MapaGrande
    {
        public string nombre;
        public string[] partes;

        public MapaGrande(string nombre, params string[] partes)
        {
            this.nombre = nombre;
            this.partes = partes;
        }
    }

    private static readonly MapaGrande[] Mapas =
    {
        new MapaGrande("Ruta de acero", "Ruta de acero entre ruinas ardientes", "ruta de acero entre ruinas ardientes 2"),
        new MapaGrande("Complejo industrial", "Plataformas Complejo industrial", "Extensión industrial entre nubes2.0"),
        new MapaGrande("Puerto industrial", "Puerto industrial bajo un cielo tormentoso", "Continuación del puerto industrial en píxeles"),
        new MapaGrande("Fortaleza y puente", "Fortaleza en ruinas bajo la tormenta", "fondo1Ampliado"),
        new MapaGrande("Ruinas bajo el ojo carmesí", "Ruinas bajo el ojo carmesí", "fondo5 ampliado5"),
    };

    private const float AnchoZona = 1.2f;       // Ancho del teleport (el alto cubre todo el mapa: se activa en cualquier piso del final)
    private const float MargenFinal = 0.4f;     // Cuánto antes del último borde pisable queda el centro del teleport
    private const float AnchoPlano = 0.7f;      // Un piso cuenta como pisable si es plano a cada lado de este tamaño
    private const float AlturaAparicion = 0.6f; // El jugador aparece un poquito sobre el piso y cae

    [MenuItem("Herramientas/Poner Teleports Entre Mapas")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Teleports", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        List<SpriteRenderer> todos = Object.FindObjectsByType<SpriteRenderer>().Where(s => s.sprite != null).ToList();

        // Se comprueba que estén todos los dibujos antes de crear nada
        List<Bounds> limites = new List<Bounds>();
        foreach (MapaGrande mapa in Mapas)
        {
            Bounds? b = null;
            foreach (string parte in mapa.partes)
            {
                SpriteRenderer sr = todos.FirstOrDefault(s => Base(s.gameObject.name).Equals(parte, System.StringComparison.OrdinalIgnoreCase));
                if (sr == null)
                {
                    EditorUtility.DisplayDialog("Teleports", "No encontré el mapa '" + parte + "_0' en la escena.", "Ok");
                    return;
                }

                if (b == null)
                {
                    b = sr.bounds;
                }
                else
                {
                    Bounds unido = b.Value;
                    unido.Encapsulate(sr.bounds);
                    b = unido;
                }
            }
            limites.Add(b.Value);
        }

        // Se borra lo creado en una ejecución anterior
        GameObject anterior = GameObject.Find(NombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }
        Physics2D.SyncTransforms();

        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner teleports entre mapas");

        // Puntos de aparición: el inicio de cada mapa (menos el primero, al que ya se llega por otro camino)
        Transform[] inicios = new Transform[Mapas.Length];
        List<string> avisos = new List<string>();
        for (int i = 1; i < Mapas.Length; i++)
        {
            Vector2 punto = BuscarInicio(limites[i], jugador, out bool estimado);
            inicios[i] = Marcador("Inicio - " + Mapas[i].nombre, grupo.transform, punto).transform;
            if (estimado)
            {
                avisos.Add("no encontré piso al inicio de '" + Mapas[i].nombre + "'");
            }
        }

        // Un teleport al final de cada mapa que lleva al inicio del siguiente
        int creados = 0;
        List<string> resumen = new List<string>();
        for (int i = 0; i < Mapas.Length - 1; i++)
        {
            Bounds b = limites[i];
            Vector2 fin = BuscarFinal(b, jugador, out bool estimado);
            if (estimado)
            {
                avisos.Add("no encontré piso al final de '" + Mapas[i].nombre + "'");
            }

            GameObject go = new GameObject("Teleport - final de " + Mapas[i].nombre + " a " + Mapas[i + 1].nombre);
            go.transform.SetParent(grupo.transform);
            go.transform.position = new Vector3(fin.x, b.center.y, 0f);

            BoxCollider2D caja = go.AddComponent<BoxCollider2D>();
            caja.isTrigger = true;
            caja.size = new Vector2(AnchoZona, b.size.y);

            // El mismo Teleport del prólogo y de la tapa del tanque (con fundido a negro)
            Teleport paso = go.AddComponent<Teleport>();
            SerializedObject so = new SerializedObject(paso);
            so.FindProperty("destinoB").objectReferenceValue = inicios[i + 1];
            so.FindProperty("conFundido").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            creados++;
            resumen.Add($"{Mapas[i].nombre} (x={fin.x:F1}) -> {Mapas[i + 1].nombre} (x={inicios[i + 1].position.x:F1}, y={inicios[i + 1].position.y:F1})");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log($"Teleports entre mapas: {creados} creados.\n  " + string.Join("\n  ", resumen) +
                  $"\nEl último mapa ({Mapas[Mapas.Length - 1].nombre}) no tiene teleport porque no hay un mapa después." +
                  (avisos.Count > 0 ? "\nOJO: " + string.Join("; ", avisos) + " (usé una altura estimada)." : "") +
                  "\nRevisa en la escena los marcadores 'Inicio - ...' del grupo '" + NombreGrupo + "' y muévelos si hace falta. Guarda con Ctrl+S.");
    }

    // ------------------------------------------------------------ Búsqueda de pisos

    // Final del recorrido: el borde pisable más a la derecha del mapa (de derecha a izquierda, el primer sitio con piso plano)
    private static Vector2 BuscarFinal(Bounds b, VidaPersonaje jugador, out bool estimado)
    {
        float limite = b.min.x + b.size.x * 0.5f;
        for (float x = b.max.x - AnchoPlano - 0.3f; x > limite; x -= 0.2f)
        {
            List<float> pisos = Pisos(b, x, jugador);
            if (pisos.Count > 0)
            {
                estimado = false;
                return new Vector2(x - MargenFinal, pisos.Min());
            }
        }

        estimado = true;
        return new Vector2(b.max.x - 1.5f, b.min.y + 0.115f * b.size.y);
    }

    // Inicio del mapa: el primer sitio pisable desde el borde izquierdo, lejos de peligros (ácido, fuego)
    private static Vector2 BuscarInicio(Bounds b, VidaPersonaje jugador, out bool estimado)
    {
        float limite = b.min.x + b.size.x * 0.4f;
        for (float x = b.min.x + 1.5f; x < limite; x += 0.2f)
        {
            foreach (float y in Pisos(b, x, jugador).OrderBy(p => p))
            {
                Vector2 punto = new Vector2(x, y + AlturaAparicion);
                if (!HayPeligro(punto))
                {
                    estimado = false;
                    return punto;
                }
            }
        }

        estimado = true;
        return new Vector2(b.min.x + 1.5f, b.min.y + 0.115f * b.size.y + AlturaAparicion);
    }

    // Todas las superficies pisables (planas) que hay bajo una x, de arriba abajo
    private static List<float> Pisos(Bounds b, float x, VidaPersonaje jugador)
    {
        List<float> pisos = new List<float>();
        RaycastHit2D[] impactos = Physics2D.RaycastAll(new Vector2(x, b.max.y + 1f), Vector2.down, b.size.y + 2f);

        foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
        {
            if (!Valido(impacto, jugador) || impacto.normal.y < 0.7f || impacto.distance < 0.01f)
                continue;

            if (EsPlano(x, impacto.point.y, jugador) && !pisos.Any(p => Mathf.Abs(p - impacto.point.y) < 0.15f))
            {
                pisos.Add(impacto.point.y);
            }
        }
        return pisos;
    }

    // Plano a ambos lados: así las puntas de pared o los bordes sueltos no cuentan como piso
    private static bool EsPlano(float x, float y, VidaPersonaje jugador)
    {
        foreach (float dx in new[] { -AnchoPlano, AnchoPlano })
        {
            bool hay = false;
            RaycastHit2D[] impactos = Physics2D.RaycastAll(new Vector2(x + dx, y + 0.4f), Vector2.down, 0.8f);
            foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
            {
                if (!Valido(impacto, jugador))
                    continue;

                hay = Mathf.Abs(impacto.point.y - y) < 0.3f;
                break;
            }
            if (!hay)
                return false;
        }
        return true;
    }

    // Sólido de verdad: ni triggers, ni el jugador, ni cosas que se mueven (enemigos, objetos)
    private static bool Valido(RaycastHit2D impacto, VidaPersonaje jugador)
    {
        Collider2D c = impacto.collider;
        if (c == null || c.isTrigger)
            return false;

        if (jugador != null && c.transform.IsChildOf(jugador.transform))
            return false;

        Rigidbody2D rb = c.attachedRigidbody;
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            return false;

        return true;
    }

    private static bool HayPeligro(Vector2 centro)
    {
        foreach (Collider2D c in Physics2D.OverlapBoxAll(centro, new Vector2(1.5f, 2f), 0f))
        {
            if (c.GetComponentInParent<Peligro>() != null)
                return true;
        }
        return false;
    }

    // ------------------------------------------------------------ Utilidades

    private static GameObject Marcador(string nombre, Transform padre, Vector2 posicion)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(posicion.x, posicion.y, 0f);

        // Icono visible en la escena para encontrarlo y moverlo fácilmente
        Texture2D icono = EditorGUIUtility.IconContent("sv_label_3").image as Texture2D;
        if (icono != null)
        {
            EditorGUIUtility.SetIconForObject(go, icono);
        }
        return go;
    }

    private static string Base(string nombre)
    {
        return Regex.Replace(nombre, @"_\d+$", "");
    }
}
