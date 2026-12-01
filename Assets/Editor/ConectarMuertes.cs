using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Conecta las tres animaciones de muerte de MichaelPotter al Animator del jugador:
// muerte normal, muerte por ácido y muerte por fuego (la carpeta "Muertes").
public static class ConectarMuertes
{
    private const string RutaController = "Assets/Personaje/PlayerController.controller";
    private const float FotogramasPorSegundo = 10f;

    private struct Muerte
    {
        public string hoja;       // Imagen con los 8 cuadros
        public string clip;       // Animación que se crea
        public string estado;     // Estado del Animator
        public string trigger;    // Parámetro que lo activa (lo dispara VidaPersonaje)

        public Muerte(string hoja, string clip, string estado, string trigger)
        {
            this.hoja = hoja;
            this.clip = clip;
            this.estado = estado;
            this.trigger = trigger;
        }
    }

    private static readonly Muerte[] Muertes =
    {
        new Muerte("Assets/Muertes/MUERTE (1).png", "Assets/Muertes/Muerte_Normal.anim", "Muerte", "Morir"),
        new Muerte("Assets/Muertes/MUERTE EN ACIDO.png", "Assets/Muertes/Muerte_Acido.anim", "MuerteAcido", "MorirAcido"),
        new Muerte("Assets/Muertes/sprite-animation-64x64-8f-sheet(37).png", "Assets/Muertes/Muerte_Fuego.anim", "MuerteFuego", "MorirFuego"),
    };

    [MenuItem("Herramientas/Conectar Muertes del Jugador")]
    public static void Conectar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Muertes", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(RutaController);
        if (controller == null)
        {
            Debug.LogError("No se encontró " + RutaController);
            return;
        }

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Idle");
        if (idle == null)
        {
            Debug.LogError("Falta el estado 'Idle' en el Animator.");
            return;
        }

        AsegurarTrigger(controller, "Revivir");

        foreach (Muerte m in Muertes)
        {
            RecortarEnCuadricula(m.hoja);

            AnimationClip clip = CrearClip(m.hoja, m.clip);
            if (clip == null)
                return;

            AsegurarTrigger(controller, m.trigger);

            AnimatorState estado = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == m.estado);
            if (estado == null)
            {
                estado = sm.AddState(m.estado);
            }
            estado.motion = clip;

            // Limpia transiciones anteriores para poder ejecutar la herramienta varias veces
            foreach (AnimatorStateTransition viejo in sm.anyStateTransitions.Where(t => t.destinationState == estado).ToArray())
            {
                sm.RemoveAnyStateTransition(viejo);
            }
            foreach (AnimatorStateTransition viejo in estado.transitions.ToArray())
            {
                estado.RemoveTransition(viejo);
            }

            // Any State -> muerte
            AnimatorStateTransition entrada = sm.AddAnyStateTransition(estado);
            entrada.hasExitTime = false;
            entrada.duration = 0f;
            entrada.canTransitionToSelf = false;
            entrada.AddCondition(AnimatorConditionMode.If, 0, m.trigger);

            // muerte -> Idle solo si el jugador revive sin recargar la escena
            AnimatorStateTransition salida = estado.AddTransition(idle);
            salida.hasExitTime = false;
            salida.duration = 0f;
            salida.AddCondition(AnimatorConditionMode.If, 0, "Revivir");
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();

        Debug.Log("Muertes conectadas: normal (Morir), ácido (MorirAcido) y fuego (MorirFuego). " +
                  "El ácido usa la de ácido, el fuego (si acaba con la vida) la de fuego y el resto la normal.");
    }

    private static void AsegurarTrigger(AnimatorController controller, string nombre)
    {
        if (!controller.parameters.Any(p => p.name == nombre))
        {
            controller.AddParameter(nombre, AnimatorControllerParameterType.Trigger);
        }
    }

    // ------------------------------------------------------------ Sprites y animación

    // Las hojas venían cortadas "al contenido" (cada cuadro de un ancho distinto): se recortan en cuadrícula de 64 x 64
    // para que el personaje no se desplace entre cuadros (igual que las demás hojas del proyecto).
    private static void RecortarEnCuadricula(string ruta)
    {
        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("No se encontró " + ruta);
            return;
        }

        Sprite[] actuales = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().ToArray();
        if (actuales.Length == 8 && actuales.All(s => Mathf.Approximately(s.rect.width, 64f)))
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.SaveAndReimport();

        string nombreBase = System.IO.Path.GetFileNameWithoutExtension(ruta);

        SpriteDataProviderFactories fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        ISpriteEditorDataProvider datos = fabrica.GetSpriteEditorDataProviderFromObject(importer);
        datos.InitSpriteEditorDataProvider();

        SpriteRect[] rects = new SpriteRect[8];
        for (int i = 0; i < 8; i++)
        {
            int columna = i % 3;
            int fila = i / 3; // La fila 0 es la de arriba; en Unity la Y crece hacia arriba
            rects[i] = new SpriteRect
            {
                name = $"{nombreBase}_{i}",
                rect = new Rect(columna * 64, 192 - 64 * (fila + 1), 64, 64),
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
                spriteID = GUID.Generate()
            };
        }

        datos.SetSpriteRects(rects);

        ISpriteNameFileIdDataProvider nombres = datos.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nombres.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

        datos.Apply();
        importer.SaveAndReimport();
    }

    private static AnimationClip CrearClip(string rutaHoja, string rutaClip)
    {
        // Orden de lectura: de arriba a la izquierda hacia abajo a la derecha
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(rutaHoja)
            .OfType<Sprite>()
            .OrderByDescending(s => Mathf.FloorToInt(s.rect.center.y / 64f))
            .ThenBy(s => s.rect.x)
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogError("No se encontraron sprites en " + rutaHoja);
            return null;
        }

        AnimationClip clip = new AnimationClip { frameRate = FotogramasPorSegundo };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] frames = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            frames[i] = new ObjectReferenceKeyframe { time = i / FotogramasPorSegundo, value = sprites[i] };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);

        // Una sola vez: se queda en el último cuadro (el personaje tirado)
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.DeleteAsset(rutaClip);
        AssetDatabase.CreateAsset(clip, rutaClip);
        return clip;
    }
}
