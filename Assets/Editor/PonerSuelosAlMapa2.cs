using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Coloca los suelos, rampas, escaleras, muros, ácido y fuego sobre el mapa "ruta de acero entre ruinas ardientes 2",
// y lo une con el mapa 1 para que se pueda recorrer de uno al otro.
public static class PonerSuelosAlMapa2
{
    private const string NombreMapa2 = "ruta de acero entre ruinas ardientes 2";
    private const string NombreMapaBase = "ruta de acero entre ruinas ardientes"; // También coincide con el mapa 1
    private const string GrupoSuelos = "Suelos del mapa 2";
    private const string GrupoPeligros = "Peligros del mapa 2";
    private const string GrupoSuelosMapa1 = "Suelos del mapa nuevo";

    // Tamaño de la imagen sobre la que se midieron las posiciones (se trabaja en fracciones)
    private const float RefAncho = 941f;
    private const float RefAlto = 1672f;

    private const float Grosor = 0.15f;
    private const float AnchoEscalera = 0.5f;
    private const float MargenArriba = 0.35f;
    private const float RecortePx = 6f;

    private struct Plataforma
    {
        public float x0, x1, y;
        public bool solida;

        public Plataforma(float x0, float x1, float y, bool solida = false)
        {
            this.x0 = x0;
            this.x1 = x1;
            this.y = y;
            this.solida = solida;
        }
    }

    private struct Rampa
    {
        public float xAbajo, yAbajo, xArriba, yArriba;

        public Rampa(float xAbajo, float yAbajo, float xArriba, float yArriba)
        {
            this.xAbajo = xAbajo;
            this.yAbajo = yAbajo;
            this.xArriba = xArriba;
            this.yArriba = yArriba;
        }
    }

    private struct EscaleraMano
    {
        public float x, yArriba, yAbajo;

        public EscaleraMano(float x, float yArriba, float yAbajo)
        {
            this.x = x;
            this.yArriba = yArriba;
            this.yAbajo = yAbajo;
        }
    }

    private struct Zona
    {
        public float x0, y0, x1, y1;

        public Zona(float x0, float y0, float x1, float y1)
        {
            this.x0 = x0;
            this.y0 = y0;
            this.x1 = x1;
            this.y1 = y1;
        }
    }

    // Coordenadas en píxeles de la imagen (941 x 1672): x0, x1 y la altura de la superficie donde se pisa
    private static readonly Plataforma[] Plataformas =
    {
        new Plataforma(0, 410, 36),        // Viga de arriba
        new Plataforma(0, 413, 208),       // Cubierta del tanque verde (continúa la del mapa 1)
        new Plataforma(406, 642, 286),
        new Plataforma(235, 497, 469),
        new Plataforma(177, 316, 571),
        new Plataforma(365, 516, 629),
        new Plataforma(548, 748, 520),
        new Plataforma(552, 723, 609),     // Losa con fuego
        new Plataforma(303, 664, 757),     // Plataforma con la caja
        new Plataforma(619, 877, 796),
        new Plataforma(880, 941, 746),     // Techo del edificio de la derecha
        new Plataforma(0, 58, 668),        // Techo del edificio de la izquierda
        new Plataforma(58, 187, 745),
        new Plataforma(0, 941, 905),       // Cubierta grande con las piscinas de ácido
        new Plataforma(548, 716, 868),
        new Plataforma(597, 735, 1100),
        new Plataforma(452, 540, 1165),
        new Plataforma(545, 640, 1188),
        new Plataforma(519, 645, 1256),
        new Plataforma(585, 806, 1339),    // Plataforma con fuego
        new Plataforma(290, 503, 1452),    // Plataforma con la caja sobre el pozo de ácido
        new Plataforma(0, 168, 1483, true),   // Suelo de la izquierda (sólido)
        new Plataforma(584, 941, 1483, true), // Suelo de la derecha (sólido)
    };

    // Escalones dibujados, hechos como rampas de un solo sentido
    private static readonly Rampa[] Rampas =
    {
        new Rampa(484, 284, 413, 210),
        new Rampa(245, 568, 318, 470),
        new Rampa(372, 628, 312, 572),
        new Rampa(487, 903, 548, 866),
        new Rampa(530, 1163, 597, 1100),
    };

    // Escaleras de mano: x del centro, plataforma de arriba y plataforma de abajo
    private static readonly EscaleraMano[] Escaleras =
    {
        new EscaleraMano(437, 286, 469),
        new EscaleraMano(485, 469, 629),
        new EscaleraMano(580, 757, 868),
        new EscaleraMano(702, 905, 1100),
        new EscaleraMano(580, 1188, 1256),
        new EscaleraMano(601, 1339, 1483),
    };

    // Piscinas de ácido (mata al tocarlas): izquierda, arriba, derecha, abajo
    private static readonly Zona[] Acidos =
    {
        new Zona(355, 899, 516, 935),
        new Zona(729, 903, 839, 938),
        new Zona(200, 1500, 560, 1570), // Pozo de abajo
    };

