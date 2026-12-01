using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pone el mapa nuevo (el apilado de arriba + segundo nivel) en su lugar sin perder calidad
// y deja listo al personaje con las mecánicas nuevas.
public static class ConfigurarMapaNuevo
{
    private const string NombreImagenNueva = "Ruta de acero entre ruinas ardientes";
    private const string NombreColliderRestaurado = "ColliderSuelo (restaurado)";

    // Medidas del fondo original "segundo nivel_0" (2752 x 1536 px con escala 0.8331 x 0.6786 en la escena).
    // El mapa nuevo trae abajo ese mismo mapa, así que se coloca para que ese tramo coincida con estas medidas
    // y con todos los colliders que ya estaban dibujados.
    private const float AnchoOriginal = 22.9275f;
    private const float AltoOriginal = 10.4226f;
    private const float CentroOriginalX = -0.1036f;
    private const float CentroOriginalY = 0.1589f;
    private const float PxOriginalAncho = 2752f;
    private const float PxOriginalAlto = 1536f;

    // El objeto "segundo nivel_0" tenía un collider de suelo (esquina de abajo a la izquierda) que se perdió al borrarlo
    private static readonly Vector2 ColliderCentro = new Vector2(-9.8321f, -3.9395f);
    private static readonly Vector2 ColliderTamano = new Vector2(3.4723f, 2.2257f);

    // Posición de la compuerta tóxica dentro de la imagen (0,0 = esquina de arriba a la izquierda; 1,1 = abajo a la derecha)
    private const float CompuertaX = 0.80f;
    private const float CompuertaY = 0.114f;

    [MenuItem("Herramientas/Configurar Mapa Nuevo")]
    public static void Configurar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Mapa nuevo", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        // --- 1. Calidad de las imágenes ---
        int ajustadas = AjustarImportaciones();

