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

// Crea las tres bestias de la carpeta "MOSTROS/ENEMIGOS" (bestia 1, 2 y 3):
// corta las hojas (cuadrícula de 3 x 3, 8 cuadros), crea las animaciones, el Animator y un prefab por bestia,
// y las coloca sobre los pisos y plataformas de los mapas nuevos.
public static class CrearBestias
{
    private const string CarpetaBase = "Assets/MOSTROS/ENEMIGOS";
    private const string CarpetaSalida = "Assets/MOSTROS";
    private const string NombreGrupo = "Bestias";
    private const string PrefijoPisos = "Pisos y plataformas - ";

    // Todas las bestias se dibujan al mismo tamaño de píxel: así se conserva su tamaño relativo.
    // Con 60 píxeles por unidad, una bestia de pie mide aproximadamente 1 unidad (el jugador mide unas 0.6).
    private const float PixelesPorUnidad = 60f;

    private const int Columnas = 3;
    private const int Filas = 3;
    private const int Cuadros = 8;

    private struct Datos
    {
        public string carpeta;       // Carpeta de las hojas
        public string hojaMuerte;    // Nombre del archivo de muerte (la bestia 1 lo llama DEAD)
        public string nombre;
        public float vida, velocidadPatrulla, velocidadPersecucion, dano, rangoAtaque, cooldown, contacto;

        public Datos(string carpeta, string hojaMuerte, string nombre, float vida, float velPatrulla, float velPersecucion,
            float dano, float rangoAtaque, float cooldown, float contacto)
        {
            this.carpeta = carpeta;
            this.hojaMuerte = hojaMuerte;
            this.nombre = nombre;
            this.vida = vida;
            velocidadPatrulla = velPatrulla;
            velocidadPersecucion = velPersecucion;
            this.dano = dano;
            this.rangoAtaque = rangoAtaque;
            this.cooldown = cooldown;
            this.contacto = contacto;
        }
    }

    // La bestia 1 es la más rápida y débil, la 3 la más lenta, grande y dura
    private static readonly Datos[] Bestias =
    {
        new Datos("bestia 1", "DEAD",  "Bestia1", 50f,  1.1f, 2.8f, 12f, 0.95f, 1.2f, 5f),
        new Datos("bestia 2", "DEATH", "Bestia2", 80f,  1.0f, 2.4f, 16f, 1.00f, 1.5f, 6f),
        new Datos("bestia 3", "DEATH", "Bestia3", 120f, 0.8f, 2.0f, 22f, 1.10f, 1.8f, 8f),
    };

    private struct Hoja
    {
        public string archivo, clip;
        public float fps;
        public bool bucle;

        public Hoja(string archivo, string clip, float fps, bool bucle)
        {
            this.archivo = archivo;
            this.clip = clip;
            this.fps = fps;
            this.bucle = bucle;
        }
    }

    // Medidas del primer cuadro de pie (en píxeles de la hoja): de ellas salen el pivote y el collider
    private struct Medidas
    {
        public float pivoteX, pivoteY;  // Pivote (0 a 1) dentro de cada cuadro: centrado en el cuerpo y con los pies abajo
        public float altura, ancho;     // Tamaño del cuerpo en unidades del mundo
    }

