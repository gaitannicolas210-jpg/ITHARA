using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Coloca los suelos (plataformas), rampas, escaleras de mano y muros sobre el mapa nuevo,
// según el tamaño y la posición que tenga en la escena, y ajusta la cámara para que no se vea nada de afuera.
public static class PonerSuelosAlMapa
{
    private const string NombreImagen = "Ruta de acero entre ruinas ardientes";
    private const string NombreGrupo = "Suelos del mapa nuevo";

    // Tamaño de la imagen sobre la que se midieron las posiciones (si la reemplazas por una versión reescalada
    // con las mismas proporciones, todo sigue coincidiendo porque se calcula en fracciones)
    private const float RefAncho = 1004f;
    private const float RefAlto = 1566f;

    private const float Grosor = 0.15f;       // Alto de cada plataforma, en unidades del mundo
    private const float AnchoEscalera = 0.5f; // Ancho de la zona de escalera
    private const float MargenArriba = 0.35f; // La zona de escalera sobresale por arriba para poder subirse a la plataforma

    // Punto de inicio del personaje: sobre el techo del edificio caído de la izquierda (donde empezaba en el mapa original)
    private const float InicioX = 70f;
    private const float InicioY = 1295f;

    // Posición de la compuerta tóxica (salida al siguiente nivel)
    private const float CompuertaX = 803f;
    private const float CompuertaY = 178f;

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

    private struct Escalerita
    {
        public float x, yArriba, yAbajo;

        public Escalerita(float x, float yArriba, float yAbajo)
        {
            this.x = x;
            this.yArriba = yArriba;
            this.yAbajo = yAbajo;
        }
    }

    // Coordenadas en píxeles de la imagen de referencia (1004 x 1566): x0, x1 y la altura de la superficie donde se pisa
    private static readonly Plataforma[] Plataformas =
    {
        new Plataforma(0, 130, 1295),     // Techo del edificio caído de la izquierda: ahí empieza el personaje
        new Plataforma(613, 1004, 197),   // Cubierta de la compuerta tóxica (salida)
        new Plataforma(455, 613, 206),
        new Plataforma(427, 690, 313),
        new Plataforma(477, 907, 406),
        new Plataforma(407, 777, 524),
        new Plataforma(525, 600, 622),
        new Plataforma(593, 830, 655),    // Plataforma con fuego (arriba)
        new Plataforma(403, 607, 768),
        new Plataforma(0, 1004, 852),     // Cubierta grande con las piscinas
        new Plataforma(627, 827, 1047),
        new Plataforma(550, 745, 1110),
        new Plataforma(560, 743, 1247),   // Plataforma con fuego (abajo)
        new Plataforma(737, 843, 1309),
        new Plataforma(765, 840, 1346),
        new Plataforma(730, 838, 1389),
        new Plataforma(390, 543, 1366),   // Plataforma con la caja
        new Plataforma(545, 600, 1368),
        new Plataforma(838, 1004, 1389, true), // Borde de piedra de la derecha (sólido)
        new Plataforma(0, 838, 1452, true),    // Suelo del fondo (sólido)
    };

    // Escalones dibujados: se hacen como rampas de un solo sentido
    private static readonly Rampa[] Rampas =
    {
        new Rampa(600, 623, 713, 521),
        new Rampa(550, 1108, 627, 1048),
    };

    // Escaleras de mano: x del centro, y de la plataforma de arriba y y de la plataforma de abajo
    private static readonly Escalerita[] Escaleras =
    {
        new Escalerita(630, 197, 313),
        new Escalerita(525, 406, 524),
        new Escalerita(540, 622, 768),
        new Escalerita(807, 852, 1047),
        new Escalerita(731, 1110, 1247),
        new Escalerita(578, 1247, 1368),
    };

