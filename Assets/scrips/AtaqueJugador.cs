using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueJugador : MonoBehaviour
{
    [Header("Golpe")]
    [SerializeField] private float dano = 20f;
    [SerializeField] private float retardoGolpe = 0.25f;  // Segundos desde que empieza la animación hasta que el palo pega
    [SerializeField] private float cooldown = 0.45f;
    [SerializeField] private float desplazamiento = 0.6f; // Qué tan adelante cae el golpe
    [SerializeField] private float alcance = 0.55f;       // Radio del golpe

    private SpriteRenderer spriteRenderer;
    private Animator anim;
    private VidaPersonaje vida;
    private bool atacando;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        vida = GetComponent<VidaPersonaje>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || atacando)
            return;

        // El golpe se desbloquea en el tutorial
        if (!Habilidades.Tiene(Habilidades.Tipo.Golpe))
            return;

        if (vida != null && vida.EstaEnKnockback)
            return;

        bool teclaGolpe = Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
        bool clicGolpe = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        if (teclaGolpe || clicGolpe)
        {
            StartCoroutine(Golpear());
        }
    }

    private IEnumerator Golpear()
    {
        atacando = true;

        if (anim != null)
        {
            anim.SetTrigger("Golpe");
        }

        yield return new WaitForSeconds(retardoGolpe);
        AplicarDano();

        yield return new WaitForSeconds(Mathf.Max(0f, cooldown - retardoGolpe));
        atacando = false;
    }

    private void AplicarDano()
    {
        // Con el personaje más grande (EscalaPorMapa) el golpe también llega más lejos
        float tamano = EscalaPorMapa.Factor;
        float direccion = spriteRenderer.flipX ? -1f : 1f;
        Vector2 centro = (Vector2)transform.position + new Vector2(direccion * desplazamiento * tamano, 0f);

        // Evita pegarle dos veces al mismo enemigo si tiene varios colliders
        HashSet<Object> golpeados = new HashSet<Object>();

        foreach (Collider2D col in Physics2D.OverlapCircleAll(centro, alcance * tamano))
        {
            Enemigo enemigo = col.GetComponentInParent<Enemigo>();
            if (enemigo != null && golpeados.Add(enemigo))
            {
                enemigo.RecibirDano(dano);
                continue;
            }

            Acolito acolito = col.GetComponentInParent<Acolito>();
            if (acolito != null && golpeados.Add(acolito))
            {
                acolito.RecibirDano(dano);
                continue;
            }

            BossFinal jefe = col.GetComponentInParent<BossFinal>();
            if (jefe != null && golpeados.Add(jefe))
            {
                jefe.RecibirDano(dano);
                continue;
            }

            Bestia bestia = col.GetComponentInParent<Bestia>();
            if (bestia != null && golpeados.Add(bestia))
            {
                bestia.RecibirDano(dano);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        float direccion = (spriteRenderer != null && spriteRenderer.flipX) ? -1f : 1f;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + new Vector3(direccion * desplazamiento, 0f, 0f), alcance);
    }
}
