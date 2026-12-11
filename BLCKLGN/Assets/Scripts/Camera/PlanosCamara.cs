using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

// =====================================================
// PlanosCamara — BLCKLGN
// Sprint 2, tarjeta "Planos de cámara con Cinemachine".
//
// Cada set trae sus cámaras virtuales (CinemachineCamera) dentro de
// "Camaras", nombradas CM_<Set>_<Plano>. El guion cambia de plano con:
//
//   #cam: close_alex       corte seco
//   #cam: general 1.5      transición suave de 1.5 segundos
//
// En el guion se escribe solo el plano (general, medio, close_alex, pov);
// no importan mayúsculas ni guiones bajos. También sirve el nombre completo
// (CM_TV_CloseAlex).
//
// Cómo funciona: la Main Camera lleva un Cinemachine Brain, que copia la
// posición y el lente de la cámara virtual con más prioridad. #cam le sube
// la prioridad al plano elegido y le pone al Brain el tipo de cambio
// (Cut o Ease In Out con los segundos del guion).
//
// Al cambiar de set (#set) siempre hay corte seco: al plano general del set
// nuevo, o al que diga un #cam en la misma línea (aunque traiga segundos).
//
// Se agrega a la escena con BLCKLGN > Sets > Agregar sistemas 2.5D
// a la escena abierta (va en el objeto "Sistemas 2.5D").
// =====================================================
public class PlanosCamara : MonoBehaviour
{
    public static PlanosCamara Instancia { get; private set; }

    [Tooltip("Plano con el que empieza cada set al cargarse")]
    [SerializeField] private string planoInicial = "general";
    [Tooltip("Curva de las transiciones que llevan segundos (#cam: general 1.5)")]
    [SerializeField] private CinemachineBlendDefinition.Styles estiloTransicion = CinemachineBlendDefinition.Styles.EaseInOut;
    [Tooltip("Opcional: si está vacío, se busca solo en la escena")]
    [SerializeField] private GestorSets gestorSets;

    private const int PrioridadActiva = 100;
    private const int PrioridadInactiva = 0;

    private CinemachineBrain brain;
    private CinemachineCamera planoActual;
    private int cuadroCambioSet = -1;

    public CinemachineCamera PlanoActual => planoActual;

    // (plano anterior, plano nuevo). Lo usa MovimientosCamara.
    public event Action<CinemachineCamera, CinemachineCamera> OnPlanoCambiado;

    // ----------------------------------------------------
    // INICIO
    // ----------------------------------------------------
    private void Awake()
    {
        if (Instancia != null && Instancia != this)
            Debug.LogWarning("[Camara] Hay más de un PlanosCamara en la escena; se usa el último.");
        Instancia = this;

        PrepararBrain();

        if (gestorSets == null) gestorSets = FindFirstObjectByType<GestorSets>();
        if (gestorSets != null) gestorSets.OnSetCambiado += AlCambiarSet;
        else Debug.LogWarning("[Camara] No hay GestorSets en la escena: #cam no tiene planos que usar.");
    }

    private void OnDestroy()
    {
        if (gestorSets != null) gestorSets.OnSetCambiado -= AlCambiarSet;
        if (Instancia == this) Instancia = null;
    }

