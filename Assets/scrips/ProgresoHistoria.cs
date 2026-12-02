using System.Collections.Generic;
using UnityEngine;

// Qué partes de la historia ya pasaron en esta partida: escenas vistas, jefes derrotados y fragmentos despertados.
// Funciona igual que SistemaCheckpoint: vive en memoria (así sobrevive a la recarga de la escena al morir),
// se guarda en disco para "Continuar" y se borra al empezar una partida nueva.
public static class ProgresoHistoria
{
    private const string Clave = "ithara_historia";

    private static readonly HashSet<string> marcas = new HashSet<string>();

    public static bool Tiene(string id)
    {
        return marcas.Contains(id);
    }

    public static void Marcar(string id)
    {
        if (marcas.Add(id))
        {
            Guardar();
        }
    }

    // Partida nueva (la llama SistemaCheckpoint.Borrar)
    public static void Borrar()
    {
        marcas.Clear();
        PlayerPrefs.DeleteKey(Clave);
        PlayerPrefs.Save();
    }

    // "Continuar" (la llama SistemaCheckpoint.CargarDeDisco)
    public static void CargarDeDisco()
    {
        marcas.Clear();
        string datos = PlayerPrefs.GetString(Clave, "");
        foreach (string id in datos.Split(','))
        {
            if (!string.IsNullOrEmpty(id))
            {
                marcas.Add(id);
            }
        }
    }

    private static void Guardar()
    {
        PlayerPrefs.SetString(Clave, string.Join(",", marcas));
        PlayerPrefs.Save();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        marcas.Clear();
    }
}
