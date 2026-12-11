using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Unity.Cinemachine;
using UnityEngine;

// =====================================================
// MovimientosCamara — BLCKLGN
// Sprint 2, tarjeta "Movimientos de cámara".
//
// Movimientos reutilizables sobre el plano de cámara activo, desde el guion:
//
//   #pan: derecha 3          paneo de 3 s hasta el borde de la zona segura
//   #pan: derecha 3 0.8      paneo de 3 s, 0.8 metros
//   #pan: entrada 3          paneo hasta quedar frente a un punto del set
//   #pan: centro 1.5         regresa a donde estaba el plano (también "regresar")
//   #zoom: 0.6 4             cierra a 60 % del campo de visión del plano en 4 s
//   #zoom: 1 2               regresa al campo de visión original en 2 s
//   #shake: 0.8 0.5          temblor de intensidad 0.8 durante 0.5 s
//
// Reglas:
//   - Siempre sobre el plano activo (el que puso PlanosCamara).
//   - Nunca se ven bordes: el paneo no sale de la zona segura del SetCapas
//     y el zoom no abre más que el campo de visión del set.
//   - Al cambiar de plano, el plano nuevo empieza en su lugar y con su zoom
//     originales, aunque antes se haya paneado.
//   - El temblor (Cinemachine Impulse) solo mueve la cámara 3D: la UI en
//     Screen Space - Overlay no tiembla.
//
// Se agrega a la escena con BLCKLGN > Sets > Agregar sistemas 2.5D
// a la escena abierta (va en el objeto "Sistemas 2.5D").
// =====================================================
public class MovimientosCamara : MonoBehaviour
{
    public static MovimientosCamara Instancia { get; private set; }

    [Header("Paneo")]
    [Tooltip("Metros del paneo cuando el guion no los dice. 0 = hasta el borde de la zona segura")]
    [Min(0f)] [SerializeField] private float metrosPaneoPorDefecto = 0f;

    [Header("Zoom")]
    [Tooltip("Lo más que se puede cerrar el zoom (0.2 = 20 % del campo de visión del plano)")]
    [Range(0.05f, 1f)] [SerializeField] private float factorMinimo = 0.2f;

    [Header("Temblor")]
    [Tooltip("Cuántos metros se mueve la cámara con intensidad 1")]
    [Min(0f)] [SerializeField] private float metrosPorIntensidad = 0.12f;
    [Tooltip("Canal de Cinemachine Impulse que usan el temblor y las cámaras")]
    [SerializeField] private int canalImpulso = 1;

    [Header("Referencias (opcionales)")]
    [SerializeField] private GestorSets gestorSets;
    [SerializeField] private PlanosCamara planosCamara;

    private CinemachineImpulseSource fuenteImpulso;
    private Coroutine paneo, zoom;

    // Posición y campo de visión originales de cada plano que se ha movido
    private readonly Dictionary<CinemachineCamera, (Vector3 posicion, float campo)> originales =
        new Dictionary<CinemachineCamera, (Vector3, float)>();

    // ----------------------------------------------------
    // INICIO
    // ----------------------------------------------------
    private void Awake()
    {
        if (Instancia != null && Instancia != this)
            Debug.LogWarning("[Camara] Hay más de un MovimientosCamara en la escena; se usa el último.");
        Instancia = this;

        if (gestorSets == null) gestorSets = FindFirstObjectByType<GestorSets>();
        if (planosCamara == null) planosCamara = FindFirstObjectByType<PlanosCamara>();
        if (gestorSets != null) gestorSets.OnSetCambiado += AlCambiarSet;
        if (planosCamara != null) planosCamara.OnPlanoCambiado += AlCambiarPlano;
        else Debug.LogWarning("[Camara] MovimientosCamara necesita un PlanosCamara en la escena.");

        PrepararImpulso();
    }

    private void Start()
    {
        RevisarCanvas();
        if (gestorSets != null && gestorSets.SetActual != null) AsegurarListeners(gestorSets.SetActual);
    }

    private void OnDestroy()
    {
        if (gestorSets != null) gestorSets.OnSetCambiado -= AlCambiarSet;
        if (planosCamara != null) planosCamara.OnPlanoCambiado -= AlCambiarPlano;
        if (Instancia == this) Instancia = null;
    }

    // El temblor sale de un Impulse Source en este objeto
    private void PrepararImpulso()
    {
        fuenteImpulso = GetComponent<CinemachineImpulseSource>();
        if (fuenteImpulso == null) fuenteImpulso = gameObject.AddComponent<CinemachineImpulseSource>();
        fuenteImpulso.ImpulseDefinition.ImpulseChannel = canalImpulso;
        fuenteImpulso.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        fuenteImpulso.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
    }

