using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CrearEnemigo
{
    private const string CarpetaSprites = "Assets/Enemigo/proyeccion-20261104T032251Z-1-001/proyeccion";
    private const string CarpetaSalida = "Assets/Enemigo";
    private const string CarpetaAnimaciones = "Assets/Enemigo/Animaciones";
    private const string LayerProyectiles = "Proyectiles";

    [MenuItem("Herramientas/Crear Enemigo")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Crear Enemigo", "Sal del modo Play antes de crear el enemigo.", "Ok");
            return;
        }

        AssetDatabase.Refresh();

        AsegurarLayer(LayerProyectiles);
        int layerProyectiles = LayerMask.NameToLayer(LayerProyectiles);

        if (!AssetDatabase.IsValidFolder(CarpetaAnimaciones))
        {
            AssetDatabase.CreateFolder(CarpetaSalida, "Animaciones");
        }

        // --- Animaciones ---
        AnimationClip idle = CrearClip("Enemigo_Idle", "IDLEenemigo", 8f, true);
        AnimationClip caminar = CrearClip("Enemigo_Caminar", "WALKenemigo", 10f, true);
        AnimationClip ataque = CrearClip("Enemigo_Ataque", "ATACKenemigo", 12f, false);
        AnimationClip herido = CrearClip("Enemigo_Herido", "HURTenemigo", 12f, false);
        AnimationClip muerte = CrearClip("Enemigo_Muerte", "DEATHenemigo", 10f, false);

        if (idle == null || caminar == null || ataque == null || herido == null || muerte == null)
        {
            EditorUtility.DisplayDialog("Crear Enemigo", "No se pudieron leer los sprites. Revisa la carpeta de sprites del enemigo.", "Ok");
            return;
        }

        // --- Animator Controller ---
        AnimatorController controller = CrearController(idle, caminar, ataque, herido, muerte);

        // --- Prefab del proyectil ---
        GameObject prefabProyectil = CrearPrefabProyectil(layerProyectiles);

        // --- Prefab del enemigo ---
        GameObject prefabEnemigo = CrearPrefabEnemigo(controller, idle, prefabProyectil);

        // --- Escena: parry del jugador y enemigo de prueba ---
        ConfigurarJugador(layerProyectiles);
        GameObject instancia = ColocarEnEscena(prefabEnemigo);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (instancia != null)
        {
            Selection.activeGameObject = instancia;
        }

        Debug.Log("Enemigo creado. Guarda la escena con Ctrl+S.");
    }

    private static void AsegurarLayer(string nombre)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 8; i < 32; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue == nombre)
                return;
        }

        for (int i = 8; i < 32; i++)
        {
            SerializedProperty capa = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(capa.stringValue))
            {
                capa.stringValue = nombre;
                tagManager.ApplyModifiedProperties();
                return;
            }
        }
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

    private static AnimatorController CrearController(AnimationClip idle, AnimationClip caminar, AnimationClip ataque, AnimationClip herido, AnimationClip muerte)
    {
        string ruta = $"{CarpetaSalida}/Enemigo.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ruta);

        controller.AddParameter("Caminando", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Herido", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Morir", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState estadoIdle = sm.AddState("Idle");
        estadoIdle.motion = idle;
        AnimatorState estadoCaminar = sm.AddState("Caminar");
        estadoCaminar.motion = caminar;
        AnimatorState estadoAtaque = sm.AddState("Ataque");
        estadoAtaque.motion = ataque;
        AnimatorState estadoHerido = sm.AddState("Herido");
        estadoHerido.motion = herido;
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

        // Any State -> Ataque / Herido / Muerte
        t = sm.AddAnyStateTransition(estadoAtaque);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Atacar");

        t = sm.AddAnyStateTransition(estadoHerido);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Herido");

        t = sm.AddAnyStateTransition(estadoMuerte);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Morir");

        // Ataque / Herido -> Idle cuando terminan
        t = estadoAtaque.AddTransition(estadoIdle);
        ConfigurarTransicion(t, true);

        t = estadoHerido.AddTransition(estadoIdle);
        ConfigurarTransicion(t, true);

        return controller;
    }

    private static void ConfigurarTransicion(AnimatorStateTransition t, bool conTiempoDeSalida)
    {
        t.hasExitTime = conTiempoDeSalida;
        t.exitTime = 1f;
        t.duration = 0f;
    }

    private static GameObject CrearPrefabProyectil(int layer)
    {
        string rutaSprite = $"{CarpetaSalida}/Proyectil.png";
        TextureImporter importer = AssetImporter.GetAtPath(rutaSprite) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(rutaSprite);

        GameObject go = new GameObject("Proyectil");
        if (layer >= 0)
        {
            go.layer = layer;
        }

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.12f;

        go.AddComponent<Projectile>();

        string ruta = $"{CarpetaSalida}/Proyectil.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject CrearPrefabEnemigo(AnimatorController controller, AnimationClip idle, GameObject prefabProyectil)
    {
        Sprite primerSprite = null;
        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(
            idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));
        if (frames.Length > 0)
        {
            primerSprite = frames[0].value as Sprite;
        }

        GameObject go = new GameObject("Enemigo");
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
        col.size = new Vector2(0.22f, 0.46f);
        col.offset = new Vector2(0f, -0.02f);
        col.direction = CapsuleDirection2D.Vertical;

        string[] materiales = AssetDatabase.FindAssets("Friccion t:PhysicsMaterial2D");
        if (materiales.Length > 0)
        {
            col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(AssetDatabase.GUIDToAssetPath(materiales[0]));
        }

        Enemigo enemigo = go.AddComponent<Enemigo>();
        SerializedObject so = new SerializedObject(enemigo);
        so.FindProperty("prefabProyectil").objectReferenceValue = prefabProyectil;
        so.ApplyModifiedPropertiesWithoutUndo();

        string ruta = $"{CarpetaSalida}/Enemigo.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void ConfigurarJugador(int layerProyectiles)
    {
        VidaPersonaje vida = Object.FindAnyObjectByType<VidaPersonaje>();
        if (vida == null)
            return;

        GameObject jugador = vida.gameObject;

        ParryShield parry = jugador.GetComponent<ParryShield>();
        if (parry == null)
        {
            parry = Undo.AddComponent<ParryShield>(jugador);
        }

        if (layerProyectiles >= 0)
        {
            SerializedObject so = new SerializedObject(parry);
            so.FindProperty("capaProyectiles").intValue = 1 << layerProyectiles;
            so.ApplyModifiedProperties();
        }

        EditorUtility.SetDirty(jugador);
    }

    private static GameObject ColocarEnEscena(GameObject prefabEnemigo)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(prefabEnemigo) as GameObject;
        if (instancia == null)
            return null;

        Undo.RegisterCreatedObjectUndo(instancia, "Crear Enemigo");

        VidaPersonaje vida = Object.FindAnyObjectByType<VidaPersonaje>();
        if (vida != null)
        {
            instancia.transform.position = vida.transform.position + new Vector3(6f, 0.5f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return instancia;
    }
}
