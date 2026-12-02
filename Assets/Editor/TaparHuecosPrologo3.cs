using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Herramientas > Tapar huecos del Prólogo 3
// En el Prólogo 3 hay bloques de piedra más altos que el piso: al inicio, en la unión de los dos mapas (el medio) y al final.
// Sus plataformas son de un solo sentido y no tenían nada debajo: caminando por el piso bajo, el personaje pasaba
// por debajo de ellas y caía al vacío. Esta herramienta pone un bloque sólido bajo cada una, desde su borde de arriba
// hasta más abajo del piso, así el personaje choca con el bloque y tiene que saltar para subirse.
// Se puede repetir: borra los rellenos de una ejecución anterior antes de crearlos de nuevo.
public static class TaparHuecosPrologo3
{
    private const string NombreRelleno = "Relleno sólido";
    private static readonly string[] Grupos =
    {
        "Pisos y plataformas - Prologo-3_0",
        "Pisos y plataformas - prologo-3-2_0",
    };

    private const float DiferenciaMinima = 0.3f;     // Un piso cuenta como "más bajo" si está al menos esto por debajo
    private const float ProfundidadBajoElPiso = 3f;  // Hasta dónde baja el relleno por debajo del piso más bajo

    private struct Pieza
    {
        public float x0, x1, arriba;
        public Transform grupo;
    }

    [MenuItem("Herramientas/Tapar huecos del Prólogo 3")]
    public static void Tapar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Prólogo 3", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        List<Transform> grupos = new List<Transform>();
        foreach (string nombre in Grupos)
        {
            GameObject g = GameObject.Find(nombre);
            if (g != null)
            {
                grupos.Add(g.transform);
            }
        }

        if (grupos.Count == 0)
        {
            EditorUtility.DisplayDialog("Prólogo 3", "No encontré en la escena los grupos de pisos del Prólogo 3.", "Ok");
            return;
        }

        // Se borra lo creado en una ejecución anterior
        foreach (Transform g in grupos)
        {
            for (int i = g.childCount - 1; i >= 0; i--)
            {
                Transform hijo = g.GetChild(i);
                if (hijo.name == NombreRelleno)
                {
                    Undo.DestroyObjectImmediate(hijo.gameObject);
                }
            }
        }

        // Pisos y plataformas de los dos mapas (las rampas giradas no cuentan)
        List<Pieza> pisos = new List<Pieza>();
        foreach (Transform g in grupos)
        {
            foreach (BoxCollider2D col in g.GetComponentsInChildren<BoxCollider2D>())
            {
                if (col.isTrigger || !col.enabled || !col.gameObject.activeInHierarchy)
                    continue;
                if (Quaternion.Angle(col.transform.rotation, Quaternion.identity) > 0.5f)
                    continue;

                Vector3 centro = col.transform.TransformPoint(col.offset);
                Vector2 tamano = Vector2.Scale(col.size, new Vector2(Mathf.Abs(col.transform.lossyScale.x), Mathf.Abs(col.transform.lossyScale.y)));
                pisos.Add(new Pieza
                {
                    x0 = centro.x - tamano.x / 2f,
                    x1 = centro.x + tamano.x / 2f,
                    arriba = centro.y + tamano.y / 2f,
                    grupo = g,
                });
            }
        }

        if (pisos.Count == 0)
        {
            EditorUtility.DisplayDialog("Prólogo 3", "Los grupos del Prólogo 3 no tienen plataformas.", "Ok");
            return;
        }

        float pisoMasBajo = float.PositiveInfinity;
        foreach (Pieza p in pisos)
        {
            pisoMasBajo = Mathf.Min(pisoMasBajo, p.arriba);
        }

        // Partes de las plataformas altas que no tienen ningún piso más bajo debajo: ahí está el vacío
        List<Pieza> huecos = new List<Pieza>();
        foreach (Pieza p in pisos)
        {
            if (p.arriba < pisoMasBajo + DiferenciaMinima)
                continue; // Es el piso principal

            List<Vector2> libres = new List<Vector2> { new Vector2(p.x0, p.x1) };
            foreach (Pieza q in pisos)
            {
                if (q.arriba > p.arriba - DiferenciaMinima)
                    continue; // No está claramente más abajo

                libres = Restar(libres, q.x0, q.x1);
            }

            foreach (Vector2 l in libres)
            {
                if (l.y - l.x > 0.05f)
                {
                    huecos.Add(new Pieza { x0 = l.x, x1 = l.y, arriba = p.arriba, grupo = p.grupo });
                }
            }
        }

        // Los huecos que se tocan forman un solo bloque (con el borde de arriba más alto)
        huecos.Sort((a, b) => a.x0.CompareTo(b.x0));
        List<Pieza> bloques = new List<Pieza>();
        foreach (Pieza h in huecos)
        {
            if (bloques.Count > 0 && h.x0 <= bloques[bloques.Count - 1].x1 + 0.05f)
            {
                Pieza ultimo = bloques[bloques.Count - 1];
                ultimo.x1 = Mathf.Max(ultimo.x1, h.x1);
                ultimo.arriba = Mathf.Max(ultimo.arriba, h.arriba);
                bloques[bloques.Count - 1] = ultimo;
            }
            else
            {
                bloques.Add(h);
            }
        }

        float abajo = pisoMasBajo - ProfundidadBajoElPiso;
        System.Text.StringBuilder resumen = new System.Text.StringBuilder();

        foreach (Pieza b in bloques)
        {
            float ancho = b.x1 - b.x0;
            float alto = b.arriba - abajo;

            GameObject go = new GameObject(NombreRelleno);
            Undo.RegisterCreatedObjectUndo(go, "Tapar huecos del Prólogo 3");
            go.transform.SetParent(b.grupo, true);
            go.transform.position = new Vector3((b.x0 + b.x1) / 2f, abajo + alto / 2f, 0f);
            go.transform.rotation = Quaternion.identity;
            go.layer = b.grupo.gameObject.layer;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            Vector3 escala = go.transform.lossyScale;
            col.size = new Vector2(ancho / Mathf.Abs(escala.x), alto / Mathf.Abs(escala.y));

            resumen.Append($"\n  x {b.x0:F2} a {b.x1:F2}, borde de arriba en y {b.arriba:F2}");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        string mensaje = bloques.Count == 0
            ? "No encontré huecos bajo las plataformas del Prólogo 3."
            : $"Puse {bloques.Count} bloque(s) sólido(s) bajo las plataformas altas del Prólogo 3:{resumen}\n\nGuarda la escena con Ctrl+S.";
        Debug.Log(mensaje);
        EditorUtility.DisplayDialog("Prólogo 3", mensaje, "Ok");
    }

    // Quita el tramo [a, b] de la lista de tramos libres
    private static List<Vector2> Restar(List<Vector2> tramos, float a, float b)
    {
        List<Vector2> resultado = new List<Vector2>();
        foreach (Vector2 t in tramos)
        {
            if (b <= t.x || a >= t.y)
            {
                resultado.Add(t);
                continue;
            }
            if (a > t.x)
            {
                resultado.Add(new Vector2(t.x, a));
            }
            if (b < t.y)
            {
                resultado.Add(new Vector2(b, t.y));
            }
        }
        return resultado;
    }
}
