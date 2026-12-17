using System;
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
//   #transition: disolver             crossfade entre lo que se ve y el siguiente #set (o #bg)
//   #transition: fade                 igual que disolver
//   #transition: disolver_humo        igual, pero más lento
//
// REGLAS:
//   - "disolver" actúa sobre el siguiente #set (o #bg) de la MISMA línea,
//     y el #transition va ANTES que el #set. Si no hay #set ni #bg, se descarta.
//   - Con #set: se toma una foto de lo que ve la cámara (set y personajes,
//     sin la UI), se pone encima y se desvanece mientras el set nuevo ya está debajo.
//   - Con #bg (fondo plano del Canvas): el fondo viejo se desvanece encima del nuevo.
//   - El corte seco es NO hacer transición: un #set o #bg normal cambia de golpe.
//   - Mientras corre una transición, EnTransicion = true y el InkManager no avanza.
//
// MONTAJE EN LA ESCENA (todo dentro del Canvas):
//   - captura          : RawImage estirado a pantalla completa, desactivado, justo
//                        encima de FondoSaliente y DEBAJO de ContenedorPersonajes y la UI
//   - fondo            : (opcional, para #bg) el Image de fondo que usa el TagHandler
//   - fondoSaliente    : (opcional, para #bg) copia de fondo, encima de él
//   - negro            : Image negro a pantalla completa, con CanvasGroup,
//                        después de CajaDialogo y antes de los títulos
// =====================================================
public class TransitionManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TagHandler tagHandler;
    [SerializeField] private CanvasGroup negro;

    [Header("Cambio de set 2.5D (#set)")]
    [Tooltip("RawImage a pantalla completa, desactivado. Muestra la foto del set anterior mientras se desvanece")]
    [SerializeField] private RawImage captura;

    [Header("Fondo plano del Canvas (#bg) — opcional")]
    [SerializeField] private Image fondo;
    [SerializeField] private Image fondoSaliente;

    [Header("Duraciones por defecto (segundos)")]
    [SerializeField, Min(0.05f)] private float duracionFadeNegro = 1.5f;
    [SerializeField, Min(0.05f)] private float duracionDisolver = 1.5f;
    [SerializeField, Min(0.05f)] private float duracionDisolverHumo = 2.5f;

    private int transicionesActivas;
    private Coroutine fadeNegroActivo;
    private Coroutine disolverActivo;
    private RenderTexture fotoActual;

    private bool disolverPendiente;
    private float duracionPendiente;

    // El InkManager lo consulta antes de avanzar
    public bool EnTransicion => transicionesActivas > 0;

    private void Awake()
    {
        if (captura != null)
        {
            captura.raycastTarget = false;
            captura.gameObject.SetActive(false);
        }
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
        else Debug.LogError("[Transiciones] Falta asignar Negro (con Canvas Group) en el TransitionManager.");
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
            case "disolver":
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

    // ----------------------------------------------------
    // #set: el TagHandler envuelve aquí la carga del set.
    // "cambio" carga el set y regresa true si se cargó.
    // ----------------------------------------------------
    public void CambiarConDisolver(Func<bool> cambio)
    {
        if (!disolverPendiente)
        {
            cambio();
            return;
        }
        disolverPendiente = false;

        if (captura == null)
        {
            Debug.LogWarning("[Transiciones] Falta asignar Captura (RawImage) en el TransitionManager: el set cambia de golpe.");
            cambio();
            return;
        }

        DetenerDisolver();
        RenderTexture foto = TomarFoto();
        if (foto == null)
        {
            cambio();
            return;
        }

        // Si el set no se pudo cargar (ID mal escrito), no hay nada que mezclar
        if (!cambio())
        {
            RenderTexture.ReleaseTemporary(foto);
            return;
        }

        fotoActual = foto;
        captura.texture = foto;
        captura.color = Color.white;
        captura.gameObject.SetActive(true);
        disolverActivo = StartCoroutine(Disolver(captura, duracionPendiente));
    }

    // Foto de lo que ve la cámara (set y personajes), sin la UI del Canvas
    private RenderTexture TomarFoto()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Transiciones] No hay Main Camera: no se puede tomar la foto para el disolver.");
            return null;
        }

        RenderTexture rt = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
        RenderTexture previo = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = previo;
        return rt;
    }

    // ----------------------------------------------------
    // #bg: el TagHandler llama esto en vez de "fondo.sprite = s"
    // ----------------------------------------------------
    public void PonerFondo(Sprite nuevo)
    {
        if (fondo == null) return;

        bool sePuedeDisolver = disolverPendiente && fondoSaliente != null &&
                               fondo.sprite != null && fondo.gameObject.activeInHierarchy;
        if (!sePuedeDisolver)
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

        disolverActivo = StartCoroutine(Disolver(fondoSaliente, duracionPendiente));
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
        if (negro != null)
        {
            negro.alpha = 0f;
            negro.blocksRaycasts = false;
        }
        disolverPendiente = false;
    }

    private void PonerNegroInstantaneo()
    {
        if (negro == null) return;
        DetenerFadeNegro();
        negro.alpha = 1f;
        negro.blocksRaycasts = true;
    }

    private void IrANegro(float objetivo, float duracion)
    {
        if (negro == null) return;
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

    // Desvanece una imagen (la foto del set o el fondo viejo) y la apaga
    private IEnumerator Disolver(Graphic imagen, float duracion)
    {
        transicionesActivas++;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            Color c = imagen.color;
            c.a = Mathf.Clamp01(1f - (t / duracion));
            imagen.color = c;
            yield return null;
        }

        imagen.gameObject.SetActive(false);
        LiberarFoto();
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
        if (fondoSaliente != null) fondoSaliente.gameObject.SetActive(false);
        if (captura != null) captura.gameObject.SetActive(false);
        LiberarFoto();
        transicionesActivas--;
    }

    private void LiberarFoto()
    {
        if (fotoActual == null) return;
        if (captura != null) captura.texture = null;
        RenderTexture.ReleaseTemporary(fotoActual);
        fotoActual = null;
    }

    private void OnDestroy() => LiberarFoto();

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