    // La UI debe ir encima, aparte de la cámara 3D, para que no tiemble ni se mueva
    private void RevisarCanvas()
    {
        Camera principal = Camera.main;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (!c.isRootCanvas) continue;
            if (c.renderMode == RenderMode.WorldSpace ||
                (c.renderMode == RenderMode.ScreenSpaceCamera && c.worldCamera == principal && principal != null))
                Debug.LogWarning($"[Camara] El Canvas '{c.name}' está en {c.renderMode}: se movería con la cámara. " +
                                 "Cámbialo a Screen Space - Overlay.");
        }
    }

    // Cada cámara del set necesita un Impulse Listener para sentir el temblor.
    // Los sets creados con el menú ya lo traen; a las hechas a mano se les agrega aquí.
    private void AsegurarListeners(SetEscena set)
    {
        foreach (CinemachineCamera cm in PlanosCamara.Planos(set))
        {
            if (cm.GetComponent<CinemachineImpulseListener>() != null) continue;
            CinemachineImpulseListener l = cm.gameObject.AddComponent<CinemachineImpulseListener>();
            l.ChannelMask = canalImpulso;
            l.UseCameraSpace = true;
        }
    }

    private void AlCambiarSet(SetEscena nuevo)
    {
        if (nuevo != null) AsegurarListeners(nuevo);
    }

    // El plano que entra empieza en su lugar y con su zoom originales.
    // (El que sale se queda como estaba mientras dura la transición.)
    private void AlCambiarPlano(CinemachineCamera anterior, CinemachineCamera nuevo)
    {
        if (paneo != null) { StopCoroutine(paneo); paneo = null; }
        if (zoom != null) { StopCoroutine(zoom); zoom = null; }
        if (nuevo != null && originales.TryGetValue(nuevo, out var o))
        {
            nuevo.transform.localPosition = o.posicion;
            nuevo.Lens.FieldOfView = o.campo;
        }
    }

    // ----------------------------------------------------
    // #pan
    // ----------------------------------------------------
    public void Panear(string valor)
    {
        string[] partes = Partes(valor);
        if (partes.Length == 0)
        {
            Debug.LogWarning("[Camara] #pan vacío. Ejemplo: #pan: derecha 3");
            return;
        }
        if (!Plano(out CinemachineCamera cm, out SetEscena set, "#pan", valor)) return;

        float segundos = partes.Length > 1 ? Numero(partes[1], 1f, "#pan", valor) : 1f;
        float metros = partes.Length > 2 ? Numero(partes[2], metrosPaneoPorDefecto, "#pan", valor) : metrosPaneoPorDefecto;

        Guardar(cm);
        Vector3 original = originales[cm].posicion;
        Vector3 actual = cm.transform.localPosition;
        Vector3 destino = actual;
        LeerZonaSegura(set, out float rangoH, out float rangoV);
        bool avisarLimite = metros > 0f;

        string que = partes[0].ToLowerInvariant();
        switch (que)
        {
            case "derecha":   destino.x = metros > 0f ? actual.x + metros : rangoH; break;
            case "izquierda": destino.x = metros > 0f ? actual.x - metros : -rangoH; break;
            case "arriba":    destino.y = metros > 0f ? actual.y + metros : rangoV; break;
            case "abajo":     destino.y = metros > 0f ? actual.y - metros : -rangoV; break;
            case "centro":
            case "regresar":
                destino.x = original.x;
                destino.y = original.y;
                avisarLimite = false;
                break;
            default:
                // Un punto del set: la cámara queda frente a él (solo se mueve en horizontal)
                Transform punto = set.BuscarPunto(que);
                if (punto == null)
                {
                    Debug.LogWarning($"[Camara] #pan: '{partes[0]}' no es una dirección (izquierda, derecha, arriba, abajo, " +
                                     "centro) ni un punto del set '" + set.Id + "'.");
                    return;
                }
                destino.x = cm.transform.parent.InverseTransformPoint(punto.position).x;
                avisarLimite = false;
                break;
        }

        // Nunca salir de la zona segura (medida desde el punto de descanso del set)
        Vector3 limitado = destino;
        limitado.x = Mathf.Clamp(destino.x, -rangoH, rangoH);
        limitado.y = Mathf.Clamp(destino.y, -rangoV, rangoV);
        if (avisarLimite && (limitado - destino).sqrMagnitude > 0.0001f)
            Debug.LogWarning($"[Camara] #pan: {valor} — saldría de la zona segura del set " +
                             $"(±{rangoH} m horizontal, ±{rangoV} m vertical); se queda en el límite.");

        if (paneo != null) StopCoroutine(paneo);
        paneo = StartCoroutine(Mover(cm, limitado, segundos));
    }

    private IEnumerator Mover(CinemachineCamera cm, Vector3 destino, float segundos)
    {
        Vector3 inicio = cm.transform.localPosition;
        if (segundos > 0f)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
            {
                cm.transform.localPosition = Vector3.Lerp(inicio, destino, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
        }
        cm.transform.localPosition = destino;
        paneo = null;
    }

    // ----------------------------------------------------
    // #zoom
    // ----------------------------------------------------
    public void Zoom(string valor)
    {
        string[] partes = Partes(valor);
        if (partes.Length == 0)
        {
            Debug.LogWarning("[Camara] #zoom vacío. Ejemplo: #zoom: 0.6 4");
            return;
        }
        if (!Plano(out CinemachineCamera cm, out SetEscena set, "#zoom", valor)) return;

        float factor = Numero(partes[0], 1f, "#zoom", valor);
        float segundos = partes.Length > 1 ? Numero(partes[1], 1f, "#zoom", valor) : 1f;

        Guardar(cm);
        float campoOriginal = originales[cm].campo;
        float campoMaximo = set.Capas != null ? set.Capas.campoDeVision : 35f;

        if (factor < factorMinimo)
        {
            Debug.LogWarning($"[Camara] #zoom: {valor} — se cierra hasta {factorMinimo} como máximo (campo Factor Minimo).");
            factor = factorMinimo;
        }
        float destino = campoOriginal * factor;
        if (destino > campoMaximo + 0.01f)
        {
            Debug.LogWarning($"[Camara] #zoom: {valor} abriría a {destino:0.#}°, más de lo que cubren las capas del set " +
                             $"({campoMaximo:0.#}°). Se queda en {campoMaximo:0.#}°.");
            destino = campoMaximo;
        }

        if (zoom != null) StopCoroutine(zoom);
        zoom = StartCoroutine(CambiarCampo(cm, destino, segundos));
    }

    private IEnumerator CambiarCampo(CinemachineCamera cm, float destino, float segundos)
    {
        float inicio = cm.Lens.FieldOfView;
        if (segundos > 0f)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / segundos)
            {
                cm.Lens.FieldOfView = Mathf.Lerp(inicio, destino, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
        }
        cm.Lens.FieldOfView = destino;
        zoom = null;
    }

    // ----------------------------------------------------
    // #shake
    // ----------------------------------------------------
    public void Temblar(string valor)
    {
        string[] partes = Partes(valor);
        float intensidad = partes.Length > 0 ? Numero(partes[0], 0.5f, "#shake", valor) : 0.5f;
        float segundos = partes.Length > 1 ? Numero(partes[1], 0.5f, "#shake", valor) : 0.5f;
        if (!Plano(out CinemachineCamera cm, out SetEscena set, "#shake", valor)) return;

        AsegurarListeners(set);
        fuenteImpulso.ImpulseDefinition.ImpulseDuration = Mathf.Max(0.05f, segundos);
        // Dirección al azar en el plano de la pantalla
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir == Vector2.zero) dir = Vector2.right;
        fuenteImpulso.GenerateImpulseWithVelocity(new Vector3(dir.x, dir.y, 0f) * (intensidad * metrosPorIntensidad));
    }

    // ----------------------------------------------------
    // UTILIDADES
    // ----------------------------------------------------
    private bool Plano(out CinemachineCamera cm, out SetEscena set, string etiqueta, string valor)
    {
        set = gestorSets != null ? gestorSets.SetActual : null;
        cm = planosCamara != null ? planosCamara.PlanoActual : null;
        if (set == null || cm == null)
        {
            Debug.LogWarning($"[Camara] {etiqueta}: {valor} — no hay un plano activo. Pon un #set (y un #cam) antes.");
            return false;
        }
        return true;
    }

    private void Guardar(CinemachineCamera cm)
    {
        if (!originales.ContainsKey(cm))
            originales[cm] = (cm.transform.localPosition, cm.Lens.FieldOfView);
    }

    private static void LeerZonaSegura(SetEscena set, out float rangoH, out float rangoV)
    {
        SetCapas capas = set.Capas;
        rangoH = capas != null ? capas.rangoPaneoHorizontal : 1.5f;
        rangoV = capas != null ? capas.rangoPaneoVertical : 0.5f;
    }

    private static string[] Partes(string valor) =>
        valor.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);

    private static float Numero(string texto, float porDefecto, string etiqueta, string valor)
    {
        if (float.TryParse(texto.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float n))
            return n;
        Debug.LogWarning($"[Camara] {etiqueta}: {valor} — '{texto}' no es un número; se usa {porDefecto}.");
        return porDefecto;
    }
}
