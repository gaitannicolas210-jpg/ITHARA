using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ConectarDash
{
    private const string RutaController = "Assets/Personaje/PlayerController.controller";
    private const string RutaClip = "Assets/dashh.anim";
    private const string NombreEstado = "dashh";
    private const float DuracionDash = 0.2f; // Debe coincidir con "Duracion Dash" de PlayerDash

    [MenuItem("Herramientas/Conectar Dash")]
    public static void Conectar()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaController);
        if (controller == null)
        {
            Debug.LogError("No se encontró " + RutaController);
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState dash = sm.states.FirstOrDefault(s => s.state.name == NombreEstado).state;
        AnimatorState idle = sm.states.FirstOrDefault(s => s.state.name == "Idle").state;

        if (dash == null || idle == null)
        {
            Debug.LogError($"Faltan los estados '{NombreEstado}' o 'Idle' en el Animator.");
            return;
        }

        if (!controller.parameters.Any(p => p.name == "Dash"))
        {
            controller.AddParameter("Dash", AnimatorControllerParameterType.Trigger);
        }

        // Limpia transiciones anteriores para poder ejecutar la herramienta varias veces
        foreach (AnimatorStateTransition viejo in sm.anyStateTransitions.Where(t => t.destinationState == dash).ToArray())
        {
            sm.RemoveAnyStateTransition(viejo);
        }
        foreach (AnimatorStateTransition viejo in dash.transitions.ToArray())
        {
            dash.RemoveTransition(viejo);
        }

        // Any State -> dashh
        AnimatorStateTransition entrada = sm.AddAnyStateTransition(dash);
        entrada.hasExitTime = false;
        entrada.duration = 0f;
        entrada.canTransitionToSelf = false;
        entrada.AddCondition(AnimatorConditionMode.If, 0, "Dash");

        // dashh -> Idle al terminar
        AnimatorStateTransition salida = dash.AddTransition(idle);
        salida.hasExitTime = true;
        salida.exitTime = 1f;
        salida.duration = 0f;

        // Ajusta la velocidad para que la animación dure lo mismo que el dash
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RutaClip);
        if (clip != null)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            if (clip.length > 0f)
            {
                dash.speed = clip.length / DuracionDash;
            }
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Dash conectado: Any State -> dashh (trigger 'Dash') y dashh -> Idle.");
    }
}
