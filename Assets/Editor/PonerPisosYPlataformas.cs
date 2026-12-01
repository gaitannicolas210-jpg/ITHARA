using System;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Pone pisos y plataformas (Box Collider 2D + Platform Effector 2D de una vía) a los mapas de la cripta, el puerto,
// las ruinas y el mar del ojo carmesí. Busca los mapas en la escena por el nombre de su imagen,
// así que no hace falta seleccionar nada. Se puede repetir: reemplaza lo que había puesto antes.
public static class PonerPisosYPlataformas
{
    private const float Grosor = 0.15f;         // Mismo grosor que las demás plataformas del proyecto
    private const float ArcoSuperficie = 170f;  // Mismo arco que el Platform Effector 2D de las demás plataformas

    // Una plataforma medida sobre la imagen: x0 y x1 de izquierda a derecha, y de arriba hacia abajo
    // (todo en fracciones de 0 a 1 del tamaño de la imagen, así que sirve con cualquier escala en la escena)
    private struct P
    {
        public float x0, x1, y;

        public P(float x0, float x1, float y)
        {
            this.x0 = x0;
            this.x1 = x1;
            this.y = y;
        }
    }

    private class Mapa
    {
        public string sprite;   // Nombre de la imagen (sin el "_0" que Unity le agrega)
        public P[] plataformas; // La primera o las más largas son los pisos del suelo

        public Mapa(string sprite, params P[] plataformas)
        {
            this.sprite = sprite;
            this.plataformas = plataformas;
        }
    }