    [MenuItem("Herramientas/Crear Bestias (MOSTROS)")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Bestias", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        AssetDatabase.Refresh();

        if (!AssetDatabase.IsValidFolder(CarpetaSalida + "/Animaciones"))
        {
            AssetDatabase.CreateFolder(CarpetaSalida, "Animaciones");
        }
        if (!AssetDatabase.IsValidFolder(CarpetaSalida + "/Prefabs"))
        {
            AssetDatabase.CreateFolder(CarpetaSalida, "Prefabs");
        }

        List<GameObject> prefabs = new List<GameObject>();
        foreach (Datos bestia in Bestias)
        {
            GameObject prefab = CrearBestia(bestia);
            if (prefab == null)
                return;

            prefabs.Add(prefab);
        }

        string resumen = Colocar(prefabs);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("Bestias creadas (prefabs en Assets/MOSTROS/Prefabs). " + resumen + " Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Una bestia

    private static GameObject CrearBestia(Datos b)
    {
        Hoja[] hojas =
        {
            new Hoja("IDLE", "Idle", 8f, true),
            new Hoja("RUN", "Correr", 12f, true),
            new Hoja("ATACK", "Ataque", 12f, false),
            new Hoja(b.hojaMuerte, "Muerte", 10f, false),
        };

        string rutaIdle = $"{CarpetaBase}/{b.carpeta}/IDLE.png";
        if (!MedirIdle(rutaIdle, out Medidas medidas))
            return null;

        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        foreach (Hoja hoja in hojas)
        {
            string ruta = $"{CarpetaBase}/{b.carpeta}/{hoja.archivo}.png";
            if (!PrepararHoja(ruta, hoja.clip, medidas))
                return null;

            AnimationClip clip = CrearClip(b, hoja, ruta);
            if (clip == null)
                return null;

            clips[hoja.clip] = clip;
        }

        AnimatorController controller = CrearController(b, clips);
        return CrearPrefab(b, controller, clips["Idle"], medidas);
    }

    private static Texture2D CargarTextura(string ruta, out Color32[] pixeles)
    {
        Texture2D textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        textura.LoadImage(File.ReadAllBytes(ruta));
        pixeles = textura.GetPixels32();
        return textura;
    }

    // Devuelve el rectángulo de un cuadro (el origen de y está abajo, como en Unity)
    private static RectInt Celda(int indice, int ancho, int alto)
    {
        int columna = indice % Columnas;
        int fila = indice / Columnas;

        int x0 = Mathf.RoundToInt(columna * ancho / (float)Columnas);
        int x1 = Mathf.RoundToInt((columna + 1) * ancho / (float)Columnas);
        int yArriba = Mathf.RoundToInt(fila * alto / (float)Filas);
        int yAbajo = Mathf.RoundToInt((fila + 1) * alto / (float)Filas);

        return new RectInt(x0, alto - yAbajo, x1 - x0, yAbajo - yArriba);
    }

    // Mide la bestia de pie (primer cuadro de IDLE): dónde están sus pies y qué tan grande es
    private static bool MedirIdle(string ruta, out Medidas medidas)
    {
        medidas = new Medidas();

        if (!File.Exists(ruta))
        {
            EditorUtility.DisplayDialog("Bestias", "No encontré la imagen " + ruta, "Ok");
            return false;
        }

        Texture2D textura = CargarTextura(ruta, out Color32[] pixeles);
        int ancho = textura.width;
        int alto = textura.height;
        Object.DestroyImmediate(textura);

        RectInt c = Celda(0, ancho, alto);
        int bajo = int.MaxValue, alta = int.MinValue, izq = int.MaxValue, der = int.MinValue;
        for (int y = c.yMin; y < c.yMax; y++)
        {
            for (int x = c.xMin; x < c.xMax; x++)
            {
                if (pixeles[y * ancho + x].a > 96)
                {
                    bajo = Mathf.Min(bajo, y);
                    alta = Mathf.Max(alta, y);
                    izq = Mathf.Min(izq, x);
                    der = Mathf.Max(der, x);
                }
            }
        }

        if (alta < bajo)
        {
            EditorUtility.DisplayDialog("Bestias", "No pude medir a la bestia en " + ruta, "Ok");
            return false;
        }

        medidas.pivoteX = ((izq + der + 1) / 2f - c.xMin) / c.width;
        medidas.pivoteY = (bajo - c.yMin) / (float)c.height;
        medidas.altura = (alta - bajo + 1) / PixelesPorUnidad;
        medidas.ancho = (der - izq + 1) / PixelesPorUnidad;
        return true;
    }

    private static bool PrepararHoja(string ruta, string clip, Medidas medidas)
    {
        TextureImporter importer = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (importer == null)
        {
            EditorUtility.DisplayDialog("Bestias", "No encontré la imagen " + ruta, "Ok");
            return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelesPorUnidad;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        Texture2D textura = CargarTextura(ruta, out Color32[] _);
        int ancho = textura.width;
        int alto = textura.height;
        Object.DestroyImmediate(textura);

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

        SpriteRect[] rects = new SpriteRect[Cuadros];
        for (int i = 0; i < Cuadros; i++)
        {
            RectInt c = Celda(i, ancho, alto);
            string nombre = $"{clip}_{i}";

            rects[i] = new SpriteRect
            {
                name = nombre,
                rect = new Rect(c.x, c.y, c.width, c.height),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(medidas.pivoteX, medidas.pivoteY), // Mismo punto de apoyo en todas las hojas de la bestia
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

    private static AnimationClip CrearClip(Datos b, Hoja hoja, string rutaHoja)
    {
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

        string rutaClip = $"{CarpetaSalida}/Animaciones/{b.nombre}_{hoja.clip}.anim";
        AssetDatabase.DeleteAsset(rutaClip);
        AssetDatabase.CreateAsset(clip, rutaClip);
        return clip;
    }

    private static AnimatorController CrearController(Datos b, Dictionary<string, AnimationClip> clips)
    {
        string ruta = $"{CarpetaSalida}/Animaciones/{b.nombre}.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ruta);

        controller.AddParameter("Moviendo", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VelocidadAnim", AnimatorControllerParameterType.Float);
        controller.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Morir", AnimatorControllerParameterType.Trigger);

        // Valor inicial de la velocidad de animación (sin esto el Animator arranca en 0 y todo se vería congelado)
        AnimatorControllerParameter[] parametros = controller.parameters;
        for (int i = 0; i < parametros.Length; i++)
        {
            if (parametros[i].name == "VelocidadAnim")
            {
                parametros[i].defaultFloat = 1f;
            }
        }
        controller.parameters = parametros;

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idle = sm.AddState("Idle");
        idle.motion = clips["Idle"];
        sm.defaultState = idle;

        AnimatorState correr = sm.AddState("Correr");
        correr.motion = clips["Correr"];
        correr.speedParameterActive = true;
        correr.speedParameter = "VelocidadAnim";

        AnimatorState ataque = sm.AddState("Ataque");
        ataque.motion = clips["Ataque"];

        AnimatorState muerte = sm.AddState("Muerte");
        muerte.motion = clips["Muerte"];

        // Idle <-> Correr
        AnimatorStateTransition aCorrer = idle.AddTransition(correr);
        aCorrer.hasExitTime = false;
        aCorrer.duration = 0f;
        aCorrer.AddCondition(AnimatorConditionMode.If, 0, "Moviendo");

        AnimatorStateTransition aIdle = correr.AddTransition(idle);
        aIdle.hasExitTime = false;
        aIdle.duration = 0f;
        aIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Moviendo");

        // Cualquier estado -> Ataque (vuelve a Idle al terminar)
        AnimatorStateTransition aAtaque = sm.AddAnyStateTransition(ataque);
        aAtaque.hasExitTime = false;
        aAtaque.duration = 0f;
        aAtaque.canTransitionToSelf = false;
        aAtaque.AddCondition(AnimatorConditionMode.If, 0, "Atacar");

        AnimatorStateTransition ataqueAIdle = ataque.AddTransition(idle);
        ataqueAIdle.hasExitTime = true;
        ataqueAIdle.exitTime = 1f;
        ataqueAIdle.duration = 0f;

        // Cualquier estado -> Muerte (se queda en el último cuadro)
        AnimatorStateTransition aMuerte = sm.AddAnyStateTransition(muerte);
        aMuerte.hasExitTime = false;
        aMuerte.duration = 0f;
        aMuerte.canTransitionToSelf = false;
        aMuerte.AddCondition(AnimatorConditionMode.If, 0, "Morir");

        return controller;
    }

    // ------------------------------------------------------------ Prefab

    private static GameObject CrearPrefab(Datos b, AnimatorController controller, AnimationClip idle, Medidas medidas)
    {
        ObjectReferenceKeyframe[] frames = AnimationUtility.GetObjectReferenceCurve(
            idle, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"));

        GameObject go = new GameObject(b.nombre);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0].value as Sprite : null;
        sr.sortingOrder = 4;

        Animator anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.mass = 5f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // El pivote está en los pies: el collider sube desde ahí (un poco más angosto que el dibujo, que tiene brazos largos)
        CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
        float anchoCuerpo = Mathf.Clamp(medidas.ancho * 0.55f, 0.3f, 0.7f);
        float altoCuerpo = medidas.altura * 0.95f;
        col.size = new Vector2(anchoCuerpo, altoCuerpo);
        col.offset = new Vector2(0f, altoCuerpo / 2f);
        col.direction = CapsuleDirection2D.Vertical;

        string[] materiales = AssetDatabase.FindAssets("Friccion t:PhysicsMaterial2D");
        if (materiales.Length > 0)
        {
            col.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(AssetDatabase.GUIDToAssetPath(materiales[0]));
        }

        Bestia script = go.AddComponent<Bestia>();
        SerializedObject so = new SerializedObject(script);
        so.FindProperty("vidaMaxima").floatValue = b.vida;
        so.FindProperty("velocidadPatrulla").floatValue = b.velocidadPatrulla;
        so.FindProperty("velocidadPersecucion").floatValue = b.velocidadPersecucion;
        so.FindProperty("danoAtaque").floatValue = b.dano;
        so.FindProperty("rangoAtaque").floatValue = b.rangoAtaque;
        so.FindProperty("cooldownAtaque").floatValue = b.cooldown;
        so.FindProperty("danoContacto").floatValue = b.contacto;
        so.FindProperty("spriteMiraIzquierda").boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{CarpetaSalida}/Prefabs/{b.nombre}.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ------------------------------------------------------------ Escena

    // Pone dos bestias sobre las plataformas más anchas de cada mapa que tenga "Pisos y plataformas"
    private static string Colocar(List<GameObject> prefabs)
    {
        GameObject anterior = GameObject.Find(NombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        Physics2D.SyncTransforms();

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Colocar bestias");

        List<Transform> mapas = Object.FindObjectsByType<Transform>()
            .Where(t => t.parent == null && t.name.StartsWith(PrefijoPisos))
            .OrderBy(t => t.name)
            .ToList();

        int colocadas = 0;
        int indiceTipo = 0;
        foreach (Transform mapa in mapas)
        {
            List<BoxCollider2D> plataformas = mapa.GetComponentsInChildren<BoxCollider2D>()
                .Where(c => !c.isTrigger)
                .OrderByDescending(c => c.bounds.size.x)
                .Take(2)
                .ToList();

            for (int i = 0; i < plataformas.Count; i++)
            {
                BoxCollider2D plataforma = plataformas[i];
                Bounds caja = plataforma.bounds;
                if (caja.size.x < 2.5f)
                    continue;

                // Una más hacia la izquierda y otra hacia la derecha para que no queden juntas
                float x = caja.center.x + (i == 0 ? -1f : 1f) * caja.size.x * 0.18f;
                Vector3 posicion = new Vector3(x, caja.max.y + 0.02f, 0f);

                GameObject prefab = prefabs[indiceTipo % prefabs.Count];
                indiceTipo++;

                GameObject instancia = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                Undo.RegisterCreatedObjectUndo(instancia, "Colocar bestia");
                instancia.transform.SetParent(grupo.transform);
                instancia.transform.position = posicion;

                // La patrulla no puede ser más larga que la plataforma
                Bestia script = instancia.GetComponent<Bestia>();
                SerializedObject so = new SerializedObject(script);
                so.FindProperty("distanciaPatrulla").floatValue = Mathf.Min(3f, caja.size.x * 0.3f);
                so.ApplyModifiedPropertiesWithoutUndo();

                colocadas++;
            }
        }

        Selection.activeGameObject = grupo;

        if (mapas.Count == 0)
        {
            return "No encontré mapas con 'Pisos y plataformas' en la escena, así que no coloqué ninguna: arrastra los prefabs a la escena.";
        }

        return $"Coloqué {colocadas} bestias en {mapas.Count} mapas (grupo '{NombreGrupo}'). Muévelas donde quieras.";
    }
}
