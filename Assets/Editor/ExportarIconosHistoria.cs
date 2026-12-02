using System.IO;
using UnityEditor;
using UnityEngine;

// Herramientas > Exportar iconos de la historia
// Guarda como PNG (en Assets/Historia/Iconos) los íconos que la historia dibuja por código: teléfono de Voss, Ojo de Ithara,
// llave, pedestal, reloj, portal y los cinco fragmentos. Sirven para retocarlos o usarlos en otras partes (menú, cinemáticas).
public static class ExportarIconosHistoria
{
    private const string Carpeta = "Assets/Historia/Iconos";

    [MenuItem("Herramientas/Exportar iconos de la historia")]
    public static void Exportar()
    {
        Directory.CreateDirectory(Carpeta);

        foreach (string nombre in IconosHistoria.Todos)
        {
            Texture2D tex = IconosHistoria.Dibujar(nombre);
            if (tex == null)
                continue;

            // Se agranda 8 veces (sin suavizar) para que se vea bien fuera del juego
            Texture2D grande = Agrandar(tex, 8);
            File.WriteAllBytes(Path.Combine(Carpeta, nombre + ".png"), grande.EncodeToPNG());
            Object.DestroyImmediate(grande);
            Object.DestroyImmediate(tex);
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Iconos de la historia", "Se guardaron " + IconosHistoria.Todos.Length + " íconos en " + Carpeta + ".", "Ok");
    }

    private static Texture2D Agrandar(Texture2D origen, int factor)
    {
        Texture2D t = new Texture2D(origen.width * factor, origen.height * factor, TextureFormat.RGBA32, false);
        for (int y = 0; y < t.height; y++)
        {
            for (int x = 0; x < t.width; x++)
            {
                t.SetPixel(x, y, origen.GetPixel(x / factor, y / factor));
            }
        }
        t.Apply();
        return t;
    }
}
