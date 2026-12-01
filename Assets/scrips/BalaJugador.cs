using UnityEngine;

// Bala del arma del jugador. Se crea sola desde ArmaJugador, no hace falta prefab.
public class BalaJugador : MonoBehaviour
{
    private const float TiempoDeVida = 1.5f;

    private static Sprite spriteBala;

    private float dano;

    public static void Crear(Vector2 posicion, Vector2 direccion, float velocidad, float dano, Material material)
    {
        GameObject go = new GameObject("Bala");
        go.transform.position = posicion;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ObtenerSprite();
        sr.color = new Color(1f, 0.85f, 0.35f);
        sr.sortingOrder = 50;
        if (material != null)
        {
            sr.sharedMaterial = material;
        }

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.linearVelocity = direccion.normalized * velocidad;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.06f;

        BalaJugador bala = go.AddComponent<BalaJugador>();
        bala.dano = dano;

        Destroy(go, TiempoDeVida);
    }

    private static Sprite ObtenerSprite()
    {
        if (spriteBala == null)
        {
            Texture2D tex = new Texture2D(8, 3, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color32[] pixeles = new Color32[8 * 3];
            for (int i = 0; i < pixeles.Length; i++)
            {
                pixeles[i] = new Color32(255, 255, 255, 255);
            }
            tex.SetPixels32(pixeles);
            tex.Apply();

            spriteBala = Sprite.Create(tex, new Rect(0, 0, 8, 3), new Vector2(0.5f, 0.5f), 40f);
        }
        return spriteBala;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Los enemigos primero (igual que Projectile): reciben el daño aunque su collider sea trigger
        Enemigo enemigo = other.GetComponentInParent<Enemigo>();
        if (enemigo != null)
        {
            enemigo.RecibirDano(dano);
            Destroy(gameObject);
            return;
        }

        Acolito acolito = other.GetComponentInParent<Acolito>();
        if (acolito != null)
        {
            acolito.RecibirDano(dano);
            Destroy(gameObject);
            return;
        }

        BossFinal jefe = other.GetComponentInParent<BossFinal>();
        if (jefe != null)
        {
            jefe.RecibirDano(dano);
            Destroy(gameObject);
            return;
        }

        Bestia bestia = other.GetComponentInParent<Bestia>();
        if (bestia != null)
        {
            bestia.RecibirDano(dano);
            Destroy(gameObject);
            return;
        }

        // Ignora zonas trigger (escaleras, puntos de viaje, ácido...) y al propio jugador
        if (other.isTrigger || other.GetComponentInParent<VidaPersonaje>() != null)
            return;

        // Las plataformas de una sola vía (pisos, escalones) se atraviesan
        if (other.usedByEffector)
            return;

        // Paredes y suelos sólidos
        Destroy(gameObject);
    }
}
