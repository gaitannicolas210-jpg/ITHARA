using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Deja listos en la escena el arma del suelo (AK47) y el menú de pausa.
// Se pueden ejecutar varias veces: no duplican nada, solo vuelven a configurar lo que ya existe.
public static class PonerArmaYMenuPausa
{
    private const string RutaArmaSuelo = "Assets/disparo_arma_ak47/sprite-animation-64x64-8f-sheet(19).png";
    private const string RutaArmaPersonaje = "Assets/disparo_arma_ak47/sprite-animation-64x64-8f-sheet(18)-transparent.png";
    private const string RutaMenuPausa = "Assets/Menú de pausa.png";

    private const float DistanciaAlJugador = 4f; // El arma aparece a esta distancia a la derecha del jugador
    private const float EscalaArma = 0.8f;

    [MenuItem("Herramientas/Poner Menú de Pausa y AK47")]
    public static void PonerTodo()
    {
        string menu = ConfigurarMenuPausa();
        string arma = ConfigurarArma();
        if (menu == null || arma == null)
            return;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(menu + " " + arma + " Guarda la escena con Ctrl+S.");
    }

    [MenuItem("Herramientas/Poner Menú de Pausa")]
    public static void PonerMenuPausa()
    {
        string menu = ConfigurarMenuPausa();
        if (menu == null)
            return;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(menu + " Guarda la escena con Ctrl+S.");
    }

    [MenuItem("Herramientas/Poner AK47 en el Suelo")]
    public static void PonerArma()
    {
        string arma = ConfigurarArma();
        if (arma == null)
            return;

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log(arma + " Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Menú de pausa

    private static string ConfigurarMenuPausa()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Menú de pausa", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return null;
        }

        Sprite imagen = CargarSprites(RutaMenuPausa, true).FirstOrDefault();
        if (imagen == null)
        {
            EditorUtility.DisplayDialog("Menú de pausa", "No encontré la imagen '" + RutaMenuPausa + "'.", "Ok");
            return null;
        }

        MenuPausa menu = Object.FindAnyObjectByType<MenuPausa>();
        bool nuevo = menu == null;
        if (nuevo)
        {
            GameObject go = new GameObject("MenuPausa");
            Undo.RegisterCreatedObjectUndo(go, "Poner menú de pausa");
            menu = go.AddComponent<MenuPausa>();
        }

        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("imagenMenu").objectReferenceValue = imagen;
        so.ApplyModifiedProperties();

        Selection.activeGameObject = menu.gameObject;
        return nuevo
            ? "Menú de pausa agregado a la escena (Esc para abrirlo)."
            : "Menú de pausa actualizado (ya estaba en la escena).";
    }

    // ------------------------------------------------------------ Arma

    private static string ConfigurarArma()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("AK47", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return null;
        }

        Sprite[] suelo = CargarSprites(RutaArmaSuelo, false);
        Sprite[] disparo = CargarSprites(RutaArmaPersonaje, false);
        if (suelo.Length == 0 || disparo.Length < 6)
        {
            EditorUtility.DisplayDialog("AK47",
                "No pude leer las imágenes del arma en 'Assets/disparo_arma_ak47' (hacen falta las dos hojas cortadas en 8 imágenes cada una).",
                "Ok");
            return null;
        }

        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        SpriteRenderer rendererJugador = jugador != null ? jugador.GetComponent<SpriteRenderer>() : null;

        // Si ya hay un arma en el suelo solo se le vuelven a poner las imágenes (no se mueve de donde la dejaste)
        ArmaRecogible arma = Object.FindAnyObjectByType<ArmaRecogible>();
        bool nueva = arma == null;
        if (nueva)
        {
            arma = CrearArma(suelo[0], jugador, rendererJugador);
        }

        SerializedObject so = new SerializedObject(arma);
        AsignarSprites(so.FindProperty("framesSuelo"), suelo);
        AsignarSprites(so.FindProperty("framesDisparo"), disparo);
        so.ApplyModifiedProperties();

