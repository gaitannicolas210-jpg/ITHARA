using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

// Crea el Oráculo menor (dispara fuego a distancia) y el Vigilante (puño de fuego cuerpo a cuerpo)
public static class CrearNuevosEnemigos
{
    private const string CarpetaOraculo = "Assets/Oráculo menor";
    private const string SpritesOraculo = "Assets/Oráculo menor/Oráculo menor";
    private const string CarpetaVigilante = "Assets/vigilante";
    private const string SpritesVigilante = "Assets/vigilante/vigilante";

    private const string CarpetaSacerdote = "Assets/sacerdote2";
    private const string SpritesSacerdote = "Assets/sacerdote2/sacerdote";

    // Sacerdote: lanza llamaradas desde el orbe que lleva en la mano (a distancia, como el Oráculo pero más resistente)
    [MenuItem("Herramientas/Crear Sacerdote")]
    public static void CrearSacerdote()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Crear sacerdote", "Sal del modo Play antes de crear el enemigo.", "Ok");
            return;
        }

        AssetDatabase.Refresh();

        // Las hojas venían cortadas en automático (partían el fuego en trocitos): se recortan en cuadrícula de 64x64
        foreach (string hoja in new[] { "IDLE", "WALK", "ATACK", "HURT", "DEATH" })
        {
            RecortarEnCuadricula($"{SpritesSacerdote}/{hoja}.png", hoja);
        }

        AsegurarCarpeta(CarpetaSacerdote, "Animaciones");

        // Usa la misma bola de fuego del Oráculo (si no existe todavía, la crea)
        GameObject bolaFuego = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarpetaOraculo}/BolaFuego.prefab");
        if (bolaFuego == null)
        {
            bolaFuego = CrearPrefabBolaFuego(LayerMask.NameToLayer("Proyectiles"));
        }

        GameObject prefab = CrearEnemigo(
            "Sacerdote", CarpetaSacerdote, SpritesSacerdote, true,
            "IDLE", "WALK", "ATACK", "HURT", "DEATH", bolaFuego,
            60f, 3f, 0.35f);

        if (prefab == null)
        {
            EditorUtility.DisplayDialog("Crear sacerdote", "No se pudieron leer los sprites. Revisa la consola.", "Ok");
            return;
        }

        GameObject instancia = ColocarEnEscena(prefab, 14f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (instancia != null)
        {
            Selection.activeGameObject = instancia;
        }

        Debug.Log("Sacerdote creado (60 de vida, lanza fuego cada 3 s). Guarda la escena con Ctrl+S.");
    }

    [MenuItem("Herramientas/Crear Oráculo y Vigilante")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Crear enemigos", "Sal del modo Play antes de crear los enemigos.", "Ok");
            return;
        }

        AssetDatabase.Refresh();

        // Las hojas del Oráculo estaban cortadas en automático y partían el fuego en trocitos: se recortan en cuadrícula de 64x64
        foreach (string hoja in new[] { "IDLE", "WALK", "ATACK", "HURT", "DEATH" })
        {
            RecortarEnCuadricula($"{SpritesOraculo}/{hoja}.png", hoja);
        }

        AsegurarCarpeta(CarpetaOraculo, "Animaciones");
        AsegurarCarpeta(CarpetaVigilante, "Animaciones");

        int layerProyectiles = LayerMask.NameToLayer("Proyectiles");
        GameObject bolaFuego = CrearPrefabBolaFuego(layerProyectiles);

        GameObject oraculo = CrearEnemigo(
            "Oraculo", CarpetaOraculo, SpritesOraculo, true,
            "IDLE", "WALK", "ATACK", "HURT", "DEATH", bolaFuego);

        GameObject vigilante = CrearEnemigo(
            "Vigilante", CarpetaVigilante, SpritesVigilante, false,
            "IDLE", "WALK", "ATACK", null, "DEATH", null);

        if (oraculo == null || vigilante == null)
        {
            EditorUtility.DisplayDialog("Crear enemigos", "No se pudieron leer los sprites. Revisa la consola.", "Ok");
            return;
        }

        GameObject instanciaOraculo = ColocarEnEscena(oraculo, 16f);
        GameObject instanciaVigilante = ColocarEnEscena(vigilante, 20f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (instanciaOraculo != null)
        {
            Selection.objects = new Object[] { instanciaOraculo, instanciaVigilante };
        }

        Debug.Log("Oráculo menor y Vigilante creados. Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Sprites

    private static void RecortarEnCuadricula(string ruta, string nombreHoja)
    {
        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("No se encontró " + ruta);
            return;
        }

        // Si ya tiene los 8 cuadros, no hace falta recortar otra vez
        if (AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().Count() == 8)
            return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.SaveAndReimport();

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
                name = $"{nombreHoja}_{i}",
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

    private static int NumeroFinal(string nombre)
    {
        Match m = Regex.Match(nombre, @"(\d+)$");
        return m.Success ? int.Parse(m.Value) : 0;
    }

    // ------------------------------------------------------------ Animaciones

    private static void AsegurarCarpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder($"{padre}/{nombre}"))
        {
            AssetDatabase.CreateFolder(padre, nombre);
        }
    }

    private static AnimationClip CrearClip(string carpetaSalida, string prefijo, string estado, string carpetaSprites, string hoja, float fps, bool loop)
    {
        string rutaHoja = $"{carpetaSprites}/{hoja}.png";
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

        string rutaClip = $"{carpetaSalida}/Animaciones/{prefijo}_{estado}.anim";
        AssetDatabase.DeleteAsset(rutaClip);
        AssetDatabase.CreateAsset(clip, rutaClip);
        return clip;
    }

    private static void ConfigurarTransicion(AnimatorStateTransition t, bool conTiempoDeSalida)
    {
        t.hasExitTime = conTiempoDeSalida;
        t.exitTime = 1f;
        t.duration = 0f;
    }

    private static AnimatorController CrearController(string carpetaSalida, string nombre,
        AnimationClip idle, AnimationClip caminar, AnimationClip ataque, AnimationClip herido, AnimationClip muerte)
    {
        string ruta = $"{carpetaSalida}/{nombre}.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ruta);

        controller.AddParameter("Caminando", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
        if (herido != null)
        {
            controller.AddParameter("Herido", AnimatorControllerParameterType.Trigger);
        }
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

        AnimatorStateTransition t = estadoIdle.AddTransition(estadoCaminar);
        ConfigurarTransicion(t, false);
        t.AddCondition(AnimatorConditionMode.If, 0, "Caminando");

        t = estadoCaminar.AddTransition(estadoIdle);
        ConfigurarTransicion(t, false);
        t.AddCondition(AnimatorConditionMode.IfNot, 0, "Caminando");

        t = sm.AddAnyStateTransition(estadoAtaque);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Atacar");

        t = sm.AddAnyStateTransition(estadoMuerte);
        ConfigurarTransicion(t, false);
        t.canTransitionToSelf = false;
        t.AddCondition(AnimatorConditionMode.If, 0, "Morir");

        t = estadoAtaque.AddTransition(estadoIdle);
        ConfigurarTransicion(t, true);

        if (herido != null)
        {
            AnimatorState estadoHerido = sm.AddState("Herido");
            estadoHerido.motion = herido;

            t = sm.AddAnyStateTransition(estadoHerido);
            ConfigurarTransicion(t, false);
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0, "Herido");

            t = estadoHerido.AddTransition(estadoIdle);
            ConfigurarTransicion(t, true);
        }

        return controller;
    }

    // ------------------------------------------------------------ Prefabs

    private static GameObject CrearPrefabBolaFuego(int layer)
    {
        string rutaSprite = $"{CarpetaOraculo}/BolaFuego.png";
        TextureImporter importer = AssetImporter.GetAtPath(rutaSprite) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }

        GameObject go = new GameObject("BolaFuego");
        if (layer >= 0)
        {
            go.layer = layer;
        }

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(rutaSprite);
        sr.sortingOrder = 5;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.12f;

        go.AddComponent<Projectile>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{CarpetaOraculo}/BolaFuego.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject CrearEnemigo(string nombre, string carpeta, string carpetaSprites, bool aDistancia,
        string hojaIdle, string hojaCaminar, string hojaAtaque, string hojaHerido, string hojaMuerte, GameObject proyectil,
        float vida = 30f, float cooldown = 2.2f, float retardoDisparo = 0.55f)
    {
        AnimationClip idle = CrearClip(carpeta, nombre, "Idle", carpetaSprites, hojaIdle, 8f, true);
        AnimationClip caminar = CrearClip(carpeta, nombre, "Caminar", carpetaSprites, hojaCaminar, 10f, true);
        AnimationClip ataque = CrearClip(carpeta, nombre, "Ataque", carpetaSprites, hojaAtaque, 12f, false);
        AnimationClip herido = hojaHerido != null ? CrearClip(carpeta, nombre, "Herido", carpetaSprites, hojaHerido, 12f, false) : null;
        AnimationClip muerte = CrearClip(carpeta, nombre, "Muerte", carpetaSprites, hojaMuerte, 10f, false);

        if (idle == null || caminar == null || ataque == null || muerte == null || (hojaHerido != null && herido == null))
            return null;

        AnimatorController controller = CrearController(carpeta, nombre, idle, caminar, ataque, herido, muerte);

        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(
            idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));

        GameObject go = new GameObject(nombre);
        go.transform.localScale = new Vector3(1.4f, 1.4f, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0].value as Sprite : null;
        sr.sortingOrder = 3;

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.24f, 0.44f);
        col.offset = new Vector2(0f, -0.02f);
        col.direction = CapsuleDirection2D.Vertical;

        string[] materiales = AssetDatabase.FindAssets("Friccion t:PhysicsMaterial2D");
        if (materiales.Length > 0)
        {
            col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(AssetDatabase.GUIDToAssetPath(materiales[0]));
        }

        if (aDistancia)
        {
            Enemigo enemigo = go.AddComponent<Enemigo>();
            SerializedObject so = new SerializedObject(enemigo);
            so.FindProperty("prefabProyectil").objectReferenceValue = proyectil;
            so.FindProperty("vidaMaxima").floatValue = vida;
            so.FindProperty("cooldownAtaque").floatValue = cooldown;
            so.FindProperty("retardoDisparo").floatValue = retardoDisparo; // Momento del ataque en que sale el fuego
            so.FindProperty("spriteMiraIzquierda").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Acolito vigilante = go.AddComponent<Acolito>();
            SerializedObject so = new SerializedObject(vigilante);
            so.FindProperty("vidaMaxima").floatValue = 80f;
            so.FindProperty("dano").floatValue = 20f;
            so.FindProperty("retardoGolpe").floatValue = 0.45f; // El puño de fuego pega hacia el cuadro 6
            so.FindProperty("spriteMiraIzquierda").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{carpeta}/{nombre}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject ColocarEnEscena(GameObject prefab, float distanciaX)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instancia == null)
            return null;

        Undo.RegisterCreatedObjectUndo(instancia, "Crear " + prefab.name);

        VidaPersonaje vida = Object.FindAnyObjectByType<VidaPersonaje>();
        if (vida != null)
        {
            instancia.transform.position = vida.transform.position + new Vector3(distanciaX, 0.5f, 0f);
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return instancia;
    }
}
