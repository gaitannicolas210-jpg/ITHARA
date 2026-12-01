using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ConectarParry
{
    private const string RutaController = "Assets/Personaje/PlayerController.controller";
    private const string RutaClip = "Assets/Parry.anim";

    [MenuItem("Herramientas/Conectar Parry")]
    public static void Conectar()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaController);
        if (controller == null)
        {
            Debug.LogError("No se encontró " + RutaController);
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        ChildAnimatorState hijo = sm.states.FirstOrDefault(s => s.state.name == "Parry");
        AnimatorState parry = hijo.state;
        AnimatorState idle = sm.states.FirstOrDefault(s => s.state.name == "Idle").state;

        if (parry == null || idle == null)
        {
            Debug.LogError("Faltan los estados 'Parry' o 'Idle' en el Animator.");
            return;
        }

        // Parámetro Trigger "Parry"
        if (!controller.parameters.Any(p => p.name == "Parry"))
        {
            controller.AddParameter("Parry", AnimatorControllerParameterType.Trigger);
        }

        // Limpia transiciones anteriores para poder ejecutar la herramienta varias veces
        foreach (AnimatorStateTransition viejo in sm.anyStateTransitions.Where(t => t.destinationState == parry).ToArray())
        {
            sm.RemoveAnyStateTransition(viejo);
        }
        foreach (AnimatorStateTransition viejo in parry.transitions.ToArray())
        {
            parry.RemoveTransition(viejo);
        }

        // Any State -> Parry
        AnimatorStateTransition entrada = sm.AddAnyStateTransition(parry);
        entrada.hasExitTime = false;
        entrada.duration = 0f;
        entrada.canTransitionToSelf = false;
        entrada.AddCondition(AnimatorConditionMode.If, 0, "Parry");

        // Parry -> Idle al terminar
        AnimatorStateTransition salida = parry.AddTransition(idle);
        salida.hasExitTime = true;
        salida.exitTime = 1f;
        salida.duration = 0f;

        // Que dure cerca de la ventana de parry (0.3 s del script)
        parry.speed = 2f;

        // El clip no debe repetirse
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RutaClip);
        if (clip != null)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("Parry conectado: Any State -> Parry (trigger 'Parry') y Parry -> Idle.");
    }
}
