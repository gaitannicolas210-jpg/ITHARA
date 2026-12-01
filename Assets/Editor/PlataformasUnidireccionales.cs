using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlataformasUnidireccionales
{
    private const float AlturaMaxima = 0.5f; // Solo las tiras delgadas se vuelven plataformas; los bloques altos siguen sólidos

    [MenuItem("Herramientas/Plataformas Unidireccionales")]
    public static void Aplicar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Plataformas", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        int convertidas = 0;
        int omitidas = 0;

        BoxCollider2D[] colliders = Object.FindObjectsByType<BoxCollider2D>();
        foreach (BoxCollider2D col in colliders)
        {
            if (!col.gameObject.name.StartsWith("suelo", System.StringComparison.OrdinalIgnoreCase))
                continue;

            float altoMundo = col.size.y * Mathf.Abs(col.transform.lossyScale.y);
            if (col.isTrigger || altoMundo > AlturaMaxima)
            {
                omitidas++;
                continue;
            }

            PlatformEffector2D efecto = col.GetComponent<PlatformEffector2D>();
            if (efecto == null)
            {
                efecto = Undo.AddComponent<PlatformEffector2D>(col.gameObject);
            }

            Undo.RecordObject(col, "Plataforma unidireccional");
            col.usedByEffector = true;

            Undo.RecordObject(efecto, "Plataforma unidireccional");
            efecto.useOneWay = true;
            efecto.useOneWayGrouping = false;
            efecto.useSideFriction = false;
            efecto.useSideBounce = false;
            efecto.surfaceArc = 170f;

            EditorUtility.SetDirty(col);
            EditorUtility.SetDirty(efecto);
            convertidas++;
        }

        // Evita que el personaje atraviese las plataformas delgadas al caer rápido
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador != null && jugador.TryGetComponent(out Rigidbody2D rb))
        {
            Undo.RecordObject(rb, "Deteccion continua");
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            EditorUtility.SetDirty(rb);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Plataformas unidireccionales: {convertidas} convertidas, {omitidas} omitidas (bloques altos o triggers). Guarda la escena con Ctrl+S.");
    }
}