    [MenuItem("Herramientas/Poner Suelos y Cámara al Mapa")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Suelos del mapa", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        SpriteRenderer mapa = BuscarMapa();
        if (mapa == null)
        {
            EditorUtility.DisplayDialog("Suelos del mapa", "No encontré en la escena el mapa nuevo ('" + NombreImagen + "').", "Ok");
            return;
        }

        // Rectángulo del mapa en el mundo
        Transform t = mapa.transform;
        Vector2 tamano = new Vector2(
            mapa.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            mapa.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(mapa.sprite.bounds.center);

        float izquierda = centro.x - tamano.x / 2f;
        float derecha = centro.x + tamano.x / 2f;
        float arriba = centro.y + tamano.y / 2f;
        float abajo = centro.y - tamano.y / 2f;

        // Se borra lo creado en una ejecución anterior para poder repetir la herramienta
        GameObject anterior = GameObject.Find(NombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        // Los suelos y paredes del mapa viejo ya no coinciden con el dibujo: se desactivan (solo los colliders)
        int desactivados = DesactivarCollidersViejos(izquierda, derecha, abajo, arriba);

        GameObject grupo = new GameObject(NombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner suelos del mapa");

        float ux = tamano.x / RefAncho;
        float uy = tamano.y / RefAlto;

        // --- Plataformas ---
        foreach (Plataforma p in Plataformas)
        {
            float ancho = (p.x1 - p.x0) * ux;
            float yTop = arriba - p.y * uy;
            float centroX = izquierda + (p.x0 + p.x1) / 2f * ux;

            if (p.solida)
            {
                // Bloque sólido desde la superficie hasta el borde de abajo del mapa
                float alto = yTop - abajo;
                CrearCaja(grupo.transform, "Suelo sólido", new Vector2(centroX, yTop - alto / 2f), new Vector2(ancho, alto), 0f, false);
            }
            else
            {
                CrearCaja(grupo.transform, "Plataforma", new Vector2(centroX, yTop - Grosor / 2f), new Vector2(ancho, Grosor), 0f, true);
            }
        }

        // --- Rampas (escalones) ---
        foreach (Rampa r in Rampas)
        {
            Vector2 a = new Vector2(izquierda + r.xAbajo * ux, arriba - r.yAbajo * uy);
            Vector2 b = new Vector2(izquierda + r.xArriba * ux, arriba - r.yArriba * uy);
            Vector2 medio = (a + b) / 2f;
            float longitud = Vector2.Distance(a, b);
            float angulo = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

            // Se baja un poco el centro para que la superficie quede sobre la línea de los escalones
            Vector2 normal = new Vector2(-Mathf.Sin(angulo * Mathf.Deg2Rad), Mathf.Cos(angulo * Mathf.Deg2Rad));
            CrearCaja(grupo.transform, "Escalones", medio - normal * (Grosor / 2f), new Vector2(longitud, Grosor), angulo, true);
        }

        // --- Escaleras de mano ---
        foreach (Escalerita e in Escaleras)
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

        // --- Muros de los lados y techo ---
        float alturaMuro = tamano.y + 6f;
        CrearCaja(grupo.transform, "Muro izquierdo", new Vector2(izquierda - 0.25f, centro.y), new Vector2(0.5f, alturaMuro), 0f, false);
        CrearCaja(grupo.transform, "Muro derecho", new Vector2(derecha + 0.25f, centro.y), new Vector2(0.5f, alturaMuro), 0f, false);
        CrearCaja(grupo.transform, "Techo", new Vector2(centro.x, arriba + 0.25f), new Vector2(tamano.x + 1f, 0.5f), 0f, false);

        // --- Cámara ---
        string resumenCamara = AjustarCamara(mapa);

        // --- Teleport de salida: a la compuerta ---
        string resumenTeleport = MoverTeleport(
            izquierda + CompuertaX * ux,
            arriba - CompuertaY * uy);

        // --- Jugador con escalada, colocado en el punto de inicio ---
        string resumenJugador = AsegurarEscalada() + " " + ColocarJugador(
            izquierda + InicioX * ux,
            arriba - InicioY * uy + 0.6f);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = grupo;

        Debug.Log(
            $"Suelos colocados sobre el mapa ({tamano.x:F2} x {tamano.y:F2} unidades): {Plataformas.Length} plataformas, " +
            $"{Rampas.Length} rampas de escalones, {Escaleras.Length} escaleras de mano, muros y techo. " +
            $"Colliders viejos desactivados: {desactivados}. {resumenCamara} {resumenTeleport} {resumenJugador} Guarda la escena con Ctrl+S.");
    }

    // ------------------------------------------------------------ Piezas

    private static SpriteRenderer BuscarMapa()
    {
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>())
        {
            bool porSprite = sr.sprite != null && sr.sprite.name.StartsWith(NombreImagen);
            bool porNombre = sr.sprite != null && sr.gameObject.name.StartsWith("Ruta de acero");
            if (porSprite || porNombre)
                return sr;
        }
        return null;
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

    private static int DesactivarCollidersViejos(float izquierda, float derecha, float abajo, float arriba)
    {
        int total = 0;
        List<string> nombres = new List<string>();

        foreach (BoxCollider2D col in Object.FindObjectsByType<BoxCollider2D>())
        {
            if (col.isTrigger || !col.enabled)
                continue;

            string nombre = col.gameObject.name;
            bool esSueloViejo = nombre.StartsWith("suelo") || nombre.StartsWith("pared")
                || nombre.StartsWith("techo") || nombre.StartsWith("ColliderSuelo");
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
            Debug.Log("Colliders viejos desactivados (se pueden volver a activar marcando la casilla del Box Collider 2D): " + string.Join(", ", nombres));
        }

        return total;
    }

    private static string AjustarCamara(SpriteRenderer mapa)
    {
        Camarafollow seguimiento = Object.FindAnyObjectByType<Camarafollow>();
        if (seguimiento == null)
            return "No encontré la cámara con Camarafollow.";

        SerializedObject so = new SerializedObject(seguimiento);
        so.FindProperty("fondoMapa").objectReferenceValue = mapa;
        so.ApplyModifiedProperties();

        return "Cámara: queda dentro del mapa (se acerca sola si el mapa es más pequeño que la vista).";
    }

    private static string MoverTeleport(float x, float y)
    {
        foreach (Teleport tp in Object.FindObjectsByType<Teleport>())
        {
            // El que lleva hacia adelante (al nivel tóxico); el otro es el que te devuelve al inicio al caer
            if (tp.Destino != null && tp.Destino.position.x > tp.transform.position.x + 1f)
            {
                Undo.RecordObject(tp.transform, "Mover teleport");
                tp.transform.position = new Vector3(x, y, tp.transform.position.z);
                return $"Teleport '{tp.name}' movido a la compuerta.";
            }
        }

        return "No encontré el teleport de salida.";
    }

    private static string ColocarJugador(float x, float y)
    {
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador == null)
            return "";

        Undo.RecordObject(jugador.transform, "Colocar jugador");
        jugador.transform.position = new Vector3(x, y, jugador.transform.position.z);
        return "Jugador colocado en el punto de inicio.";
    }

    private static string AsegurarEscalada()
    {
        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador == null)
            return "No encontré al jugador.";

        if (jugador.GetComponent<Escalada>() == null)
        {
            Undo.AddComponent<Escalada>(jugador.gameObject);
            EditorUtility.SetDirty(jugador.gameObject);
            return "Agregué la escalada al jugador.";
        }

        return "";
    }
}
