using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

// Crea el jefe final a partir de las hojas de la carpeta "boss_final":
// corta las hojas en cuadrícula, las deja todas al mismo tamaño y con el pivote en los pies,
// crea las animaciones, el Animator, el prefab y lo coloca en la escena.
public static class CrearBossFinal
{
    private const string Carpeta = "Assets/boss_final";
    private const string RutaBolaFuego = "Assets/Oráculo menor/BolaFuego.prefab";

    private const float AlturaBoss = 1.8f; // Alto del jefe en unidades del mundo (el jugador mide unos 0.6)
    private const float DistanciaAlJugador = 12f;

    private struct Hoja
    {
        public string archivo;
        public int columnas, filas, cuadros;
        public string clip;
        public float fps;
        public bool bucle;

        public Hoja(string archivo, int columnas, int filas, int cuadros, string clip, float fps, bool bucle)
        {
            this.archivo = archivo;
            this.columnas = columnas;
            this.filas = filas;
            this.cuadros = cuadros;
            this.clip = clip;
            this.fps = fps;
            this.bucle = bucle;
        }
    }

    // Nota: "salto.png" es idéntica a "ATACK melee.png", así que el jefe no tiene animación de salto
    private static readonly Hoja[] Hojas =
    {
        new Hoja("IDLE", 8, 1, 8, "Idle", 8f, true),
        new Hoja("ATACK melee", 4, 4, 16, "AtaqueMelee", 16f, false),
        new Hoja("atack magic", 4, 4, 16, "AtaqueMagia", 16f, false),
        new Hoja("hurt", 4, 4, 16, "Herido", 24f, false),
        new Hoja("DEATH", 4, 4, 14, "Muerte", 10f, false),
    };