    private static readonly Mapa[] Mapas =
    {
        // ---------------- Cripta
        new Mapa("Prologo-3",
            new P(0.085f, 0.915f, 0.835f),   // Piso de la sala
            new P(0.000f, 0.085f, 0.775f),   // Bloque de piedra izquierdo
            new P(0.915f, 1.000f, 0.775f)),  // Bloque de piedra derecho

        new Mapa("prologo-3-2",
            new P(0.100f, 0.930f, 0.815f),   // Piso de la sala
            new P(0.000f, 0.100f, 0.755f),   // Bloque izquierdo
            new P(0.930f, 1.000f, 0.760f),   // Bloque derecho
            new P(0.540f, 0.720f, 0.710f)),  // Escalones del altar

        // ---------------- Puerto
        new Mapa("Puerto industrial bajo un cielo tormentoso",
            new P(0.170f, 0.500f, 0.765f),   // Muelle principal
            new P(0.745f, 1.000f, 0.860f),   // Rompeolas de la derecha
            new P(0.870f, 1.000f, 0.665f),   // Muelle del barco
            new P(0.030f, 0.095f, 0.625f),
            new P(0.110f, 0.195f, 0.625f),   // Techo de la casa
            new P(0.065f, 0.125f, 0.455f),
            new P(0.105f, 0.185f, 0.435f),
            new P(0.175f, 0.265f, 0.515f),
            new P(0.235f, 0.405f, 0.475f),
            new P(0.250f, 0.330f, 0.655f),
            new P(0.385f, 0.450f, 0.310f),
            new P(0.455f, 0.545f, 0.405f),
            new P(0.510f, 0.600f, 0.305f),
            new P(0.565f, 0.635f, 0.495f),
            new P(0.505f, 0.580f, 0.655f),
            new P(0.690f, 0.750f, 0.395f),
            new P(0.665f, 0.745f, 0.485f),
            new P(0.760f, 0.920f, 0.595f),
            new P(0.915f, 0.985f, 0.255f)),

        new Mapa("Continuación del puerto industrial en píxeles",
            new P(0.270f, 0.600f, 0.735f),   // Muelle
            new P(0.600f, 0.850f, 0.755f),   // Muro de piedra
            new P(0.000f, 0.325f, 0.865f),   // Rompeolas de la izquierda
            new P(0.090f, 0.270f, 0.655f),   // Cubierta del barco
            new P(0.000f, 0.090f, 0.595f),
            new P(0.115f, 0.200f, 0.460f),
            new P(0.060f, 0.150f, 0.465f),
            new P(0.085f, 0.140f, 0.255f),
            new P(0.230f, 0.300f, 0.455f),
            new P(0.300f, 0.475f, 0.515f),   // Techo del almacén
            new P(0.410f, 0.640f, 0.395f),
            new P(0.655f, 0.700f, 0.375f),
            new P(0.640f, 0.855f, 0.565f),   // Plataforma grande de la derecha
            new P(0.910f, 0.995f, 0.465f),
            new P(0.875f, 0.960f, 0.625f)),  // Rocas

        // ---------------- Ruinas
        new Mapa("Fortaleza en ruinas bajo la tormenta",
            new P(0.295f, 1.000f, 0.885f),   // Plaza de piedra
            new P(0.000f, 0.095f, 0.900f),
            new P(0.110f, 0.160f, 0.855f),   // Piedras flotantes
            new P(0.170f, 0.225f, 0.895f),
            new P(0.250f, 0.290f, 0.805f),
            new P(0.280f, 0.325f, 0.880f),
            new P(0.260f, 0.335f, 0.610f),   // Roca de la estatua
            new P(0.040f, 0.135f, 0.115f),
            new P(0.160f, 0.245f, 0.215f),
            new P(0.175f, 0.245f, 0.430f),
            new P(0.190f, 0.250f, 0.585f),
            new P(0.065f, 0.130f, 0.545f),
            new P(0.340f, 0.410f, 0.070f),
            new P(0.310f, 0.345f, 0.255f),
            new P(0.370f, 0.465f, 0.645f),   // Terraza de la torre
            new P(0.470f, 0.550f, 0.535f),   // Puente junto al arco
            new P(0.500f, 0.545f, 0.255f),
            new P(0.485f, 0.550f, 0.465f),
            new P(0.575f, 0.640f, 0.625f),
            new P(0.510f, 0.620f, 0.720f),
            new P(0.640f, 0.720f, 0.260f),
            new P(0.675f, 0.730f, 0.385f),
            new P(0.760f, 0.930f, 0.545f),   // Pasarela de madera
            new P(0.885f, 0.930f, 0.310f),
            new P(0.915f, 0.995f, 0.660f)),

        new Mapa("fondo1Ampliado",
            new P(0.310f, 0.780f, 0.785f),   // Plataforma de piedra del centro
            new P(0.000f, 0.095f, 0.775f),
            new P(0.820f, 0.945f, 0.865f),
            new P(0.935f, 1.000f, 0.725f),
            new P(0.835f, 0.890f, 0.665f),   // Piedras flotantes
            new P(0.195f, 0.235f, 0.775f),
            new P(0.235f, 0.285f, 0.820f),
            new P(0.295f, 0.330f, 0.735f),
            new P(0.030f, 0.085f, 0.180f),
            new P(0.145f, 0.195f, 0.280f),
            new P(0.230f, 0.285f, 0.435f),
            new P(0.240f, 0.285f, 0.560f),
            new P(0.345f, 0.390f, 0.265f),
            new P(0.370f, 0.440f, 0.570f),   // Descanso de la escalera
            new P(0.550f, 0.650f, 0.375f),
            new P(0.510f, 0.550f, 0.625f),
            new P(0.715f, 0.765f, 0.405f),
            new P(0.750f, 0.860f, 0.515f),
            new P(0.870f, 1.000f, 0.385f)),

        // ---------------- Mar con el ojo carmesí
        new Mapa("Ruinas bajo el ojo carmesí",
            new P(0.000f, 0.130f, 0.800f),   // Muro de piedra de la izquierda
            new P(0.655f, 0.830f, 0.800f),   // Muelle de piedra
            new P(0.895f, 1.000f, 0.800f),
            new P(0.215f, 0.320f, 0.745f),   // Muelles de madera
            new P(0.300f, 0.385f, 0.795f),
            new P(0.410f, 0.475f, 0.775f),
            new P(0.000f, 0.095f, 0.705f),
            new P(0.010f, 0.130f, 0.520f),   // Acantilado
            new P(0.080f, 0.150f, 0.260f),   // Faro
            new P(0.185f, 0.245f, 0.385f),
            new P(0.205f, 0.270f, 0.090f),
            new P(0.235f, 0.300f, 0.550f),
            new P(0.305f, 0.375f, 0.625f),
            new P(0.355f, 0.405f, 0.390f),
            new P(0.425f, 0.505f, 0.525f),
            new P(0.495f, 0.590f, 0.600f),
            new P(0.585f, 0.655f, 0.325f),
            new P(0.615f, 0.695f, 0.495f),
            new P(0.725f, 0.775f, 0.495f),
            new P(0.755f, 0.830f, 0.595f),   // Pórtico del templo
            new P(0.790f, 0.845f, 0.335f),
            new P(0.835f, 0.900f, 0.455f),
            new P(0.875f, 0.935f, 0.315f)),

        new Mapa("fondo5 ampliado5",
            new P(0.000f, 0.310f, 0.695f),   // Muelle de piedra
            new P(0.785f, 0.905f, 0.640f),   // Muelle de madera
            new P(0.140f, 0.235f, 0.445f),
            new P(0.160f, 0.310f, 0.235f),
            new P(0.300f, 0.360f, 0.275f),   // Islas flotantes
            new P(0.395f, 0.430f, 0.385f),
            new P(0.510f, 0.575f, 0.385f),
            new P(0.440f, 0.485f, 0.600f),
            new P(0.880f, 0.955f, 0.215f),
            new P(0.915f, 0.985f, 0.410f),
            new P(0.590f, 0.660f, 0.215f),   // Castillo
            new P(0.735f, 0.800f, 0.205f),
            new P(0.650f, 0.745f, 0.395f),
            new P(0.600f, 0.640f, 0.540f),
            new P(0.765f, 0.800f, 0.545f)),
    };