    // Llamas (quitan vida)
    private static readonly Zona[] Fuegos =
    {
        new Zona(606, 561, 664, 606),
        new Zona(690, 1273, 761, 1318),
    };

    [MenuItem("Herramientas/Poner Suelos al Mapa 2")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Mapa 2", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        // Se buscan los dos mapas: el 2 (el nuevo) y el 1 (para unir la cámara)
        SpriteRenderer mapa2 = null;
        List<SpriteRenderer> todosLosMapas = new List<SpriteRenderer>();

        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            if (sr.sprite == null)
                continue;

            string nombreSprite = sr.sprite.name;
            string nombreObjeto = sr.gameObject.name;

            bool esMapa = nombreSprite.StartsWith(NombreMapaBase, StringComparison.OrdinalIgnoreCase)
                || nombreObjeto.StartsWith(NombreMapaBase, StringComparison.OrdinalIgnoreCase);
            if (!esMapa)
                continue;

            todosLosMapas.Add(sr);

            bool es2 = nombreSprite.StartsWith(NombreMapa2, StringComparison.OrdinalIgnoreCase)
                || nombreObjeto.StartsWith(NombreMapa2, StringComparison.OrdinalIgnoreCase);
            if (es2)
            {
                mapa2 = sr;
            }
        }

        if (mapa2 == null)
        {
            EditorUtility.DisplayDialog("Mapa 2", "No encontré en la escena el mapa '" + NombreMapa2 + "'.", "Ok");
            return;
        }