    [MenuItem("Herramientas/Crear Boss Final")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Boss final", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        AssetDatabase.Refresh();

        if (!AssetDatabase.IsValidFolder(Carpeta + "/Animaciones"))
        {
            AssetDatabase.CreateFolder(Carpeta, "Animaciones");
        }

        // 1. Cortar cada hoja y crear su animación
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        foreach (Hoja hoja in Hojas)
        {
            if (!PrepararHoja(hoja))
                return;

            AnimationClip clip = CrearClip(hoja);
            if (clip == null)
                return;

            clips[hoja.clip] = clip;
        }

        // 2. Animator
        AnimatorController controller = CrearController(clips);

        // 3. Prefab
        GameObject bolaFuego = AssetDatabase.LoadAssetAtPath<GameObject>(RutaBolaFuego);
        if (bolaFuego == null)
        {
            Debug.LogWarning("No encontré " + RutaBolaFuego + ": el jefe no podrá lanzar magia. Crea primero el Oráculo con Herramientas > Crear Oráculo y Vigilante.");
        }
        GameObject prefab = CrearPrefab(controller, clips["Idle"], bolaFuego);

        // 4. Colocarlo en la escena (si ya hay uno no se duplica)
        BossFinal existente = Object.FindAnyObjectByType<BossFinal>();
        string resumenEscena;
        if (existente != null)
        {
            Selection.activeGameObject = existente.gameObject;
            resumenEscena = "Ya había un jefe en la escena: no puse otro (se actualizó con el prefab nuevo).";
        }
        else
        {
            GameObject instancia = ColocarEnEscena(prefab);
            Selection.activeGameObject = instancia;
            resumenEscena = $"Jefe colocado en ({instancia.transform.position.x:F1}, {instancia.transform.position.y:F1}). Arrástralo al lugar de la pelea.";
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("Boss final creado: 400 de vida, cuerpo a cuerpo + magia, fase 2 con la mitad de la vida. " + resumenEscena + " Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Sprites

    // Devuelve el rectángulo de un cuadro en coordenadas de la textura (y crece hacia arriba)
    private static RectInt Celda(Hoja hoja, int indice, int ancho, int alto)
    {
        int columna = indice % hoja.columnas;
        int fila = indice / hoja.columnas;

        int x0 = Mathf.RoundToInt(columna * ancho / (float)hoja.columnas);
        int x1 = Mathf.RoundToInt((columna + 1) * ancho / (float)hoja.columnas);
        int yArriba = Mathf.RoundToInt(fila * alto / (float)hoja.filas);
        int yAbajo = Mathf.RoundToInt((fila + 1) * alto / (float)hoja.filas);

        return new RectInt(x0, alto - yAbajo, x1 - x0, yAbajo - yArriba);
    }

    private static bool PrepararHoja(Hoja hoja)
    {
        string ruta = $"{Carpeta}/{hoja.archivo}.png";
        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Boss final", "No encontré la imagen " + ruta, "Ok");
            return false;
        }

        // Se mide el primer cuadro (el jefe de pie) en la imagen original
        Texture2D textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        textura.LoadImage(File.ReadAllBytes(ruta));
        int ancho = textura.width;
        int alto = textura.height;
        Color32[] pixeles = textura.GetPixels32();
        Object.DestroyImmediate(textura);

        RectInt primera = Celda(hoja, 0, ancho, alto);
        int bajo = int.MaxValue;
        int alta = int.MinValue;
        for (int y = primera.yMin; y < primera.yMax; y++)
        {
            for (int x = primera.xMin; x < primera.xMax; x++)
            {
                if (pixeles[y * ancho + x].a > 96)
                {
                    bajo = Mathf.Min(bajo, y);
                    alta = Mathf.Max(alta, y);
                }
            }
        }

        if (alta < bajo)
        {
            EditorUtility.DisplayDialog("Boss final", "No pude medir al jefe en " + ruta, "Ok");
            return false;
        }

        float alturaPx = alta - bajo + 1;
        float piesRelativos = bajo - primera.yMin; // Píxeles entre el borde de abajo del cuadro y los pies

        // Todas las hojas se ajustan para que el jefe de pie mida lo mismo, aunque cada imagen lo dibuje de otro tamaño
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = alturaPx / AlturaBoss;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        SpriteDataProviderFactories fabrica = new SpriteDataProviderFactories();
        fabrica.Init();
        ISpriteEditorDataProvider datos = fabrica.GetSpriteEditorDataProviderFromObject(importer);
        datos.InitSpriteEditorDataProvider();

        // Conserva los identificadores si la hoja ya estaba cortada (para no romper referencias)
        Dictionary<string, GUID> anteriores = new Dictionary<string, GUID>();
        foreach (SpriteRect viejo in datos.GetSpriteRects())
        {
            anteriores[viejo.name] = viejo.spriteID;
        }

        SpriteRect[] rects = new SpriteRect[hoja.cuadros];
        for (int i = 0; i < hoja.cuadros; i++)
        {
            RectInt c = Celda(hoja, i, ancho, alto);
            string nombre = $"{hoja.clip}_{i}";

            rects[i] = new SpriteRect
            {
                name = nombre,
                rect = new Rect(c.x, c.y, c.width, c.height),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.5f, piesRelativos / c.height), // Centrado y con los pies como punto de apoyo
                spriteID = anteriores.TryGetValue(nombre, out GUID id) ? id : GUID.Generate()
            };
        }

        datos.SetSpriteRects(rects);

        ISpriteNameFileIdDataProvider nombres = datos.GetDataProvider<ISpriteNameFileIdDataProvider>();
        nombres.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());

        datos.Apply();
        importer.SaveAndReimport();
        return true;
    }

    // ------------------------------------------------------------ Animaciones

    private static int NumeroFinal(string nombre)
    {
        Match m = Regex.Match(nombre, @"(\d+)$");
        return m.Success ? int.Parse(m.Value) : 0;
    }

    private static AnimationClip CrearClip(Hoja hoja)
    {
        string rutaHoja = $"{Carpeta}/{hoja.archivo}.png";
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(rutaHoja)
            .OfType<Sprite>()
            .OrderBy(s => NumeroFinal(s.name))
            .ToArray();

        if (sprites.Length == 0)
        {
            Debug.LogError("No se encontraron sprites en " + rutaHoja);
            return null;
        }

        AnimationClip clip = new AnimationClip { frameRate = hoja.fps };

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        ObjectReferenceKeyframe[] frames = new ObjectReferenceKeyframe[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            frames[i] = new ObjectReferenceKeyframe { time = i / hoja.fps, value = sprites[i] };
        }
        AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = hoja.bucle;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string rutaClip = $"{Carpeta}/Animaciones/Boss_{hoja.clip}.anim";
        AssetDatabase.DeleteAsset(rutaClip);
        AssetDatabase.CreateAsset(clip, rutaClip);
        return clip;
    }

