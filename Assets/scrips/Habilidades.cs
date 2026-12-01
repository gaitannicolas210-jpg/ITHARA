using UnityEngine;

// Habilidades que el jugador va desbloqueando con el tutorial (dash, golpe y parry).
// Caminar, saltar y doble salto siempre están disponibles. Se guardan en PlayerPrefs para que "Continuar" las conserve;
// "Iniciar" (partida nueva) las vuelve a bloquear. También guarda qué avisos únicos (ácido, monstruos...) ya se mostraron.
public static class Habilidades
{
    public enum Tipo { Dash, Golpe, Parry }

    private const string Prefijo = "Ithara_Habilidad_";
    private const string PrefijoAviso = "Ithara_Aviso_";

    private static readonly string[] Avisos = { "acido", "monstruos", "escalera", "arma" };

    public static bool Tiene(Tipo tipo)
    {
        return PlayerPrefs.GetInt(Prefijo + tipo, 0) == 1;
    }

    // Devuelve true si estaba bloqueada y se acaba de desbloquear
    public static bool Desbloquear(Tipo tipo)
    {
        if (Tiene(tipo))
            return false;

        PlayerPrefs.SetInt(Prefijo + tipo, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool YaAvisado(string id)
    {
        return PlayerPrefs.GetInt(PrefijoAviso + id, 0) == 1;
    }

    public static void MarcarAvisado(string id)
    {
        PlayerPrefs.SetInt(PrefijoAviso + id, 1);
        PlayerPrefs.Save();
    }

    // Partida nueva: todo bloqueado y los avisos vuelven a salir
    public static void Reiniciar()
    {
        foreach (Tipo t in System.Enum.GetValues(typeof(Tipo)))
        {
            PlayerPrefs.DeleteKey(Prefijo + t);
        }
        foreach (string id in Avisos)
        {
            PlayerPrefs.DeleteKey(PrefijoAviso + id);
        }
        PlayerPrefs.Save();
    }

    // Para probar mapas sueltos sin pasar por el tutorial
    public static void DesbloquearTodo()
    {
        foreach (Tipo t in System.Enum.GetValues(typeof(Tipo)))
        {
            PlayerPrefs.SetInt(Prefijo + t, 1);
        }
        PlayerPrefs.Save();
    }

    public static string Nombre(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Dash: return "DASH";
            case Tipo.Golpe: return "GOLPE";
            default: return "PARRY";
        }
    }
}