        // --- 2. Tamaño y posición del mapa ---
        SpriteRenderer nuevo = null;
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            bool porSprite = sr.sprite != null && sr.sprite.name.StartsWith(NombreImagenNueva);
            bool porNombre = sr.gameObject.name.StartsWith("Ruta de acero");
            if (porSprite || porNombre)
            {
                nuevo = sr;
                break;
            }
        }

        if (nuevo == null)
        {
            EditorUtility.DisplayDialog("Mapa nuevo",
                "No encontré en la escena el mapa nuevo ('" + NombreImagenNueva + "').", "Ok");
            return;
        }

        // Al cambiar el tipo de sprite o reemplazar la imagen, la referencia puede perderse: se vuelve a asignar
        string rutaImagen = AssetDatabase.FindAssets(NombreImagenNueva + " t:Texture2D")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).StartsWith(NombreImagenNueva));
        Sprite spriteActual = rutaImagen != null ? AssetDatabase.LoadAssetAtPath<Sprite>(rutaImagen) : null;
        if (spriteActual != null && nuevo.sprite != spriteActual)
        {
            Undo.RecordObject(nuevo, "Configurar mapa nuevo");
            nuevo.sprite = spriteActual;
        }

        if (nuevo.sprite == null)
        {
            EditorUtility.DisplayDialog("Mapa nuevo", "El mapa nuevo no tiene imagen asignada.", "Ok");
            return;
        }

        float baseOriginal = CentroOriginalY - AltoOriginal / 2f;

        // La imagen nueva trae abajo el mapa original (reducido sin deformar): ese tramo ocupa
        // (ancho de la imagen x 1536/2752) píxeles de alto y debe medir AltoOriginal unidades.
        float pxNuevoAncho = nuevo.sprite.rect.width;
        float pxNuevoAlto = nuevo.sprite.rect.height;
        float pxTramoOriginalEnNuevo = pxNuevoAncho * (PxOriginalAlto / PxOriginalAncho);

        float unidadesPorPxY = AltoOriginal / pxTramoOriginalEnNuevo;
        float altoNuevo = pxNuevoAlto * unidadesPorPxY;
        float anchoNuevo = AnchoOriginal;

        Vector2 tamanoSprite = nuevo.sprite.bounds.size;

        Undo.RecordObject(nuevo.transform, "Configurar mapa nuevo");
        Undo.RecordObject(nuevo, "Configurar mapa nuevo");

        nuevo.transform.localScale = new Vector3(anchoNuevo / tamanoSprite.x, altoNuevo / tamanoSprite.y, 1f);

        // Pegado al borde de abajo del fondo original
        Vector3 centro = new Vector3(CentroOriginalX, baseOriginal + altoNuevo / 2f, 0f);
        nuevo.transform.position = centro - nuevo.transform.TransformVector(nuevo.sprite.bounds.center);

        // Detrás de todo lo demás (misma capa de orden que tenía el fondo original)
        nuevo.sortingOrder = 0;
        EditorUtility.SetDirty(nuevo);

        float izquierda = CentroOriginalX - anchoNuevo / 2f;
        float techo = baseOriginal + altoNuevo;

        // --- 3. Collider de suelo que se perdió ---
        string resumenCollider = RestaurarCollider();

        // --- 4. Cámara: que pueda subir hasta el techo del mapa nuevo ---
        string resumenCamara = AjustarCamara(techo);

        // --- 5. Teleport de salida hacia el nivel tóxico: a la compuerta de arriba ---
        string resumenTeleport = MoverTeleport(izquierda + CompuertaX * anchoNuevo, techo - CompuertaY * altoNuevo);

        // --- 6. Mecánicas del jugador ---
        string resumenJugador = ConfigurarJugador();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = nuevo.gameObject;

        Debug.Log(
            $"Mapa nuevo configurado: {anchoNuevo:F2} x {altoNuevo:F2} unidades, base en y = {baseOriginal:F2}, techo en y = {techo:F2}. " +
            $"Imágenes ajustadas: {ajustadas}. {resumenCollider} {resumenCamara} {resumenTeleport} {resumenJugador} Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Calidad

    private static int AjustarImportaciones()
    {
        int cambios = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(ruta).Replace('\\', '/') != "Assets")
                continue;

            TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (importer == null)
                continue;

            importer.GetSourceTextureWidthAndHeight(out int ancho, out int alto);
            int lado = Mathf.Max(ancho, alto);
            bool esNuevo = Path.GetFileNameWithoutExtension(ruta).StartsWith(NombreImagenNueva);

            // Solo las imágenes grandes (Unity las encogía a 2048) y el mapa nuevo
            if (!esNuevo && lado <= 2048)
                continue;

            bool cambio = false;

            // El mapa nuevo debe ser un solo sprite que ocupe toda la imagen: así, si se reemplaza el archivo por una
            // versión reescalada (de otro tamaño), no queda un recorte del tamaño viejo.
            if (esNuevo)
            {
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    cambio = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    cambio = true;
                }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, 100f))
                {
                    importer.spritePixelsPerUnit = 100f;
                    cambio = true;
                }
            }

            if (importer.maxTextureSize != 4096)
            {
                importer.maxTextureSize = 4096;
                cambio = true;
            }

            foreach (string plataforma in new[] { "Standalone", "WebGL" })
            {
                TextureImporterPlatformSettings ajustes = importer.GetPlatformTextureSettings(plataforma);
                if (ajustes.overridden && ajustes.maxTextureSize != 4096)
                {
                    ajustes.maxTextureSize = 4096;
                    importer.SetPlatformTextureSettings(ajustes);
                    cambio = true;
                }
            }

            // Compresión de alta calidad para las grandes; sin compresión para las que caben sin problema
            TextureImporterCompression compresion = lado > 2048
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            if (importer.textureCompression != compresion)
            {
                importer.textureCompression = compresion;
                cambio = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                cambio = true;
            }

            if (cambio)
            {
                importer.SaveAndReimport();
                cambios++;
            }
        }

        return cambios;
    }

    // ------------------------------------------------------------ Collider, cámara, teleport, jugador

    private static string RestaurarCollider()
    {
        if (GameObject.Find(NombreColliderRestaurado) != null)
            return "El collider de suelo ya estaba restaurado.";

        GameObject go = new GameObject(NombreColliderRestaurado);
        go.transform.position = new Vector3(ColliderCentro.x, ColliderCentro.y, 0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = ColliderTamano;

        Undo.RegisterCreatedObjectUndo(go, "Restaurar collider");
        return "Collider de suelo restaurado en la esquina de abajo a la izquierda.";
    }

    private static string AjustarCamara(float techoMapa)
    {
        Camarafollow seguimiento = Object.FindAnyObjectByType<Camarafollow>();
        if (seguimiento == null)
            return "No encontré la cámara con Camarafollow.";

        Camera camara = seguimiento.GetComponent<Camera>();
        float mitadAlto = camara != null ? camara.orthographicSize : 5f;

        SerializedObject so = new SerializedObject(seguimiento);
        so.FindProperty("limitarY").boolValue = true;
        so.FindProperty("limiteSuperiorY").floatValue = techoMapa - mitadAlto;
        so.ApplyModifiedProperties();

        return $"Cámara: límite superior en y = {techoMapa - mitadAlto:F2}.";
    }

    private static string MoverTeleport(float x, float y)
    {
        foreach (Teleport tp in Object.FindObjectsByType<Teleport>())
        {
            // El que lleva hacia adelante (al nivel tóxico); el otro es el que te devuelve al inicio al caer
            if (tp.Destino != null && tp.Destino.position.x > tp.transform.position.x + 1f)
            {
                Undo.RecordObject(tp.transform, "Mover teleport");
                tp.transform.position = new Vector3(x, y, tp.transform.position.z);
                return $"Teleport '{tp.name}' movido a la compuerta (x = {x:F2}, y = {y:F2}).";
            }
        }

        return "No encontré el teleport de salida.";
    }

    private static string ConfigurarJugador()
    {
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador == null)
            return "No encontré al jugador.";

        GameObject go = jugador.gameObject;
        string agregados = "";

        if (go.GetComponent<Escalada>() == null)
        {
            Undo.AddComponent<Escalada>(go);
            agregados += "Escalada ";
        }
        if (go.GetComponent<AtaqueJugador>() == null)
        {
            Undo.AddComponent<AtaqueJugador>(go);
            agregados += "AtaqueJugador ";
        }
        if (go.GetComponent<ParryShield>() == null)
        {
            Undo.AddComponent<ParryShield>(go);
            agregados += "ParryShield ";
        }
        if (go.GetComponent<PlayerDash>() == null)
        {
            Undo.AddComponent<PlayerDash>(go);
            agregados += "PlayerDash ";
        }

        EditorUtility.SetDirty(go);
        return agregados.Length > 0
            ? "Jugador: agregué " + agregados.Trim() + "."
            : "Jugador: ya tenía todas las mecánicas (escalada, golpe, parry y dash).";
    }
}
