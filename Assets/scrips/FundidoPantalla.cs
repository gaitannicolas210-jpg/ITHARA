using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pantalla negra para los fundidos. Se crea sola la primera vez que se usa,
// no hace falta agregarla a la escena.
public class FundidoPantalla : MonoBehaviour
{
    private static FundidoPantalla instancia;

    public static FundidoPantalla Instancia
    {
        get
        {
            if (instancia == null)
            {
                GameObject go = new GameObject("FundidoPantalla");
                instancia = go.AddComponent<FundidoPantalla>();
                DontDestroyOnLoad(go);
            }
            return instancia;
        }
    }

    private Image imagen;

    private void Awake()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        GameObject fondo = new GameObject("Negro", typeof(RectTransform));
        fondo.transform.SetParent(transform, false);

        RectTransform rect = fondo.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        imagen = fondo.AddComponent<Image>();
        imagen.color = new Color(0f, 0f, 0f, 0f);
        imagen.raycastTarget = false;
    }

    // alphaFinal: 1 = pantalla negra, 0 = pantalla visible
    public IEnumerator Fundir(float alphaFinal, float duracion)
    {
        float alphaInicial = imagen.color.a;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(alphaInicial, alphaFinal, tiempo / duracion));
            yield return null;
        }

        SetAlpha(alphaFinal);
    }

    // Oscurece, recarga la escena actual (como una partida nueva) y vuelve a aclarar
    public void ReiniciarEscena(float duracionFundido, float pausaNegra)
    {
        StartCoroutine(CoReiniciarEscena(duracionFundido, pausaNegra));
    }

    private IEnumerator CoReiniciarEscena(float duracionFundido, float pausaNegra)
    {
        yield return Fundir(1f, duracionFundido);
        yield return new WaitForSecondsRealtime(pausaNegra);

        // Si se reinicia desde el menú de pausa el juego estaba detenido
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // Espera a que la escena nueva esté lista antes de aclarar
        yield return null;
        yield return null;

        yield return Fundir(0f, duracionFundido);
    }

    // Oscurece, carga otra escena (por nombre) y vuelve a aclarar. Se usa desde el menú de pausa.
    public void CargarEscena(string nombreEscena, float duracionFundido)
    {
        StartCoroutine(CoCargarEscena(nombreEscena, duracionFundido));
    }

    private IEnumerator CoCargarEscena(string nombreEscena, float duracionFundido)
    {
        yield return Fundir(1f, duracionFundido);

        Time.timeScale = 1f;
        SceneManager.LoadScene(nombreEscena);

        yield return null;
        yield return null;

        yield return Fundir(0f, duracionFundido);
    }

    private void SetAlpha(float alpha)
    {
        Color c = imagen.color;
        c.a = alpha;
        imagen.color = c;
    }
}
