using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pone un piso (Box Collider 2D + Platform Effector 2D) al mapa que esté seleccionado en la Hierarchy.
// Uso: selecciona el objeto del mapa (el que tiene el Sprite Renderer) y ve a Herramientas > Poner Piso al Mapa Seleccionado.
public static class PonerPisoAlMapa
{
    // Altura de la superficie donde se pisa, como fracción de la imagen (0 = arriba del mapa, 1 = abajo).
    // En la calle parisina la acera está aproximadamente al 88.5 % de la altura.
    private const float AlturaSuperficie = 0.885f;

    // Cuántos tramos de piso se crean a lo ancho del mapa (cada uno con su propio Box Collider 2D).
    // Varios tramos permiten borrar o mover uno suelto si hace falta un hueco.
    private const int Tramos = 4;

    private const float Grosor = 0.15f;      // Mismo grosor que las demás plataformas del proyecto
    private const float ArcoSuperficie = 170f; // Mismo arco que el Platform Effector 2D de las demás plataformas

    // Mapa de azoteas de noche: el piso va sobre la cornisa de los edificios, aproximadamente al 70 % de la altura
    private const float AlturaAzoteas = 0.70f;
    private const int TramosAzoteas = 5;

    [MenuItem("Herramientas/Poner Piso al Mapa Seleccionado")]
    public static void Poner()
    {
        PonerConAltura(AlturaSuperficie, Tramos);
    }

    [MenuItem("Herramientas/Poner Piso a Azoteas (Mapa Seleccionado)")]
    public static void PonerAzoteas()
    {
        PonerConAltura(AlturaAzoteas, TramosAzoteas);
    }

    private static void PonerConAltura(float alturaSuperficie, int tramos)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Piso", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        GameObject seleccionado = Selection.activeGameObject;
        SpriteRenderer mapa = seleccionado != null ? seleccionado.GetComponentInChildren<SpriteRenderer>() : null;

        if (mapa == null || mapa.sprite == null)
        {
            EditorUtility.DisplayDialog("Piso",
                "Selecciona en la Hierarchy el objeto del mapa (el que tiene el Sprite Renderer con la imagen) y vuelve a ejecutar la herramienta.",
                "Ok");
            return;
        }

        // Rectángulo del mapa en el mundo (tiene en cuenta la escala del objeto)
        Transform t = mapa.transform;
        Vector2 tamano = new Vector2(
            mapa.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            mapa.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(mapa.sprite.bounds.center);

        float izquierda = centro.x - tamano.x / 2f;
        float arriba = centro.y + tamano.y / 2f;
        float ySuperficie = arriba - alturaSuperficie * tamano.y;

        // Se borra el piso de una ejecución anterior para poder repetir la herramienta
        string nombreGrupo = "Piso - " + mapa.gameObject.name;
        GameObject anterior = GameObject.Find(nombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        GameObject grupo = new GameObject(nombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner piso al mapa");

        float anchoTramo = tamano.x / tramos;
        for (int i = 0; i < tramos; i++)
        {
            float centroX = izquierda + anchoTramo * (i + 0.5f);
            CrearTramo(grupo.transform, "Piso " + (i + 1), new Vector2(centroX, ySuperficie - Grosor / 2f), anchoTramo);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log(
            $"Piso puesto en '{mapa.gameObject.name}': {tramos} tramos de {anchoTramo:F2} x {Grosor:F2} unidades, " +
            $"superficie en y = {ySuperficie:F2}. Si queda muy alto o bajo, mueve el objeto '{nombreGrupo}' en Y. Guarda la escena con Ctrl+S.");
    }

    private static void CrearTramo(Transform padre, string nombre, Vector2 centro, float ancho)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(centro.x, centro.y, 0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(ancho, Grosor);
        col.usedByEffector = true;

        PlatformEffector2D efecto = go.AddComponent<PlatformEffector2D>();
        efecto.useColliderMask = true;
        efecto.colliderMask = ~0;              // Everything
        efecto.rotationalOffset = 0f;
        efecto.useOneWay = true;
        efecto.useOneWayGrouping = false;
        efecto.surfaceArc = ArcoSuperficie;
        efecto.useSideFriction = false;
        efecto.useSideBounce = false;
    }
}
