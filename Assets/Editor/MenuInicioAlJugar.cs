using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Hace que el botón Play del editor empiece siempre en el menú de inicio, sin importar qué escena tengas abierta.
// Se puede apagar con Herramientas > Play empieza en el Menú de Inicio (para probar SampleScene directamente).
[InitializeOnLoad]
public static class MenuInicioAlJugar
{
    private const string RutaMenu = "Assets/Scenes/MenuInicio.unity";
    private const string Clave = "Ithara_PlayDesdeMenuDeInicio";
    private const string Opcion = "Herramientas/Play empieza en el Menú de Inicio";

    static MenuInicioAlJugar()
    {
        // Espera a que el editor termine de cargar los assets antes de buscar la escena
        EditorApplication.delayCall += Aplicar;
    }

    private static bool Activado => EditorPrefs.GetBool(Clave, true);

    private static void Aplicar()
    {
        if (!Activado)
        {
            EditorSceneManager.playModeStartScene = null;
            return;
        }

        SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(RutaMenu);
        if (menu == null)
        {
            Debug.LogWarning("No encontré " + RutaMenu + ": usa Herramientas > Crear Menú de Inicio para crearla.");
            return;
        }

        EditorSceneManager.playModeStartScene = menu;
    }

    [MenuItem(Opcion, false, 0)]
    private static void Alternar()
    {
        EditorPrefs.SetBool(Clave, !Activado);
        Aplicar();
        Debug.Log(Activado
            ? "Play ahora empieza en el menú de inicio."
            : "Play ahora empieza en la escena que tengas abierta.");
    }

    [MenuItem(Opcion, true)]
    private static bool MarcarOpcion()
    {
        Menu.SetChecked(Opcion, Activado);
        return true;
    }
}
