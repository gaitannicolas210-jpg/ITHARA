using UnityEditor;
using UnityEngine;

// Atajos para probar: el tutorial bloquea el dash, el golpe y el parry hasta que se desbloquean jugando.
public static class DesbloquearHabilidades
{
    [MenuItem("Herramientas/Habilidades/Desbloquear Todas (para probar)")]
    public static void Desbloquear()
    {
        Habilidades.DesbloquearTodo();
        Debug.Log("Dash, golpe y parry desbloqueados. Si empiezas con 'Iniciar' en el menú de inicio se vuelven a bloquear (partida nueva); usa 'Continuar'.");
    }

    [MenuItem("Herramientas/Habilidades/Bloquear Todas y Reiniciar Avisos")]
    public static void Bloquear()
    {
        Habilidades.Reiniciar();
        Debug.Log("Habilidades bloqueadas y avisos (ácido, monstruos, escalera) reiniciados.");
    }
}
