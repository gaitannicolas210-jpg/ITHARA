using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Conecta la animación "subir escaleras" al Animator del jugador (parámetro Escalando).
public static class ConectarSubirEscaleras
{
    private const string RutaController = "Assets/Personaje/PlayerController.controller";
    private const string RutaImagen = "Assets/subir escaleras.png";
    private const string RutaClip = "Assets/subir escaleras.anim";
    private const string NombreEstado = "Escalando";

    // El sprite sheet trae primero cuadros de pie de espaldas y luego los de trepar con los brazos arriba.
    // Se repite solo del cuadro PrimerCuadro al último. Pon 0 si quieres que use todos.
    private const int PrimerCuadro = 3;
    private const float Fps = 8f;

    [MenuItem("Herramientas/Conectar Animación de Subir Escaleras")]
    public static void Conectar()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaController);
        if (controller == null)
        {
            Debug.LogError("No se encontró " + RutaController);
            return;
        }

        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(RutaImagen)
            .OfType<Sprite>()
            .OrderBy(s => NumeroFinal(s.name))
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogError("No se encontraron sprites en " + RutaImagen);
            return;
        }

        int inicio = Mathf.Clamp(PrimerCuadro, 0, sprites.Length - 1);

        // --- Clip ---
        AnimationClip clip = new AnimationClip { frameRate = Fps };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        int cantidad = sprites.Length - inicio;
        ObjectReferenceKeyframe[] cuadros = new ObjectReferenceKeyframe[cantidad];
        for (int i = 0; i < cantidad; i++)
        {
            cuadros[i] = new ObjectReferenceKeyframe { time = i / Fps, value = sprites[inicio + i] };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, cuadros);

        AnimationClipSettings ajustes = AnimationUtility.GetAnimationClipSettings(clip);
        ajustes.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, ajustes);

        AssetDatabase.DeleteAsset(RutaClip);
        AssetDatabase.CreateAsset(clip, RutaClip);

        // --- Animator: parámetro, estado y flechas ---
        if (!controller.parameters.Any(p => p.name == "Escalando"))
        {
            controller.AddParameter("Escalando", AnimatorControllerParameterType.Bool);
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState estado = sm.states.FirstOrDefault(s => s.state.name == NombreEstado).state;
        if (estado == null)
        {
            estado = sm.AddState(NombreEstado);
        }
        estado.motion = clip;

        AnimatorState idle = sm.states.FirstOrDefault(s => s.state.name == "Idle").state;
        if (idle == null)
        {
            Debug.LogError("No existe el estado 'Idle' en el Animator.");
            return;
        }

        // Limpia flechas anteriores para poder repetir la herramienta
        foreach (AnimatorStateTransition viejo in sm.anyStateTransitions.Where(t => t.destinationState == estado).ToArray())
        {
            sm.RemoveAnyStateTransition(viejo);
        }
        foreach (AnimatorStateTransition viejo in estado.transitions.ToArray())
        {
            estado.RemoveTransition(viejo);
        }

        // Any State -> Escalando (mientras Escalando = true)
        AnimatorStateTransition entrada = sm.AddAnyStateTransition(estado);
        entrada.hasExitTime = false;
        entrada.duration = 0f;
        entrada.canTransitionToSelf = false;
        entrada.AddCondition(AnimatorConditionMode.If, 0, "Escalando");

        // Escalando -> Idle (cuando Escalando = false)
        AnimatorStateTransition salida = estado.AddTransition(idle);
        salida.hasExitTime = false;
        salida.duration = 0f;
        salida.AddCondition(AnimatorConditionMode.IfNot, 0, "Escalando");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        Debug.Log($"Animación de subir escaleras conectada ({cantidad} cuadros, del {inicio} al {sprites.Length - 1}): Any State -> Escalando y Escalando -> Idle.");
    }

    private static int NumeroFinal(string nombre)
    {
        Match m = Regex.Match(nombre, @"(\d+)$");
        return m.Success ? int.Parse(m.Value) : 0;
    }
}
