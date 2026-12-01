using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CrearAcolito
{
    private const string CarpetaSprites = "Assets/Acólito de la vigilia/Acólito de la vigilia";
    private const string CarpetaSalida = "Assets/Acólito de la vigilia";
    private const string CarpetaAnimaciones = "Assets/Acólito de la vigilia/Animaciones";

    [MenuItem("Herramientas/Crear Acólito")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Crear Acólito", "Sal del modo Play antes de crear el enemigo.", "Ok");
            return;
        }

        AssetDatabase.Refresh();

        if (!AssetDatabase.IsValidFolder(CarpetaAnimaciones))
        {
            AssetDatabase.CreateFolder(CarpetaSalida, "Animaciones");
        }

        AnimationClip idle = CrearClip("Acolito_Idle", "IDLE", 8f, true);
        AnimationClip caminar = CrearClip("Acolito_Caminar", "WALK", 10f, true);
        AnimationClip ataque = CrearClip("Acolito_Ataque", "MELE", 12f, false);
        AnimationClip muerte = CrearClip("Acolito_Muerte", "death", 10f, false);

        if (idle == null || caminar == null || ataque == null || muerte == null)
        {
            EditorUtility.DisplayDialog("Crear Acólito", "No se pudieron leer los sprites. Revisa la carpeta del acólito.", "Ok");
            return;
        }

        AnimatorController controller = CrearController(idle, caminar, ataque, muerte);
        GameObject prefab = CrearPrefab(controller, idle);
        GameObject instancia = ColocarEnEscena(prefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (instancia != null)
        {
            Selection.activeGameObject = instancia;
        }

        Debug.Log("Acólito creado. Guarda la escena con Ctrl+S.");
    }

    private static int NumeroFinal(string nombre)
    {
        Match m = Regex.Match(nombre, @"(\d+)$");
        return m.Success ? int.Parse(m.Value) : 0;
    }

    private static AnimationClip CrearClip(string nombreClip, string nombreHoja, float fps, bool loop)
    {
        string rutaHoja = $"{CarpetaSprites}/{nombreHoja}.png";
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(rutaHoja)
            .OfType<Sprite>()
            .OrderBy(s => NumeroFinal(s.name))
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogError("No se encontraron sprites en " + rutaHoja);
            return null;
        }

        AnimationClip clip = new AnimationClip { frameRate = fps };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] frames = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            frames[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string rutaClip = $"{CarpetaAnimaciones}/{nombreClip}.anim";
        AssetDatabase.DeleteAsset(rutaClip);
        AssetDatabase.CreateAsset(clip, rutaClip);
        return clip;
    }

    private static AnimatorController CrearController(AnimationClip idle, AnimationClip caminar, AnimationClip ataque, AnimationClip muerte)
    {
        string ruta = $"{CarpetaSalida}/Acolito.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ruta);

        controller.AddParameter("Caminando", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Morir", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState estadoIdle = sm.AddState("Idle");
        estadoIdle.motion = idle;
        AnimatorState estadoCaminar = sm.AddState("Caminar");
        estadoCaminar.motion = caminar;
        AnimatorState estadoAtaque = sm.AddState("Ataque");
        estadoAtaque.motion = ataque;
        AnimatorState estadoMuerte = sm.AddState("Muerte");
        estadoMuerte.motion = muerte;
        sm.defaultState = estadoIdle;

        // Idle <-> Caminar
        AnimatorStateTransition t = estadoIdle.AddTransition(estadoCaminar);
        ConfigurarTransicion(t, false);
        t.AddCondition(AnimatorConditionMode.If, 0, "Caminando");

        t = estadoCaminar.AddTransition(estadoIdle);
        ConfigurarTransicion(t, false);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "Caminando");

        // Any State -> Ataque / Muerte
        t = sm.AddAnyStateTransition(estadoAtaque);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Atacar");

        t = sm.AddAnyStateTransition(estadoMuerte);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Morir");

        // Ataque -> Idle cuando termina
        t = estadoAtaque.AddTransition(estadoIdle);
        ConfigurarTransicion(t, true);

        return controller;
    }

    private static void ConfigurarTransicion(AnimatorStateTransition t, bool conTiempoDeSalida)
    {
        t.hasExitTime = conTiempoDeSalida;
        t.exitTime = 1f;
        t.duration = 0f;
    }

    private static GameObject CrearPrefab(AnimatorController controller, AnimationClip idle)
    {
        Sprite primerSprite = null;
        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(
            idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
        if (frames.Length > 0)
        {
            primerSprite = frames[0].value as Sprite;
        }

        GameObject go = new GameObject("Acolito");
        go.transform.localScale = new Vector3(1.4f, 1.4f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = primerSprite;
        sr.sortingOrder = 3;

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.22f, 0.44f);
        col.offset = new Vector2(0f, -0.02f);
        col.direction = CapsuleDirection2D.Vertical;

        string[] materiales = AssetDatabase.FindAssets("Friccion t:PhysicsMaterial2D");
        if (materiales.Length > 0)
        {
            col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(AssetDatabase.GUIDToAssetPath(materiales[0]));
        }

        go.AddComponent<Acolito>();

        string ruta = $"{CarpetaSalida}/Acolito.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject ColocarEnEscena(GameObject prefab)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instancia == null)
            return null;

        Undo.RegisterCreatedObjectUndo(instancia, "Crear Acólito");

        VidaPersonaje vida = Object.FindAnyObjectByType<VidaPersonaje>();
        if (vida != null)
        {
            instancia.transform.position = vida.transform.position + new Vector3(12f, 0.5f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return instancia;
    }
}
