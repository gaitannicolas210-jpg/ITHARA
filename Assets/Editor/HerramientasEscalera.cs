using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HerramientasEscalera
{
    // Crea una zona de escalera en el centro de la vista de la escena, lista para moverla y estirarla sobre una escalera del fondo
    [MenuItem("GameObject/2D Object/Escalera", false, 20)]
    public static void CrearEscalera()
    {
        GameObject go = new GameObject("Escalera");

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.5f, 3f);

        go.AddComponent<Escalera>();

        SceneView vista = SceneView.lastActiveSceneView;
        if (vista != null)
        {
            Vector3 pivote = vista.pivot;
            go.transform.position = new Vector3(pivote.x, pivote.y, 0f);
        }

        Undo.RegisterCreatedObjectUndo(go, "Crear Escalera");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // Crea una plataforma de un solo sentido (se atraviesa desde abajo y de lado, se pisa desde arriba)
    [MenuItem("GameObject/2D Object/Plataforma de un solo sentido", false, 21)]
    public static void CrearPlataforma()
    {
        GameObject go = new GameObject("Plataforma");

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(3f, 0.15f);
        col.usedByEffector = true;

        PlatformEffector2D efecto = go.AddComponent<PlatformEffector2D>();
        efecto.useOneWay = true;
        efecto.useOneWayGrouping = false;
        efecto.useSideFriction = false;
        efecto.useSideBounce = false;
        efecto.surfaceArc = 170f;

        SceneView vista = SceneView.lastActiveSceneView;
        if (vista != null)
        {
            Vector3 pivote = vista.pivot;
            go.transform.position = new Vector3(pivote.x, pivote.y, 0f);
        }

        Undo.RegisterCreatedObjectUndo(go, "Crear Plataforma");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // Agrega el script de escalada al jugador
    [MenuItem("Herramientas/Conectar Escalada")]
    public static void ConectarEscalada()
    {
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador == null)
        {
            Debug.LogError("No se encontró al jugador en la escena.");
            return;
        }

        if (jugador.GetComponent<Escalada>() == null)
        {
            Undo.AddComponent<Escalada>(jugador.gameObject);
            EditorUtility.SetDirty(jugador.gameObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Escalada agregada a " + jugador.name + ". Guarda la escena con Ctrl+S.");
        }
        else
        {
            Debug.Log(jugador.name + " ya tiene el script de escalada.");
        }
    }
}
