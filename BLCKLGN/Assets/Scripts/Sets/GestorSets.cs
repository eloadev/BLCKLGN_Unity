using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// =====================================================
// GestorSets — BLCKLGN
// Sprint 2, tarjeta "Sistema de sets 2.5D".
//
// Carga un set y descarga el anterior cuando el guion dice #set.
//
// Por qué no da tirones:
//   - Precarga: al iniciar la escena crea TODOS los sets de la lista,
//     apagados. Sus capas y texturas ya están en memoria.
//   - Mismo cuadro: el set nuevo se prende y el anterior se apaga en
//     el mismo cuadro; nunca se ve un cuadro vacío.
//   - Cambiar de lugar siempre es un corte seco.
//
// Se agrega a la escena con BLCKLGN > Sets > Agregar sistemas 2.5D
// a la escena abierta.
// =====================================================
public class GestorSets : MonoBehaviour
{
    public static GestorSets Instancia { get; private set; }

    [Tooltip("Los sets que el guion puede cargar (prefabs de Assets/Sets)")]
    [SerializeField] private List<SetEscena> prefabsSets = new List<SetEscena>();
    [Tooltip("Crear todos los sets al iniciar, apagados, para que cambiar de set no dé tirones")]
    [SerializeField] private bool precargar = true;
    [Tooltip("Opcional: set que se carga al dar Play sin esperar al guion")]
    [SerializeField] private string setInicial = "";
    [Tooltip("Pone la Main Camera en el punto de descanso del set. Apagar cuando la cámara la maneje Cinemachine.")]
    [SerializeField] private bool moverCamaraPrincipal = true;

    public SetEscena SetActual { get; private set; }
    public event Action<SetEscena> OnSetCambiado;

    private readonly Dictionary<string, SetEscena> prefabsPorId = new Dictionary<string, SetEscena>();
    private readonly Dictionary<string, SetEscena> instancias = new Dictionary<string, SetEscena>();
    private Transform contenedor;

    public IEnumerable<string> IdsDisponibles => prefabsPorId.Keys;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
            Debug.LogWarning("[Sets] Hay más de un GestorSets en la escena; se usa el último.");
        Instancia = this;

        contenedor = new GameObject("Sets (cargados)").transform;
        contenedor.SetParent(transform, false);

        IndexarPrefabs();

        if (precargar)
            foreach (string id in prefabsPorId.Keys.ToList())
                ObtenerInstancia(id);
    }

    private void Start()
    {
        if (!string.IsNullOrWhiteSpace(setInicial))
            CargarSet(setInicial);
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void IndexarPrefabs()
    {
        prefabsPorId.Clear();
        foreach (SetEscena prefab in prefabsSets)
        {
            if (prefab == null) continue;
            if (prefab.EsPlantilla) continue; // la plantilla no se usa en el juego
            string id = prefab.Id;
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning($"[Sets] El prefab '{prefab.name}' no tiene ID en su SetEscena.");
                continue;
            }
            if (prefabsPorId.ContainsKey(id))
            {
                Debug.LogWarning($"[Sets] Hay dos sets con el ID '{id}' ({prefabsPorId[id].name} y {prefab.name}). Se usa el primero.");
                continue;
            }
            prefabsPorId[id] = prefab;
        }
    }

    // ----------------------------------------------------
    // CARGAR / DESCARGAR
    // ----------------------------------------------------
    // Regresa true si el set quedó cargado.
    public bool CargarSet(string idCrudo)
    {
        string id = SetEscena.NormalizarId(idCrudo);

        if (!prefabsPorId.ContainsKey(id))
        {
            string disponibles = prefabsPorId.Count > 0 ? string.Join(", ", prefabsPorId.Keys) : "ninguno";
            Debug.LogWarning($"[Sets] No existe el set '{idCrudo}'. Sets disponibles: {disponibles}. " +
                             "Se queda el set actual.");
            return false;
        }

        if (SetActual != null && SetActual.Id == id) return true; // ya estaba

        SetEscena nuevo = ObtenerInstancia(id);
        SetEscena anterior = SetActual;

        // Primero se prende el nuevo y luego se apaga el anterior, en el mismo cuadro
        nuevo.gameObject.SetActive(true);
        SetActual = nuevo;
        if (moverCamaraPrincipal) ColocarCamara(nuevo);

        if (anterior != null)
        {
            anterior.gameObject.SetActive(false);
            if (!precargar) DescartarInstancia(anterior);
        }

        OnSetCambiado?.Invoke(nuevo);
        return true;
    }

    public void Descargar()
    {
        if (SetActual == null) return;
        SetEscena anterior = SetActual;
        SetActual = null;
        anterior.gameObject.SetActive(false);
        if (!precargar) DescartarInstancia(anterior);
        OnSetCambiado?.Invoke(null);
    }

    private SetEscena ObtenerInstancia(string id)
    {
        if (instancias.TryGetValue(id, out SetEscena existente) && existente != null)
            return existente;

        // Se crea prendido para que SetCapas genere sus capas una vez,
        // y se apaga en el mismo cuadro (no llega a dibujarse).
        SetEscena instancia = Instantiate(prefabsPorId[id], contenedor);
        instancia.name = prefabsPorId[id].name;
        instancia.gameObject.SetActive(false);
        instancias[id] = instancia;
        return instancia;
    }

    private void DescartarInstancia(SetEscena set)
    {
        instancias.Remove(set.Id);
        Destroy(set.gameObject);
    }

    // Sin Cinemachine: la Main Camera va al punto de descanso del set
    private void ColocarCamara(SetEscena set)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[Sets] No hay Main Camera en la escena (la cámara debe tener la etiqueta MainCamera).");
            return;
        }
        cam.orthographic = false;
        cam.transform.SetPositionAndRotation(set.PosicionCamara, Quaternion.identity);
        SetCapas capas = set.Capas;
        if (capas != null) cam.fieldOfView = capas.campoDeVision;
    }

#if UNITY_EDITOR
    // Lo usa el menú BLCKLGN > Sets para llenar la lista
    public void AsignarPrefabs(List<SetEscena> lista)
    {
        prefabsSets = lista;
    }
#endif
}
