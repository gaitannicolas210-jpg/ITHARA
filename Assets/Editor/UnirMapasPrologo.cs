using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Une los mapas del prólogo de dos en dos para que parezca un solo mapa grande, sin solapes ni cortes:
//   Prologo-1 + prologo-1-2,  Progolo-2 + prologo-2-2,  Prologo-3 + prologo-3-2
// El segundo mapa de cada pareja no se mueve: se mueve el primero (y todo lo que está a su izquierda: otras parejas,
// pisos, personaje, cámara...) para que su borde derecho toque justo el borde izquierdo del segundo, y a la misma altura de piso.
// Así lo que está a la derecha (la Ruta de acero) no se toca. Se puede repetir sin problema: si ya están unidos no hace nada.
public static class UnirMapasPrologo
{
    private static readonly string[][] Parejas =
    {
        new[] { "Prologo-1", "prologo-1-2" },
        new[] { "Progolo-2", "prologo-2-2" },
        new[] { "Prologo-3", "prologo-3-2" },
    };

    // Objetos que nunca se mueven
    private static readonly string[] Excluidos =
    {
        "Global Light 2D", "EventSystem", "Main Camera",
        "Prologo - portales y tutorial", "Prologo - limites, portales y tutorial",
    };

    private const float AnchoMaximoDeUnObjeto = 80f; // Un grupo más ancho que esto se revisa hijo por hijo

    [MenuItem("Herramientas/Unir Mapas del Prólogo (sin cortes)")]
    public static void Unir()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Unir mapas", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        List<SpriteRenderer> todos = Object.FindObjectsByType<SpriteRenderer>().ToList();

        // Se comprueba que estén todos antes de mover nada
        foreach (string[] pareja in Parejas)
        {
            foreach (string nombre in pareja)
            {
                if (Buscar(todos, nombre) == null)
                {
                    EditorUtility.DisplayDialog("Unir mapas", "No encontré el mapa '" + nombre + "_0' en la escena.", "Ok");
                    return;
                }
            }
        }

        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        List<string> resumen = new List<string>();
        int parejasUnidas = 0;

        // De derecha a izquierda: así cada empuje solo mueve cosas que todavía no se han unido
        for (int i = Parejas.Length - 1; i >= 0; i--)
        {
            SpriteRenderer a = Buscar(todos, Parejas[i][0]);
            SpriteRenderer b = Buscar(todos, Parejas[i][1]);

            Bounds ba = a.bounds;
            Bounds bb = b.bounds;

            float dx = bb.min.x - ba.max.x;                // Cuánto hay que mover A a la derecha (negativo: se solapan)
            float dy = AlturaPiso(bb, bb.min.x + 2.5f, jugador, out bool pisoB)
                     - AlturaPiso(ba, ba.max.x - 2.5f, jugador, out bool pisoA);
            if (!pisoA || !pisoB)
            {
                dy = bb.min.y - ba.min.y; // Sin pisos: se alinean los bordes de abajo
            }

            if (Mathf.Abs(dx) < 0.01f && Mathf.Abs(dy) < 0.01f)
            {
                resumen.Add($"{Parejas[i][0]} + {Parejas[i][1]}: ya estaban unidos.");
                continue;
            }

            float frontera = (ba.max.x + bb.min.x) / 2f;
            Vector3 desplazamiento = new Vector3(dx, dy, 0f);

            int movidos = Mover(frontera, desplazamiento);
            Physics2D.SyncTransforms();
            parejasUnidas++;

            resumen.Add($"{Parejas[i][0]} + {Parejas[i][1]}: movidos {movidos} objetos ({desplazamiento.x:F2}, {desplazamiento.y:F2})" +
                        (pisoA && pisoB ? "" : " [sin pisos: alineado por el borde de abajo]") + ".");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("Mapas del prólogo unidos:\n  " + string.Join("\n  ", resumen) +
                  "\nVuelve a correr 'Armar Prólogo' para recolocar los portales y los carteles. Guarda la escena con Ctrl+S.");
    }

    private static SpriteRenderer Buscar(List<SpriteRenderer> todos, string nombre)
    {
        return todos.FirstOrDefault(s => s.sprite != null
            && Regex.Replace(s.gameObject.name, @"_\d+$", "").Equals(nombre, System.StringComparison.OrdinalIgnoreCase));
    }

    // Mueve todo lo que queda a la izquierda de la frontera
    private static int Mover(float frontera, Vector3 desplazamiento)
    {
        List<Transform> candidatos = new List<Transform>();
        foreach (GameObject raiz in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Reunir(raiz.transform, frontera, candidatos);
        }

        foreach (Transform t in candidatos)
        {
            Undo.RecordObject(t, "Unir mapas del prólogo");
            t.position += desplazamiento;
        }
        return candidatos.Count;
    }

    private static void Reunir(Transform t, float frontera, List<Transform> candidatos)
    {
        if (Excluidos.Contains(t.name))
            return;

        bool tieneLimites = Limites(t, out Bounds b);

        // Grupos enormes (por ejemplo, uno con cosas de muchos mapas): se decide hijo por hijo
        if (tieneLimites && b.size.x > AnchoMaximoDeUnObjeto && t.childCount > 0)
        {
            foreach (Transform hijo in t)
            {
                Reunir(hijo, frontera, candidatos);
            }
            return;
        }

        float x = tieneLimites ? b.center.x : t.position.x;
        if (x < frontera)
        {
            candidatos.Add(t);
        }
    }

    private static bool Limites(Transform t, out Bounds limites)
    {
        bool hay = false;
        limites = new Bounds(t.position, Vector3.zero);

        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
        {
            if (!hay)
            {
                limites = r.bounds;
                hay = true;
            }
            else
            {
                limites.Encapsulate(r.bounds);
            }
        }

        foreach (Collider2D c in t.GetComponentsInChildren<Collider2D>())
        {
            Bounds cb = c.bounds;
            if (!hay)
            {
                limites = cb;
                hay = true;
            }
            else
            {
                limites.Encapsulate(cb);
            }
        }

        return hay;
    }

    // Altura del piso bajo una x (primer collider sólido desde arriba)
    private static float AlturaPiso(Bounds mapa, float x, VidaPersonaje jugador, out bool encontrado)
    {
        Physics2D.SyncTransforms();
        encontrado = false;

        RaycastHit2D[] impactos = Physics2D.RaycastAll(new Vector2(x, mapa.max.y), Vector2.down, mapa.size.y + 2f);
        foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
        {
            if (impacto.collider == null || impacto.collider.isTrigger)
                continue;

            if (jugador != null && impacto.collider.transform.IsChildOf(jugador.transform))
                continue;

            encontrado = true;
            return impacto.point.y;
        }

        return 0f;
    }
}