        // Rectángulo del mapa 2 en el mundo
        Transform t = mapa2.transform;
        Vector2 tamano = new Vector2(
            mapa2.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            mapa2.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(mapa2.sprite.bounds.center);

        float izquierda = centro.x - tamano.x / 2f;
        float derecha = centro.x + tamano.x / 2f;
        float arriba = centro.y + tamano.y / 2f;
        float abajo = centro.y - tamano.y / 2f;
        float ux = tamano.x / RefAncho;
        float uy = tamano.y / RefAlto;

        // Se borra lo creado en una ejecución anterior para poder repetir la herramienta
        BorrarGrupo(GrupoSuelos);
        BorrarGrupo(GrupoPeligros);

        int desactivados = DesactivarCollidersViejos(izquierda, derecha, abajo, arriba);

        // --- Suelos ---
        GameObject grupo = new GameObject(GrupoSuelos);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner suelos del mapa 2");

        foreach (Plataforma p in Plataformas)
        {
            float ancho = (p.x1 - p.x0) * ux;
            float yTop = arriba - p.y * uy;
            float centroX = izquierda + (p.x0 + p.x1) / 2f * ux;

            if (p.solida)
            {
                float alto = yTop - abajo;
                CrearCaja(grupo.transform, "Suelo sólido", new Vector2(centroX, yTop - alto / 2f), new Vector2(ancho, alto), 0f, false);
            }
            else
            {
                CrearCaja(grupo.transform, "Plataforma", new Vector2(centroX, yTop - Grosor / 2f), new Vector2(ancho, Grosor), 0f, true);
            }
        }

        foreach (Rampa r in Rampas)
        {
            Vector2 a = new Vector2(izquierda + r.xAbajo * ux, arriba - r.yAbajo * uy);
            Vector2 b = new Vector2(izquierda + r.xArriba * ux, arriba - r.yArriba * uy);

            // Siempre de izquierda a derecha para que la normal apunte hacia arriba
            if (b.x < a.x)
            {
                Vector2 temporal = a;
                a = b;
                b = temporal;
            }

            Vector2 medio = (a + b) / 2f;
            float longitud = Vector2.Distance(a, b);
            float angulo = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

            Vector2 normal = new Vector2(-Mathf.Sin(angulo * Mathf.Deg2Rad), Mathf.Cos(angulo * Mathf.Deg2Rad));
            CrearCaja(grupo.transform, "Escalones", medio - normal * (Grosor / 2f), new Vector2(longitud, Grosor), angulo, true);
        }

        foreach (EscaleraMano e in Escaleras)
        {
            float yArriba = arriba - e.yArriba * uy + MargenArriba;
            float yAbajo = arriba - e.yAbajo * uy - 0.1f;

            GameObject go = new GameObject("Escalera");
            go.transform.SetParent(grupo.transform);
            go.transform.position = new Vector3(izquierda + e.x * ux, (yArriba + yAbajo) / 2f, 0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(AnchoEscalera, yArriba - yAbajo);

            go.AddComponent<Escalera>();
        }

        // Muro de la derecha y techo (no hay muro a la izquierda: ahí se une con el mapa 1)
        float alturaMuro = tamano.y + 6f;
        CrearCaja(grupo.transform, "Muro derecho", new Vector2(derecha + 0.25f, centro.y), new Vector2(0.5f, alturaMuro), 0f, false);
        CrearCaja(grupo.transform, "Techo", new Vector2(centro.x, arriba + 0.25f), new Vector2(tamano.x + 1f, 0.5f), 0f, false);

        // --- Peligros ---
        GameObject peligros = new GameObject(GrupoPeligros);
        Undo.RegisterCreatedObjectUndo(peligros, "Poner peligros del mapa 2");

        foreach (Zona z in Acidos)
        {
            CrearPeligro(peligros.transform, "Ácido", Peligro.Tipo.Acido, z, izquierda, arriba, ux, uy);
        }
        foreach (Zona z in Fuegos)
        {
            CrearPeligro(peligros.transform, "Fuego", Peligro.Tipo.Fuego, z, izquierda, arriba, ux, uy);
        }

        // --- Unión con el mapa 1: se quita su muro de la derecha ---
        string resumenMuro = QuitarMuroDelMapa1();

        // --- Cámara: sigue al conjunto de los mapas ---
        string resumenCamara = AjustarCamara(todosLosMapas);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log(
            $"Mapa 2 ({tamano.x:F2} x {tamano.y:F2} unidades): {Plataformas.Length} plataformas, {Rampas.Length} rampas, " +
            $"{Escaleras.Length} escaleras de mano, {Acidos.Length} zonas de ácido y {Fuegos.Length} de fuego. " +
            $"Colliders viejos desactivados: {desactivados}. {resumenMuro} {resumenCamara} Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Piezas

    private static void BorrarGrupo(string nombre)
    {
        GameObject anterior = GameObject.Find(nombre);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }
    }

    private static void CrearCaja(Transform padre, string nombre, Vector2 centro, Vector2 tamano, float angulo, bool unaVia)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(centro.x, centro.y, 0f);
        go.transform.rotation = Quaternion.Euler(0f, 0f, angulo);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = tamano;

        if (unaVia)
        {
            col.usedByEffector = true;

            PlatformEffector2D efecto = go.AddComponent<PlatformEffector2D>();
            efecto.useOneWay = true;
            efecto.useOneWayGrouping = false;
            efecto.useSideFriction = false;
            efecto.useSideBounce = false;
            efecto.surfaceArc = 170f;
        }
    }

    private static void CrearPeligro(Transform padre, string nombre, Peligro.Tipo tipo, Zona z,
        float izquierda, float arriba, float ux, float uy)
    {
        float x0 = z.x0 + RecortePx;
        float x1 = z.x1 - RecortePx;

        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(
            izquierda + (x0 + x1) / 2f * ux,
            arriba - (z.y0 + z.y1) / 2f * uy,
            0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2((x1 - x0) * ux, (z.y1 - z.y0) * uy);

        Peligro peligro = go.AddComponent<Peligro>();
        SerializedObject so = new SerializedObject(peligro);
        so.FindProperty("tipo").enumValueIndex = (int)tipo;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static int DesactivarCollidersViejos(float izquierda, float derecha, float abajo, float arriba)
    {
        int total = 0;
        List<string> nombres = new List<string>();

        foreach (BoxCollider2D col in Object.FindObjectsByType<BoxCollider2D>())
        {
            if (col.isTrigger || !col.enabled)
                continue;

            string nombre = col.gameObject.name;
            bool esSueloViejo = nombre.StartsWith("suelo", StringComparison.Ordinal) || nombre.StartsWith("pared", StringComparison.Ordinal)
                || nombre.StartsWith("techo", StringComparison.Ordinal) || nombre.StartsWith("ColliderSuelo", StringComparison.Ordinal);
            if (!esSueloViejo)
                continue;

            Vector2 c = col.transform.TransformPoint(col.offset);
            if (c.x < izquierda - 1f || c.x > derecha + 1f || c.y < abajo - 2f || c.y > arriba + 2f)
                continue;

            Undo.RecordObject(col, "Desactivar collider viejo");
            col.enabled = false;
            total++;
            nombres.Add(nombre);
        }

        if (total > 0)
        {
            Debug.Log("Colliders viejos desactivados en el mapa 2 (se pueden volver a activar marcando la casilla del Box Collider 2D): " + string.Join(", ", nombres));
        }

        return total;
    }

    private static string QuitarMuroDelMapa1()
    {
        GameObject muro = GameObject.Find(GrupoSuelosMapa1 + "/Muro derecho");
        if (muro == null)
            return "El mapa 1 no tenía muro a la derecha (o ya estaba quitado).";

        Undo.DestroyObjectImmediate(muro);
        return "Quité el muro de la derecha del mapa 1 para poder pasar al mapa 2.";
    }

    private static string AjustarCamara(List<SpriteRenderer> mapas)
    {
        Camarafollow seguimiento = Object.FindAnyObjectByType<Camarafollow>();
        if (seguimiento == null)
            return "No encontré la cámara con Camarafollow.";

        SerializedObject so = new SerializedObject(seguimiento);
        SerializedProperty lista = so.FindProperty("fondosMapa");
        lista.arraySize = mapas.Count;
        for (int i = 0; i < mapas.Count; i++)
        {
            lista.GetArrayElementAtIndex(i).objectReferenceValue = mapas[i];
        }

        // El mapa único anterior queda dentro de la lista
        so.FindProperty("fondoMapa").objectReferenceValue = null;
        so.ApplyModifiedProperties();

        return $"Cámara: ahora sigue el conjunto de {mapas.Count} mapas.";
    }
}
