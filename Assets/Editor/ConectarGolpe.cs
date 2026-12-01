using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ConectarGolpe
{
    private const string RutaController = "Assets/Personaje/PlayerController.controller";
    private const string RutaClip = "Assets/golpe.anim";
    private const string NombreEstado = "golpe";
    private const float DuracionGolpe = 0.45f; // Duración total de la animación en pantalla

    [MenuItem("Herramientas/Conectar Golpe")]
    public static void Conectar()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaController);
        if (controller == null)
        {
            Debug.LogError("No se encontró " + RutaController);
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState golpe = sm.states.FirstOrDefault(s => s.state.name == NombreEstado).state;
        AnimatorState idle = sm.states.FirstOrDefault(s => s.state.name == "Idle").state;

        if (golpe == null || idle == null)
        {
            Debug.LogError($"Faltan los estados '{NombreEstado}' o 'Idle' en el Animator.");
            return;
        }

        if (!controller.parameters.Any(p => p.name == "Golpe"))
        {
            controller.AddParameter("Golpe", AnimatorControllerParameterType.Trigger);
        }

        // Limpia transiciones anteriores para poder ejecutar la herramienta varias veces
        foreach (AnimatorStateTransition viejo in sm.anyStateTransitions.Where(t => t.destinationState == golpe).ToArray())
        {
            sm.RemoveAnyStateTransition(viejo);
        }
        foreach (AnimatorStateTransition viejo in golpe.transitions.ToArray())
        {
            golpe.RemoveTransition(viejo);
        }

        // Any State -> golpe
        AnimatorStateTransition entrada = sm.AddAnyStateTransition(golpe);
        entrada.hasExitTime = false;
        entrada.duration = 0f;
        entrada.canTransitionToSelf = false;
        entrada.AddCondition(AnimatorConditionMode.If, 0, "Golpe");

        // golpe -> Idle al terminar
        AnimatorStateTransition salida = golpe.AddTransition(idle);
        salida.hasExitTime = true;
        salida.exitTime = 1f;
        salida.duration = 0f;

        // Ajusta la velocidad y quita el loop del clip
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RutaClip);
        if (clip != null)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            if (clip.length > 0f)
            {
                golpe.speed = clip.length / DuracionGolpe;
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        // Agrega el script de ataque al jugador si todavía no lo tiene
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador != null && jugador.GetComponent<AtaqueJugador>() == null)
        {
            Undo.AddComponent<AtaqueJugador>(jugador.gameObject);
            EditorUtility.SetDirty(jugador.gameObject);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        Debug.Log("Golpe conectado: Any State -> golpe (trigger 'Golpe') y golpe -> Idle. Guarda la escena con Ctrl+S.");
    }
}
