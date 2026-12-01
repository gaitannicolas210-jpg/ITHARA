using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Crea la escena "MenuInicio" (menú principal con video de fondo y botones animados) y la deja como primera escena del juego.
// No toca la escena que tengas abierta: crea la nueva aparte.
public static class CrearMenuInicio
{
    private const string RutaEscena = "Assets/Scenes/MenuInicio.unity";
    private const string RutaJuego = "Assets/Scenes/SampleScene.unity";
    private const string RutaImagen = "Assets/Menú Inicio/Menú de ITHARA_ El Devorador Despierta(1).png";
    private const string RutaPrologo = "Assets/ITHARA PROLOGO.mp4";
    private const string RutaMusica ="Assets/musica intro.mp3";
    private const string RutaVideo ="Assets/Menú Inicio/Pixel_art_menu_animation_e4cbec92.mp4";

    [MenuItem("Herramientas/Crear Menú de Inicio")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Menú de inicio", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        Sprite imagen = CargarImagen();
        if (imagen == null)
        {
            EditorUtility.DisplayDialog("Menú de inicio", "No encontré la imagen '" + RutaImagen + "'.", "Ok");
            return;
        }

        VideoClip video = AssetDatabase.LoadAssetAtPath<VideoClip>(RutaVideo);
        if (video == null)
        {
            Debug.LogWarning("No encontré el video '" + RutaVideo + "': el menú usará solo la imagen fija.");
        }

        // La escena se crea (o se abre) aparte, sin cerrar la que estás editando
        bool existia = System.IO.File.Exists(RutaEscena);
        Scene escena = existia
            ? EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Additive)
            : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        MenuInicio menu = escena.GetRootGameObjects()
            .Select(go => go.GetComponentInChildren<MenuInicio>())
            .FirstOrDefault(m => m != null);

        if (menu == null)
        {
            GameObject go = new GameObject("MenuInicio");
            SceneManager.MoveGameObjectToScene(go, escena);
            menu = go.AddComponent<MenuInicio>();
        }

        if (!escena.GetRootGameObjects().Any(go => go.GetComponent<Camera>() != null))
        {
            GameObject camaraGo = new GameObject("Main Camera");
            SceneManager.MoveGameObjectToScene(camaraGo, escena);
            camaraGo.tag = "MainCamera";

            Camera camara = camaraGo.AddComponent<Camera>();
            camara.clearFlags = CameraClearFlags.SolidColor;
            camara.backgroundColor = Color.black;
            camara.orthographic = true;
            camaraGo.AddComponent<AudioListener>();
        }

        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("imagenMenu").objectReferenceValue = imagen;
        so.FindProperty("videoFondo").objectReferenceValue = video;
        AudioClip musica = AssetDatabase.LoadAssetAtPath<AudioClip>(RutaMusica);
        if (musica == null)
        {
            Debug.LogWarning("No encontré la música '" + RutaMusica + "': el menú quedará sin música.");
        }
        so.FindProperty("musica").objectReferenceValue = musica;

        VideoClip prologo = AssetDatabase.LoadAssetAtPath<VideoClip>(RutaPrologo);
        if (prologo == null)
        {
            Debug.LogWarning("No encontré el video '" + RutaPrologo + "': al iniciar se entrará directo al juego.");
        }
        so.FindProperty("videoPrologo").objectReferenceValue = prologo;
        so.FindProperty("escenaJuego").stringValue = System.IO.Path.GetFileNameWithoutExtension(RutaJuego);
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorSceneManager.CloseScene(escena, true);

        PonerPrimeraEnBuildSettings();

        AssetDatabase.Refresh();
        Debug.Log("Menú de inicio listo en " + RutaEscena + " (primera escena del juego en Build Settings). " +
                  "Ábrelo con doble clic y dale a Play para verlo. El menú de pausa ya apunta a esta escena con 'Salir al menú'.");
    }

    // La imagen debe ser un solo sprite (no una hoja cortada) para poder recortar los botones
    private static Sprite CargarImagen()
    {
        TextureImporter importer = AssetImporter.GetAtPath(RutaImagen) as TextureImporter;
        if (importer == null)
            return null;

        bool cambio = false;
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
        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            cambio = true;
        }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            cambio = true;
        }
        if (importer.maxTextureSize < 2048)
        {
            importer.maxTextureSize = 2048;
            cambio = true;
        }
        if (cambio)
        {
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAllAssetsAtPath(RutaImagen).OfType<Sprite>().FirstOrDefault();
    }

    private static void PonerPrimeraEnBuildSettings()
    {
        List<EditorBuildSettingsScene> lista = EditorBuildSettings.scenes.ToList();
        lista.RemoveAll(s => s.path == RutaEscena);
        lista.Insert(0, new EditorBuildSettingsScene(RutaEscena, true));

        if (!lista.Any(s => s.path == RutaJuego))
        {
            lista.Add(new EditorBuildSettingsScene(RutaJuego, true));
        }

        EditorBuildSettings.scenes = lista.ToArray();
    }
}
