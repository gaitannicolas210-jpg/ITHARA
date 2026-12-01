using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Convierte la tapa del tanque verde (mapa 1) en un teleport que sale por el otro extremo del tanque (mapa 2),
// y pone un teleport de regreso en ese extremo.
public static class PonerTuboTeleport
{
    private const string NombreBase = "ruta de acero entre ruinas ardientes";
    private const string NombreMapa2 = "ruta de acero entre ruinas ardientes 2";
    private const string NombreGrupo = "Tubo del tanque";

    // Tamaño de las imágenes (se trabaja en fracciones, así que sirve aunque se reemplacen por versiones reescaladas)
    private const float Mapa1Ancho = 1004f, Mapa1Alto = 1566f;
    private const float Mapa2Ancho = 941f, Mapa2Alto = 1672f;

    // Mapa 1: tapa del tanque (vista de frente) y la cubierta donde se pisa
    private const float TapaX = 830f;
    private const float CubiertaMapa1Y = 197f;
    private const float LlegadaMapa1X = 755f;   // Donde aparece al volver (a la izquierda de la tapa)

    // Mapa 2: extremo del tanque, la cubierta y el punto de salida
    private const float ExtremoMapa2X = 235f;
    private const float CubiertaMapa2Y = 208f;
    private const float SalidaMapa2X = 300f;   // Donde aparece al salir (a la derecha del extremo)

    private const float AnchoTapa = 0.7f;      // Tamaño de la zona de teleport, en unidades
    private const float AnchoExtremo = 0.4f;
    private const float AltoZona = 0.9f;

    [MenuItem("Herramientas/Poner Teleport en la Tapa del Tanque")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Tubo", "Sal del modo Play antes de usar esta herramienta.", "Ok");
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

        if (mapa1 == null || mapa2 == null)
        {
            EditorUtility.DisplayDialog("Tubo", "No encontré los dos mapas ('Ruta de acero entre ruinas ardientes' y '... 2') en la escena.", "Ok");
            return;
        }

        // El teleport de la tapa: el que ya lleva hacia adelante
        Teleport entrada = null;
        foreach (Teleport tp in Object.FindObjectsByType<Teleport>())
        {
            if (tp.name == "Tubo regreso")
                continue;

            if (tp.Destino != null && tp.Destino.name != "Tubo - salida (mapa 1)"
                && tp.Destino.position.x > tp.transform.position.x + 1f)
            {
                entrada = tp;
                break;
            }
            if (tp.Destino != null && tp.Destino.name == "Tubo - salida (mapa 2)")
            {
                entrada = tp; // Ya estaba configurado de una ejecución anterior
                break;
            }
        }

        if (entrada == null)
        {
            EditorUtility.DisplayDialog("Tubo", "No encontré el teleport 'A' que estaba en la tapa.", "Ok");
            return;
        }

        // Posiciones en el mundo
        Rect r1 = RectMundo(mapa1);
        Rect r2 = RectMundo(mapa2);

        Vector2 tapa = new Vector2(
            r1.xMin + TapaX / Mapa1Ancho * r1.width,
            r1.yMax - CubiertaMapa1Y / Mapa1Alto * r1.height);
        Vector2 llegadaMapa1 = new Vector2(
            r1.xMin + LlegadaMapa1X / Mapa1Ancho * r1.width,
            tapa.y + 0.4f);

        Vector2 extremo = new Vector2(
            r2.xMin + ExtremoMapa2X / Mapa2Ancho * r2.width,
            r2.yMax - CubiertaMapa2Y / Mapa2Alto * r2.height);
        Vector2 salidaMapa2 = new Vector2(
            r2.xMin + SalidaMapa2X / Mapa2Ancho * r2.width,
            extremo.y + 0.4f);

        // Se borra lo creado en una ejecución anterior
        GameObject anterior = GameObject.Find(NombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner tubo teleport");

        Transform destinoMapa2 = CrearMarcador(grupo.transform, "Tubo - salida (mapa 2)", salidaMapa2);
        Transform destinoMapa1 = CrearMarcador(grupo.transform, "Tubo - salida (mapa 1)", llegadaMapa1);

        // --- Tapa (mapa 1): entra y sale por el otro extremo del tanque (mapa 2) ---
        Undo.RecordObject(entrada.transform, "Mover teleport");
        entrada.transform.position = new Vector3(tapa.x, tapa.y + AltoZona / 2f, entrada.transform.position.z);

        BoxCollider2D colEntrada = entrada.GetComponent<BoxCollider2D>();
        if (colEntrada != null)
        {
            Undo.RecordObject(colEntrada, "Agrandar teleport");
            colEntrada.isTrigger = true;
            colEntrada.offset = Vector2.zero;
            colEntrada.size = new Vector2(AnchoTapa / Mathf.Max(0.0001f, Mathf.Abs(entrada.transform.lossyScale.x)),
                AltoZona / Mathf.Max(0.0001f, Mathf.Abs(entrada.transform.lossyScale.y)));
        }

        AsignarDestino(entrada, destinoMapa2);

        // --- Extremo del tanque (mapa 2): regresa a la tapa ---
        GameObject regreso = new GameObject("Tubo regreso");
        regreso.transform.SetParent(grupo.transform);
        regreso.transform.position = new Vector3(extremo.x, extremo.y + AltoZona / 2f, 0f);

        BoxCollider2D colRegreso = regreso.AddComponent<BoxCollider2D>();
        colRegreso.isTrigger = true;
        colRegreso.size = new Vector2(AnchoExtremo, AltoZona);

        Teleport tpRegreso = regreso.AddComponent<Teleport>();
        AsignarDestino(tpRegreso, destinoMapa1);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log("Tubo listo: la tapa del tanque (teleport '" + entrada.name + "') lleva al otro extremo, en el mapa 2, y allá hay un teleport de regreso. " +
                  "El teleport 'A' ya no lleva a 'tp B' (el nivel tóxico). Guarda la escena con Ctrl+S.");
    }

    private static Rect RectMundo(SpriteRenderer sr)
    {
        Transform t = sr.transform;
        Vector2 tamano = new Vector2(
            sr.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            sr.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(sr.sprite.bounds.center);
        return new Rect(centro.x - tamano.x / 2f, centro.y - tamano.y / 2f, tamano.x, tamano.y);
    }

    private static Transform CrearMarcador(Transform padre, string nombre, Vector2 posicion)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(posicion.x, posicion.y, 0f);
        return go.transform;
    }

    private static void AsignarDestino(Teleport teleport, Transform destino)
    {
        SerializedObject so = new SerializedObject(teleport);
        so.FindProperty("destinoB").objectReferenceValue = destino;
        so.ApplyModifiedProperties();
    }
}
