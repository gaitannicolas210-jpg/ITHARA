using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

// Guarda qué puntos de viaje ha descubierto el jugador y cuál fue el último (el checkpoint).
// Es estático, así que se conserva aunque la escena se recargue al morir. Se borra al empezar una partida nueva.
// También se guarda en disco (PlayerPrefs) para que el botón "Continuar" del menú de inicio pueda retomar la partida.
public static class SistemaCheckpoint
{
    private const string ClaveGuardado = "ithara_puntos_de_viaje";

    private static readonly List<string> orden = new List<string>();
    private static readonly Dictionary<string, Vector3> posiciones = new Dictionary<string, Vector3>();

    public static bool TienePunto { get; private set; }
    public static Vector3 Posicion { get; private set; }
    public static string Actual { get; private set; }

    // Puntos descubiertos, en el orden en que se encontraron
    public static IReadOnlyList<string> Activados => orden;

    // true si hay una partida que se puede continuar (en memoria o guardada en disco)
    public static bool HayGuardado => TienePunto || PlayerPrefs.HasKey(ClaveGuardado);

    public static bool EstaActivado(string id)
    {
        return posiciones.ContainsKey(id);
    }

    public static Vector3 PosicionDe(string id)
    {
        return posiciones[id];
    }

    // Descubre el punto (si es nuevo) y lo deja como checkpoint actual
    public static void Registrar(string id, Vector3 posicion)
    {
        Anotar(id, posicion);
        Guardar();
    }

    // Empieza una partida nueva: olvida todos los puntos, también los guardados en disco
    public static void Borrar()
    {
        Limpiar();
        PlayerPrefs.DeleteKey(ClaveGuardado);
        PlayerPrefs.Save();
    }

    // Recupera la partida guardada en disco (la usa "Continuar" cuando se acaba de abrir el juego)
    public static bool CargarDeDisco()
    {
        string datos = PlayerPrefs.GetString(ClaveGuardado, "");
        if (string.IsNullOrEmpty(datos))
            return false;

        Limpiar();

        string[] lineas = datos.Split('\n');
        string actual = lineas[0];

        for (int i = 1; i < lineas.Length; i++)
        {
            string[] campos = lineas[i].Split('\t');
            if (campos.Length != 4)
                continue;

            if (float.TryParse(campos[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                && float.TryParse(campos[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                && float.TryParse(campos[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
            {
                Anotar(campos[0], new Vector3(x, y, z));
            }
        }

        // El último punto visitado vuelve a ser el checkpoint
        if (posiciones.ContainsKey(actual))
        {
            Anotar(actual, posiciones[actual]);
        }

        return TienePunto;
    }

    private static void Anotar(string id, Vector3 posicion)
    {
        if (!posiciones.ContainsKey(id))
        {
            orden.Add(id);
        }

        posiciones[id] = posicion;
        Posicion = posicion;
        Actual = id;
        TienePunto = true;
    }

    private static void Guardar()
    {
        StringBuilder texto = new StringBuilder();
        texto.Append(Actual).Append('\n');

        foreach (string id in orden)
        {
            Vector3 p = posiciones[id];
            texto.Append(id).Append('\t')
                .Append(p.x.ToString("R", CultureInfo.InvariantCulture)).Append('\t')
                .Append(p.y.ToString("R", CultureInfo.InvariantCulture)).Append('\t')
                .Append(p.z.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
        }

        PlayerPrefs.SetString(ClaveGuardado, texto.ToString());
        PlayerPrefs.Save();
    }

    private static void Limpiar()
    {
        orden.Clear();
        posiciones.Clear();
        TienePunto = false;
        Posicion = Vector3.zero;
        Actual = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        Limpiar();
    }
}