    [MenuItem("Herramientas/Poner Pisos y Plataformas (Mapas Nuevos)")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Pisos y plataformas", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        SpriteRenderer[] renderers = Object.FindObjectsByType<SpriteRenderer>();
        string resumen = "";
        int mapasListos = 0;
        int plataformasTotal = 0;

        foreach (Mapa mapa in Mapas)
        {
            int encontrados = 0;

            foreach (SpriteRenderer sr in renderers)
            {
                if (sr.sprite == null || !NombresIguales(sr.sprite.name, mapa.sprite))
                    continue;

                encontrados++;
                PonerEnMapa(sr, mapa);
                plataformasTotal += mapa.plataformas.Length;
            }

            if (encontrados > 0)
            {
                mapasListos++;
                resumen += $"\n  - {mapa.sprite}: {mapa.plataformas.Length} plataformas" + (encontrados > 1 ? $" (x{encontrados} copias del mapa)" : "");
            }
            else
            {
                resumen += $"\n  - {mapa.sprite}: no está en la escena (se omitió)";
            }
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log($"Pisos y plataformas puestos en {mapasListos} mapas ({plataformasTotal} en total):{resumen}\nGuarda la escena con Ctrl+S.");
    }

    // Unity le agrega "_0" al nombre del sprite cortado: se compara sin ese final y sin distinguir mayúsculas
    private static bool NombresIguales(string nombreSprite, string nombreMapa)
    {
        string baseSprite = Regex.Replace(nombreSprite, @"_\d+$", "");
        return string.Equals(baseSprite, nombreMapa, StringComparison.OrdinalIgnoreCase);
    }

    private static void PonerEnMapa(SpriteRenderer sr, Mapa mapa)
    {
        // Rectángulo del mapa en el mundo (tiene en cuenta la escala del objeto)
        Transform t = sr.transform;
        Vector2 tamano = new Vector2(
            sr.sprite.bounds.size.x * Mathf.Abs(t.lossyScale.x),
            sr.sprite.bounds.size.y * Mathf.Abs(t.lossyScale.y));
        Vector3 centro = t.TransformPoint(sr.sprite.bounds.center);

        float izquierda = centro.x - tamano.x / 2f;
        float arriba = centro.y + tamano.y / 2f;

        // Se borra lo puesto antes en este mismo mapa para poder repetir la herramienta
        string nombreGrupo = "Pisos y plataformas - " + sr.gameObject.name;
        GameObject anterior = GameObject.Find(nombreGrupo);
        if (anterior != null)
        {
            Undo.DestroyObjectImmediate(anterior);
        }

        GameObject grupo = new GameObject(nombreGrupo);
        Undo.RegisterCreatedObjectUndo(grupo, "Poner pisos y plataformas");

        int numero = 1;
        foreach (P p in mapa.plataformas)
        {
            float ancho = (p.x1 - p.x0) * tamano.x;
            float centroX = izquierda + (p.x0 + p.x1) / 2f * tamano.x;
            float ySuperficie = arriba - p.y * tamano.y;

            CrearPlataforma(grupo.transform, "Plataforma " + numero, new Vector2(centroX, ySuperficie - Grosor / 2f), ancho);
            numero++;
        }
    }

    private static void CrearPlataforma(Transform padre, string nombre, Vector2 centro, float ancho)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre);
        go.transform.position = new Vector3(centro.x, centro.y, 0f);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(ancho, Grosor);
        col.usedByEffector = true;

        PlatformEffector2D efecto = go.AddComponent<PlatformEffector2D>();
        efecto.useColliderMask = true;
        efecto.colliderMask = ~0;              // Everything
        efecto.rotationalOffset = 0f;
        efecto.useOneWay = true;
        efecto.useOneWayGrouping = false;
        efecto.surfaceArc = ArcoSuperficie;
        efecto.useSideFriction = false;
        efecto.useSideBounce = false;
    }
}
