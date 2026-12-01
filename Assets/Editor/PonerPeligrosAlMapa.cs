using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coloca sobre el mapa nuevo las zonas de ácido (matan) y de fuego (quitan vida).
// Es independiente de "Poner Suelos y Cámara al Mapa", así no se pierden los ajustes que hayas hecho a los suelos.
public static class PonerPeligrosAlMapa
{
    private const string NombreImagen = "Ruta de acero entre ruinas ardientes";
    private const string NombreGrupo = "Peligros del mapa nuevo";

    // Tamaño de la imagen sobre la que se midieron las zonas
    private const float RefAncho = 1004f;
    private const float RefAlto = 1566f;

    private const float RecortePx = 6f; // Se achican un poco los lados para que no se sienta injusto rozar el borde

    private struct Zona
    {
        public float x0, y0, x1, y1;

        public Zona(float x0, float y0, float x1, float y1)
        {
            this.x0 = x0;
            this.y0 = y0;
            this.x1 = x1;
            this.y1 = y1;
        }
    }

    // Piscinas de ácido (px de la imagen: izquierda, arriba, derecha, abajo)
    private static readonly Zona[] Acidos =
    {
        new Zona(293, 838, 443, 878),   // Cubierta grande, piscina izquierda
        new Zona(703, 848, 773, 878),   // Cubierta grande, piscina derecha
        new Zona(280, 1433, 493, 1480), // Suelo del fondo, piscina izquierda
        new Zona(690, 1443, 757, 1475), // Suelo del fondo, piscina derecha
    };

    // Llamas
    private static readonly Zona[] Fuegos =
    {
        new Zona(633, 603, 720, 647),   // Plataforma con fuego (arriba)
        new Zona(650, 797, 693, 850),   // Cubierta grande, llama izquierda
        new Zona(753, 803, 800, 847),   // Cubierta grande, llama derecha
        new Zona(633, 1203, 707, 1243), // Plataforma con fuego (abajo)
        new Zona(657, 1397, 700, 1447), // Suelo del fondo, llama izquierda
        new Zona(753, 1407, 800, 1447), // Suelo del fondo, llama derecha
    };

    [MenuItem("Herramientas/Poner Ácido y Fuego al Mapa")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Peligros", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        SpriteRenderer mapa = BuscarMapa();
        if (mapa == null)
        {
            EditorUtility.DisplayDialog("Peligros", "No encontré en la escena el mapa nuevo ('" + NombreImagen + "').", "Ok");
            return;
        }

        Transform t = mapa.transform;
        Vector2 tamano = new Vector2(
            mapa.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            mapa.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(mapa.sprite.bounds.center);

        float izquierda = centro.x - tamano.x / 2f;
        float arriba = centro.y + tamano.y / 2f;
        float ux = tamano.x / RefAncho;
        float uy = tamano.y / RefAlto;

        // Se borra lo creado en una ejecución anterior para poder repetir la herramienta
        GameObject anterior = GameObject.Find(NombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner peligros del mapa");

        foreach (Zona z in Acidos)
        {
            CrearZona(grupo.transform, "Ácido", Peligro.Tipo.Acido, z, izquierda, arriba, ux, uy);
        }
        foreach (Zona z in Fuegos)
        {
            CrearZona(grupo.transform, "Fuego", Peligro.Tipo.Fuego, z, izquierda, arriba, ux, uy);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log($"Peligros colocados: {Acidos.Length} piscinas de ácido (matan) y {Fuegos.Length} zonas de fuego (quitan vida). Guarda la escena con Ctrl+S.");
    }

    private static void CrearZona(Transform padre, string nombre, Peligro.Tipo tipo, Zona z,
        float izquierda, float arriba, float ux, float uy)
    {
        float x0 = z.x0 + RecortePx;
        float x1 = z.x1 - RecortePx;

        float ancho = (x1 - x0) * ux;
        float alto = (z.y1 - z.y0) * uy;
        float centroX = izquierda + (x0 + x1) / 2f * ux;
        float centroY = arriba - (z.y0 + z.y1) / 2f * uy;

        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(centroX, centroY, 0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(ancho, alto);

        Peligro peligro = go.AddComponent<Peligro>();
        SerializedObject so = new SerializedObject(peligro);
        so.FindProperty("tipo").enumValueIndex = (int)tipo;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SpriteRenderer BuscarMapa()
    {
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            bool porSprite = sr.sprite != null && sr.sprite.name.StartsWith(NombreImagen);
            bool porNombre = sr.sprite != null && sr.gameObject.name.StartsWith("Ruta de acero");
            if (porSprite || porNombre)
                return sr;
        }
        return null;
    }
}