        Selection.activeGameObject = arma.gameObject;

        return nueva
            ? $"AK47 puesto en el suelo en ({arma.transform.position.x:F2}, {arma.transform.position.y:F2}). Muévelo donde quieras; al pasarle por encima el personaje lo recoge y dispara con L o clic derecho."
            : "AK47 actualizado (ya estaba en la escena; no lo moví).";
    }

    private static ArmaRecogible CrearArma(Sprite sprite, VidaPersonaje jugador, SpriteRenderer rendererJugador)
    {
        Vector2 punto = PuntoInicial(jugador);
        Vector2 posicion = BuscarSuelo(punto, jugador);

        GameObject go = new GameObject("AK47 (recoger)");
        Undo.RegisterCreatedObjectUndo(go, "Poner AK47 en el suelo");
        go.transform.localScale = Vector3.one * EscalaArma;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (rendererJugador != null)
        {
            // Mismo material y capa que el jugador para que le afecte la misma luz
            sr.sharedMaterial = rendererJugador.sharedMaterial;
            sr.sortingLayerID = rendererJugador.sortingLayerID;
            sr.sortingOrder = rendererJugador.sortingOrder;
        }

        // Apoyada sobre el suelo
        go.transform.position = new Vector3(posicion.x, posicion.y + sr.bounds.extents.y, 0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.8f, 0.8f);

        return go.AddComponent<ArmaRecogible>();
    }

    // Donde se busca el suelo: junto al objeto seleccionado (si no es el jugador) o a la derecha del jugador
    private static Vector2 PuntoInicial(VidaPersonaje jugador)
    {
        Transform seleccionado = Selection.activeTransform;
        if (seleccionado != null && (jugador == null || !seleccionado.IsChildOf(jugador.transform)))
            return seleccionado.position;

        if (jugador != null)
            return (Vector2)jugador.transform.position + Vector2.right * DistanciaAlJugador;

        SceneView vista = SceneView.lastActiveSceneView;
        return vista != null ? (Vector2)vista.pivot : Vector2.zero;
    }

    // Baja desde arriba hasta el primer collider sólido (pisos, plataformas) para dejar el arma sobre él
    private static Vector2 BuscarSuelo(Vector2 desde, VidaPersonaje jugador)
    {
        Physics2D.SyncTransforms();

        RaycastHit2D[] impactos = Physics2D.RaycastAll(desde + Vector2.up * 3f, Vector2.down, 20f);
        foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
        {
            if (impacto.collider == null || impacto.collider.isTrigger)
                continue;

            if (jugador != null && impacto.collider.transform.IsChildOf(jugador.transform))
                continue;

            return impacto.point;
        }

        // Sin suelo debajo: se deja a la altura del jugador (se puede mover a mano)
        return desde;
    }

    private static void AsignarSprites(SerializedProperty lista, Sprite[] sprites)
    {
        lista.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
        {
            lista.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    // ------------------------------------------------------------ Imágenes

    // Devuelve los sprites de una imagen en orden de lectura (de arriba a la izquierda hacia abajo a la derecha).
    // Si forzarUnico es true y la imagen no tiene sprites cortados, la deja como un solo sprite.
    private static Sprite[] CargarSprites(string ruta, bool forzarUnico)
    {
        Sprite[] sprites = LeerSprites(ruta);

        if (sprites.Length == 0 && forzarUnico)
        {
            TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
                sprites = LeerSprites(ruta);
            }
        }

        return sprites;
    }

    private static Sprite[] LeerSprites(string ruta)
    {
        return AssetDatabase.LoadAllAssetsAtPath(ruta)
            .OfType<Sprite>()
            .OrderByDescending(s => Mathf.FloorToInt(s.rect.center.y / 64f))
            .ThenBy(s => s.rect.x)
            .ToArray();
    }
}