    // La Main Camera necesita un Cinemachine Brain. Si no lo tiene, se le pone.
    private void PrepararBrain()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Camara] No hay Main Camera en la escena (la cámara debe tener la etiqueta MainCamera).");
            return;
        }
        brain = cam.GetComponent<CinemachineBrain>();
        if (brain == null)
        {
            brain = cam.gameObject.AddComponent<CinemachineBrain>();
            Debug.Log("[Camara] La Main Camera no tenía Cinemachine Brain; se le agregó.");
        }
        // Un asset de Custom Blends haría que el Brain ignore los segundos del guion
        if (brain.CustomBlends != null)
        {
            brain.CustomBlends = null;
            Debug.Log("[Camara] Se quitó el Custom Blends del Cinemachine Brain: las transiciones las decide el guion.");
        }
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
    }

    // ----------------------------------------------------
    // CAMBIO DE SET: corte seco al plano inicial
    // ----------------------------------------------------
    private void AlCambiarSet(SetEscena nuevo)
    {
        planoActual = null;
        if (nuevo == null) return;
        cuadroCambioSet = Time.frameCount;

        CinemachineCamera plano = BuscarPlano(nuevo, planoInicial);
        if (plano == null) plano = Planos(nuevo).FirstOrDefault(); // si no hay "general", el primero
        if (plano == null)
        {
            Debug.LogWarning($"[Camara] El set '{nuevo.Id}' no tiene cámaras. " +
                             $"Agrega al menos CM_<Set>_General dentro de 'Camaras' del prefab.");
            return;
        }
        Activar(nuevo, plano, 0f);
    }

    // ----------------------------------------------------
    // #cam
    // ----------------------------------------------------
    // "close_alex" (corte) o "general 1.5" (transición de 1.5 s)
    public void CambiarPlano(string valor)
    {
        string[] partes = valor.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
        {
            Debug.LogWarning("[Camara] #cam vacío. Ejemplo: #cam: close_alex  ·  #cam: general 1.5");
            return;
        }

        float segundos = 0f;
        if (partes.Length > 1 &&
            !float.TryParse(partes[1].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out segundos))
        {
            Debug.LogWarning($"[Camara] #cam: {valor} — '{partes[1]}' no es un número de segundos " +
                             "(ejemplo: #cam: general 1.5). Se hace corte seco.");
            segundos = 0f;
        }
        if (partes.Length > 2)
            Debug.LogWarning($"[Camara] #cam: {valor} — sobra '{string.Join(" ", partes.Skip(2))}'.");

        SetEscena set = gestorSets != null ? gestorSets.SetActual : null;
        if (set == null)
        {
            Debug.LogWarning($"[Camara] #cam: {valor} — no hay un set cargado. Pon un #set antes.");
            return;
        }

        CinemachineCamera plano = BuscarPlano(set, partes[0]);
        if (plano == null)
        {
            List<string> nombres = Planos(set).Select(NombrePlano).ToList();
            if (nombres.Count == 0)
                Debug.LogWarning($"[Camara] El set '{set.Id}' no tiene cámaras. Agrega al menos CM_<Set>_General en 'Camaras'.");
            else
                Debug.LogWarning($"[Camara] El set '{set.Id}' no tiene el plano '{partes[0]}'. Planos: {string.Join(", ", nombres)}.");
            return;
        }

        // En el mismo cuadro en que cambió el set, siempre corte seco
        if (Time.frameCount == cuadroCambioSet) segundos = 0f;
        Activar(set, plano, segundos);
    }

    private void Activar(SetEscena set, CinemachineCamera plano, float segundos)
    {
        if (brain == null) PrepararBrain();
        if (plano == planoActual) return;

        if (brain != null)
        {
            brain.DefaultBlend = segundos > 0f
                ? new CinemachineBlendDefinition(estiloTransicion, segundos)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        }

        foreach (CinemachineCamera cm in Planos(set))
            cm.Priority = cm == plano ? PrioridadActiva : PrioridadInactiva;
        CinemachineCamera anterior = planoActual;
        planoActual = plano;
        OnPlanoCambiado?.Invoke(anterior, plano);
    }

    // ----------------------------------------------------
    // BUSCAR PLANOS
    // ----------------------------------------------------
    public static IEnumerable<CinemachineCamera> Planos(SetEscena set)
    {
        Transform cont = set != null ? set.Camaras : null;
        if (cont == null) return Enumerable.Empty<CinemachineCamera>();
        return cont.GetComponentsInChildren<CinemachineCamera>(true);
    }

    // "CM_TV_CloseAlex" -> "closealex"
    public static string NombrePlano(CinemachineCamera cm)
    {
        string[] partes = cm.name.Split('_');
        string plano = partes.Length >= 3 && partes[0].ToLowerInvariant() == "cm"
            ? string.Join("_", partes.Skip(2))
            : cm.name;
        return plano.ToLowerInvariant();
    }

    private static string Normalizar(string s) => s.Replace("_", "").Replace(" ", "").ToLowerInvariant();

    // Acepta "close_alex", "closealex", "CloseAlex" o el nombre completo "CM_TV_CloseAlex"
    public static CinemachineCamera BuscarPlano(SetEscena set, string nombre)
    {
        string buscado = Normalizar(nombre);
        foreach (CinemachineCamera cm in Planos(set))
        {
            if (Normalizar(NombrePlano(cm)) == buscado || Normalizar(cm.name) == buscado)
                return cm;
        }
        return null;
    }
}
