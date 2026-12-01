using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Hace que el juego empiece en el mapa de París (la calle con los árboles, imagen "Prologo-1"):
// pone al jugador y a la cámara sobre el piso, al principio del mapa, y le avisa a la cámara de todos los mapas del juego
// para que los límites funcionen en cada nivel (la cámara solo conocía los dos primeros mapas).
public static class EmpezarEnParis
{
    private const string NombreMapa = "Prologo-1"; // El objeto se llama "Prologo-1_0"
    private const float FraccionX = 0.10f;          // Qué tan adentro del mapa empieza el jugador (0 = borde izquierdo)
    private const float AnchoMinimoMapa = 10f;      // Los sprites más pequeños (armas, props) no se toman por mapas

    [MenuItem("Herramientas/Empezar el Juego en París")]
    public static void Poner()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Empezar en París", "Sal del modo Play antes de usar esta herramienta.", "Ok");
            return;
        }

        VidaPersonaje jugador = Object.FindAnyObjectByType<VidaPersonaje>();
        if (jugador == null)
        {
            EditorUtility.DisplayDialog("Empezar en París", "No encontré al jugador (MichaelPotter) en la escena abierta. Abre SampleScene.", "Ok");
            return;
        }

        List<SpriteRenderer> mapas = BuscarMapas();
        SpriteRenderer paris = mapas.FirstOrDefault(sr => NombreBase(sr.gameObject.name) == NombreMapa);
        if (paris == null)
        {
            EditorUtility.DisplayDialog("Empezar en París", "No encontré el mapa '" + NombreMapa + "_0' en la escena.", "Ok");
            return;
        }

        Bounds mapa = paris.bounds;
        float x = mapa.min.x + mapa.size.x * FraccionX;

        // Piso bajo ese punto: se baja desde arriba del mapa hasta el primer collider sólido
        Physics2D.SyncTransforms();
        float ySuelo = mapa.max.y - 0.885f * mapa.size.y; // Si no hay piso se usa la altura de la acera
        string origenSuelo = "estimado";

        RaycastHit2D[] impactos = Physics2D.RaycastAll(new Vector2(x, mapa.max.y), Vector2.down, mapa.size.y + 2f);
        foreach (RaycastHit2D impacto in impactos.OrderBy(i => i.distance))
        {
            if (impacto.collider == null || impacto.collider.isTrigger || impacto.collider.transform.IsChildOf(jugador.transform))
                continue;

            ySuelo = impacto.point.y;
            origenSuelo = "'" + impacto.collider.name + "'";
            break;
        }

        // Los pies del jugador están a cierta distancia de su centro
        float pies = 0.4f;
        Collider2D col = jugador.GetComponent<Collider2D>();
        if (col != null)
        {
            pies = jugador.transform.position.y - col.bounds.min.y;
        }

        Vector3 posicion = new Vector3(x, ySuelo + pies + 0.05f, jugador.transform.position.z);

        Undo.RecordObject(jugador.transform, "Empezar en París");
        jugador.transform.position = posicion;

        Rigidbody2D rb = jugador.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }

        // Cámara sobre el jugador
        Camera camara = Camera.main;
        if (camara != null)
        {
            Undo.RecordObject(camara.transform, "Empezar en París");
            camara.transform.position = new Vector3(posicion.x, posicion.y, -10f);

        }

        // La cámara conoce solo los mapas de la Ruta (como al principio) y el tamaño del personaje se configura por mapa
        ArmarPrologo.RestaurarCamara();
        int conEscala = ArmarPrologo.ConfigurarEscala(jugador);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = jugador.gameObject;

        Debug.Log($"El juego empieza en París: jugador y cámara en ({posicion.x:F1}, {posicion.y:F1}), piso {origenSuelo}. " +
                  $"El tamaño del personaje está configurado en {conEscala} mapas " +
                  "(se ve al darle Play; el factor se cambia en el componente 'Escala Por Mapa' del jugador). Guarda la escena con Ctrl+S.");
    }

    // Todos los fondos de la escena: sprites grandes y visibles que no son personajes ni enemigos
    private static List<SpriteRenderer> BuscarMapas()
    {
        return Object.FindObjectsByType<SpriteRenderer>()
            .Where(sr => sr.sprite != null
                && sr.enabled
                && sr.gameObject.activeInHierarchy
                && sr.bounds.size.x >= AnchoMinimoMapa
                && sr.GetComponentInParent<VidaPersonaje>() == null
                && sr.GetComponentInParent<Enemigo>() == null
                && sr.GetComponentInParent<Bestia>() == null
                && sr.GetComponentInParent<BossFinal>() == null)
            .OrderBy(sr => sr.bounds.center.x)
            .ToList();
    }

    private static string NombreBase(string nombre)
    {
        return Regex.Replace(nombre, @"_\d+$", "");
    }

}