    private static void Transicion(AnimatorStateTransition t, bool conTiempoDeSalida)
    {
        t.hasExitTime = conTiempoDeSalida;
        t.exitTime = 1f;
        t.duration = 0f;
    }

    private static AnimatorController CrearController(Dictionary<string, AnimationClip> clips)
    {
        string ruta = Carpeta + "/Boss.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ruta);

        controller.AddParameter("AtacarMelee", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("AtacarMagia", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Herido", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Morir", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idle = sm.AddState("Idle");
        idle.motion = clips["Idle"];
        sm.defaultState = idle;

        foreach (var (estado, clip, trigger, vuelveAIdle) in new[]
        {
            ("AtaqueMelee", "AtaqueMelee", "AtacarMelee", true),
            ("AtaqueMagia", "AtaqueMagia", "AtacarMagia", true),
            ("Herido", "Herido", "Herido", true),
            ("Muerte", "Muerte", "Morir", false),
        })
        {
            AnimatorState s = sm.AddState(estado);
            s.motion = clips[clip];

            AnimatorStateTransition entrada = sm.AddAnyStateTransition(s);
            Transicion(entrada, false);
            entrada.canTransitionToSelf = false;
            entrada.AddCondition(AnimatorConditionMode.If, 0, trigger);

            if (vuelveAIdle)
            {
                Transicion(s.AddTransition(idle), true);
            }
        }

        return controller;
    }

    // ------------------------------------------------------------ Prefab y escena

    private static GameObject CrearPrefab(AnimatorController controller, AnimationClip idle, GameObject bolaFuego)
    {
        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(
            idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));

        GameObject go = new GameObject("BossFinal");

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0].value as Sprite : null;
        sr.sortingOrder = 4;

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.mass = 10f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // El pivote está en los pies: el collider sube desde ahí
        CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
        col.size = new Vector2(0.55f, AlturaBoss * 0.92f);
        col.offset = new Vector2(0f, AlturaBoss * 0.46f);
        col.direction = CapsuleDirection2D.Vertical;

        string[] materiales = AssetDatabase.FindAssets("Friccion t:PhysicsMaterial2D");
        if (materiales.Length > 0)
        {
            col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(AssetDatabase.GUIDToAssetPath(materiales[0]));
        }

        BossFinal jefe = go.AddComponent<BossFinal>();
        SerializedObject so = new SerializedObject(jefe);
        so.FindProperty("prefabProyectil").objectReferenceValue = bolaFuego;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, Carpeta + "/BossFinal.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject ColocarEnEscena(GameObject prefab)
    {
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();

        // Junto al objeto seleccionado (si no es el jugador) o lejos a la derecha del jugador
        Vector2 punto;
        Transform seleccionado = Selection.activeTransform;
        if (seleccionado != null && (jugador == null || !seleccionado.IsChildOf(jugador.transform)))
        {
            punto = seleccionado.position;
        }
        else if (jugador != null)
        {
            punto = (Vector2)jugador.transform.position + Vector2.right * DistanciaAlJugador;
        }
        else
        {
            SceneView vista = SceneView.lastActiveSceneView;
            punto = vista != null ? (Vector2)vista.pivot : Vector2.zero;
        }

        Vector2 posicion = BuscarSuelo(punto, jugador);

        GameObject instancia = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        Undo.RegisterCreatedObjectUndo(instancia, "Crear boss final");
        instancia.transform.position = new Vector3(posicion.x, posicion.y, 0f); // El pivote del jefe está en sus pies
        return instancia;
    }

    // Baja desde arriba hasta el primer collider sólido para dejarlo apoyado en el suelo
    private static Vector2 BuscarSuelo(Vector2 desde, VidaPersonaje jugador)
    {
        Physics2D.SyncTransforms();

        RaycastHit2D[] impactos = Physics2D.RaycastAll(desde + Vector2.up * 3f, Vector2.down, 20f);
        foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
        {
            if (impacto.collider == null || impacto.collider.isTrigger)
                continue;

            if (jugador != null && impacto.collider.transform.IsChildOf(jugador.transform))
                continue;

            return impacto.point;
        }

        return desde;
    }
}
