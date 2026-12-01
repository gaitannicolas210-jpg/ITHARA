using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Coloca puntos de viaje (checkpoints) sobre los mapas, y permite agregar más a mano.
public static class PonerPuntosDeViaje
{
    private const string NombreBase = "ruta de acero entre ruinas ardientes";
    private const string NombreMapa2 = "ruta de acero entre ruinas ardientes 2";
    private const string NombreGrupo = "Puntos de viaje";

    // Tamaño de las imágenes (se trabaja en fracciones)
    private const float Mapa1Ancho = 1004f, Mapa1Alto = 1566f;
    private const float Mapa2Ancho = 941f, Mapa2Alto = 1672f;

    private struct Punto
    {
        public string nombre;
        public float x, y; // Píxeles de la imagen; y es la superficie donde se pisa

        public Punto(string nombre, float x, float y)
        {
            this.nombre = nombre;
            this.x = x;
            this.y = y;
        }
    }

    private static readonly Punto[] PuntosMapa1 =
    {
        new Punto("Inicio", 60, 1295),               // Techo del edificio caído (donde empieza el jugador)
        new Punto("Suelo del mapa 1", 560, 1452),
        new Punto("Cubierta del mapa 1", 540, 852),
        new Punto("Tanque verde", 690, 197),         // Cerca de la tapa del tubo
    };

    private static readonly Punto[] PuntosMapa2 =
    {
        new Punto("Cubierta del mapa 2", 150, 905),
        new Punto("Suelo del mapa 2", 780, 1483),
    };

    [MenuItem("Herramientas/Poner Puntos de Viaje")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Puntos de viaje", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        SpriteRenderer mapa1 = null;
        SpriteRenderer mapa2 = null;

        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (sr.sprite == null)
                continue;

            bool esMapa = sr.sprite.name.StartsWith(NombreBase, StringComparison.OrdinalIgnoreCase)
                || sr.gameObject.name.StartsWith(NombreBase, StringComparison.OrdinalIgnoreCase);
            if (!esMapa)
                continue;

            bool es2 = sr.sprite.name.StartsWith(NombreMapa2, StringComparison.OrdinalIgnoreCase)
                || sr.gameObject.name.StartsWith(NombreMapa2, StringComparison.OrdinalIgnoreCase);

            if (es2)
                mapa2 = sr;
            else
                mapa1 = sr;
        }

        if (mapa1 == null && mapa2 == null)
        {
            EditorUtility.DisplayDialog("Puntos de viaje", "No encontré los mapas en la escena.", "Ok");
            return;
        }

        GameObject anterior = GameObject.Find(NombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner puntos de viaje");

        int total = 0;

        if (mapa1 != null)
        {
            total += CrearPuntos(grupo.transform, mapa1, Mapa1Ancho, Mapa1Alto, PuntosMapa1);
        }
        if (mapa2 != null)
        {
            total += CrearPuntos(grupo.transform, mapa2, Mapa2Ancho, Mapa2Alto, PuntosMapa2);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log($"Puntos de viaje colocados: {total}. Tocar uno lo activa y lo guarda como checkpoint; con F se abre el menú de viaje. Guarda la escena con Ctrl+S.");
    }

    // Menú para agregar un punto de viaje más en el centro de la vista de la escena
    [MenuItem("GameObject/2D Object/Punto de viaje", false, 22)]
    public static void CrearPunto()
    {
        GameObject go = new GameObject("Punto de viaje");

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.8f, 1.2f);
        col.offset = new Vector2(0f, 0.6f);

        PuntoDeViaje punto = go.AddComponent<PuntoDeViaje>();
        PonerNombre(punto, NombreUnico("Punto de viaje"));

        SceneView vista = SceneView.lastActiveSceneView;
        if (vista != null)
        {
            Vector3 pivote = vista.pivot;
            go.transform.position = new Vector3(pivote.x, pivote.y, 0f);
        }

        Undo.RegisterCreatedObjectUndo(go, "Crear punto de viaje");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static int CrearPuntos(Transform padre, SpriteRenderer mapa, float refAncho, float refAlto, Punto[] puntos)
    {
        Transform t = mapa.transform;
        Vector2 tamano = new Vector2(
            mapa.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            mapa.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(mapa.sprite.bounds.center);

        float izquierda = centro.x - tamano.x / 2f;
        float arriba = centro.y + tamano.y / 2f;

        foreach (Punto p in puntos)
        {
            GameObject go = new GameObject("Punto de viaje - " + p.nombre);
            go.transform.SetParent(padre);
            go.transform.position = new Vector3(
                izquierda + p.x / refAncho * tamano.x,
                arriba - p.y / refAlto * tamano.y,
                0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 1.2f);
            col.offset = new Vector2(0f, 0.6f);

            PuntoDeViaje punto = go.AddComponent<PuntoDeViaje>();
            PonerNombre(punto, p.nombre);
        }

        return puntos.Length;
    }

    private static void PonerNombre(PuntoDeViaje punto, string nombre)
    {
        SerializedObject so = new SerializedObject(punto);
        so.FindProperty("nombre").stringValue = nombre;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Cada punto necesita un nombre distinto: "Punto de viaje", "Punto de viaje 2", ...
    private static string NombreUnico(string basico)
    {
        PuntoDeViaje[] existentes = Object.FindObjectsByType<PuntoDeViaje>();
        string candidato = basico;
        int numero = 2;

        while (Array.Exists(existentes, e => new SerializedObject(e).FindProperty("nombre").stringValue == candidato))
        {
            candidato = basico + " " + numero;
            numero++;
        }

        return candidato;
    }
}
