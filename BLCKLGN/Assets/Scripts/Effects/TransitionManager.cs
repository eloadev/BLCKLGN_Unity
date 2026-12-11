using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

// =====================================================
// TransitionManager — BLCKLGN
// Tarjeta "Transiciones de pantalla".
//
// Se activa con la etiqueta #transition del guion:
//
//   #transition: corte_directo        corte seco: quita cualquier negro al instante
//   #transition: corte_negro          pantalla negra al instante (se queda negra)
//   #transition: fade_negro           fade a negro (se queda negra)
//   #transition: fade_negro, 2.5      igual, con duración en segundos
//   #transition: salir_negro, 1.5     fade de negro a la imagen
//   #transition: disolver             crossfade entre el fondo actual y el siguiente #bg
//   #transition: disolver_humo        igual, pero más lento
//
// REGLAS:
//   - "disolver" actúa sobre el siguiente #bg de la MISMA línea.
//     Si no hay #bg, no pasa nada (se descarta al terminar la línea).
//   - El corte seco es simplemente NO hacer transición: un #bg normal
//     cambia el fondo de golpe.
//   - Mientras corre una transición, EnTransicion = true. El InkManager
//     debe consultarlo para no avanzar el diálogo.
//
// MONTAJE EN LA ESCENA (todo dentro del Canvas):
//   - fondo            : el mismo Image que ya usa el TagHandler
//   - fondoSaliente    : copia del Image de fondo (mismo tamaño y anclas),
//                        colocada justo ARRIBA del fondo y DEBAJO de los personajes
//   - negro            : Image negro a pantalla completa, con CanvasGroup,
//                        como ÚLTIMO hijo del Canvas (encima de todo)
// =====================================================
public class TransitionManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TagHandler tagHandler;
    [SerializeField] private Image fondo;
    [SerializeField] private Image fondoSaliente;
    [SerializeField] private CanvasGroup negro;

    [Header("Duraciones por defecto (segundos)")]
    [SerializeField, Min(0.05f)] private float duracionFadeNegro = 1.5f;
    [SerializeField, Min(0.05f)] private float duracionDisolver = 1.5f;
    [SerializeField, Min(0.05f)] private float duracionDisolverHumo = 2.5f;

    private int transicionesActivas;
    private Coroutine fadeNegroActivo;
    private Coroutine disolverActivo;

    private bool disolverPendiente;
    private float duracionPendiente;

    // El InkManager lo consulta antes de avanzar
    public bool EnTransicion => transicionesActivas > 0;

    private void Awake()
    {
        if (fondoSaliente != null)
        {
            fondoSaliente.raycastTarget = false;
            fondoSaliente.gameObject.SetActive(false);
        }
        if (negro != null)
        {
            negro.alpha = 0f;
            negro.blocksRaycasts = false;
        }
        if (fondo == null || fondoSaliente == null || negro == null)
            Debug.LogError("[Transiciones] Faltan referencias en el TransitionManager (fondo, fondoSaliente o negro).");
    }

    private void OnEnable()
    {
        if (tagHandler != null) tagHandler.OnTransicion += Ejecutar;
        else Debug.LogError("[Transiciones] Falta asignar el TagHandler.");
    }

    private void OnDisable()
    {
        if (tagHandler != null) tagHandler.OnTransicion -= Ejecutar;
    }

    // ----------------------------------------------------
    // Llegan los valores del tag: "fade_negro, 2" -> nombre + duración
    // ----------------------------------------------------
    private void Ejecutar(string valor)
    {
        LeerNombreYDuracion(valor, out string nombre, out float duracion);

        switch (nombre)
        {
            case "corte_directo":
                CortarSeco();
                break;
            case "corte_negro":
                PonerNegroInstantaneo();
                break;
            case "fade_negro":
                IrANegro(1f, duracion > 0f ? duracion : duracionFadeNegro);
                break;
            case "salir_negro":
                IrANegro(0f, duracion > 0f ? duracion : duracionFadeNegro);
                break;
            case "fade":
                disolverPendiente = true;
                duracionPendiente = duracion > 0f ? duracion : duracionDisolver;
                break;
            case "disolver_humo":
                disolverPendiente = true;
                duracionPendiente = duracion > 0f ? duracion : duracionDisolverHumo;
                break;
            default:
                Debug.LogWarning($"[Transiciones] Transición desconocida: '{nombre}'. ¿Está mal escrita?");
                break;
        }
    }

    // El TagHandler llama esto en vez de "fondo.sprite = s"
    public void PonerFondo(Sprite nuevo)
    {
        if (!disolverPendiente || fondo.sprite == null)
        {
            fondo.sprite = nuevo; // corte seco
            return;
        }

        disolverPendiente = false;
        DetenerDisolver();

        // El fondo viejo se copia encima y se desvanece; el nuevo ya está debajo
        fondoSaliente.sprite = fondo.sprite;
        fondoSaliente.color = Color.white;
        fondoSaliente.gameObject.SetActive(true);
        fondo.sprite = nuevo;

        disolverActivo = StartCoroutine(Disolver(duracionPendiente));
    }

    // El TagHandler lo llama al terminar cada línea
    public void LimpiarPendiente() => disolverPendiente = false;

    // ----------------------------------------------------
    // EFECTOS
    // ----------------------------------------------------
    private void CortarSeco()
    {
        DetenerFadeNegro();
        DetenerDisolver();
        negro.alpha = 0f;
        negro.blocksRaycasts = false;
        disolverPendiente = false;
    }

    private void PonerNegroInstantaneo()
    {
        DetenerFadeNegro();
        negro.alpha = 1f;
        negro.blocksRaycasts = true;
    }

    private void IrANegro(float objetivo, float duracion)
    {
        DetenerFadeNegro();
        fadeNegroActivo = StartCoroutine(FadeNegro(objetivo, duracion));
    }

    private IEnumerator FadeNegro(float objetivo, float duracion)
    {
        transicionesActivas++;
        negro.blocksRaycasts = true;

        float inicio = negro.alpha;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            negro.alpha = Mathf.Lerp(inicio, objetivo, t / duracion);
            yield return null;
        }

        negro.alpha = objetivo;
        negro.blocksRaycasts = objetivo > 0f;
        fadeNegroActivo = null;
        transicionesActivas--;
    }

    private IEnumerator Disolver(float duracion)
    {
        transicionesActivas++;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            Color c = fondoSaliente.color;
            c.a = 1f - (t / duracion);
            fondoSaliente.color = c;
            yield return null;
        }

        fondoSaliente.gameObject.SetActive(false);
        disolverActivo = null;
        transicionesActivas--;
    }

    // ----------------------------------------------------
    // UTILIDADES
    // ----------------------------------------------------
    private void DetenerFadeNegro()
    {
        if (fadeNegroActivo == null) return;
        StopCoroutine(fadeNegroActivo);
        fadeNegroActivo = null;
        transicionesActivas--;
    }

    private void DetenerDisolver()
    {
        if (disolverActivo == null) return;
        StopCoroutine(disolverActivo);
        disolverActivo = null;
        fondoSaliente.gameObject.SetActive(false);
        transicionesActivas--;
    }

    // "fade_negro, 2.5" -> nombre = "fade_negro", duración = 2.5
    // "disolver"        -> nombre = "disolver",   duración = 0 (usa la por defecto)
    private void LeerNombreYDuracion(string valor, out string nombre, out float duracion)
    {
        duracion = 0f;
        int i = valor.IndexOf(',');
        if (i < 0)
        {
            nombre = valor.Trim().ToLower();
            return;
        }

        nombre = valor.Substring(0, i).Trim().ToLower();
        string num = valor.Substring(i + 1).Trim();
        if (!float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out duracion))
            Debug.LogWarning($"[Transiciones] '{valor}' no tiene una duración válida.");
    }
}