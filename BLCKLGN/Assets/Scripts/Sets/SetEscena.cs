using UnityEngine;

// =====================================================
// SetEscena — BLCKLGN
// Sprint 2, tarjeta "Sistema de sets 2.5D".
//
// Va en la raíz de cada prefab de set (junto con SetCapas).
// Le da al set su ID para el guion (#set tv) y sabe dónde están
// sus puntos para personajes y sus cámaras.
//
// Estructura de un prefab de set:
//   Set_TV                  SetEscena (id: tv) + SetCapas
//   ├── Capas (generado)    lo crea SetCapas al prenderse; no se edita ni se guarda
//   ├── Puntos              un objeto vacío por punto para personajes (marca los pies)
//   │   ├── izquierda
//   │   ├── centro
//   │   ├── derecha
//   │   └── fondo
//   └── Camaras             cámaras virtuales del set: CM_<Set>_<Plano>
//       └── CM_TV_General
//
// El ID es el nombre que se usa en el guion: minúsculas, sin "set_"
// (tv, mansion, van_pasillo). Coincide con la carpeta de arte set_<id>.
// =====================================================
[DisallowMultipleComponent]
public class SetEscena : MonoBehaviour
{
    public const string IdPlantilla = "plantilla";
    public const float AlturaPersonaje = 1.75f;

    [Tooltip("Nombre del set en el guion: #set tv. Minúsculas, sin acentos, sin 'set_'.")]
    [SerializeField] private string id = "nuevo";
    [Tooltip("Opcional: si está vacío se usa el hijo llamado 'Puntos'")]
    [SerializeField] private Transform puntos;
    [Tooltip("Opcional: si está vacío se usa el hijo llamado 'Camaras'")]
    [SerializeField] private Transform camaras;

    public string Id => NormalizarId(id);
    public bool EsPlantilla => Id == IdPlantilla;
    public SetCapas Capas => GetComponent<SetCapas>();
    public Transform Puntos => puntos != null ? puntos : transform.Find("Puntos");
    public Transform Camaras => camaras != null ? camaras : transform.Find("Camaras");

    // Punto de descanso de la cámara: la posición del set, mirando hacia +Z
    public Vector3 PosicionCamara => transform.position;

    // " Set_TV " -> "tv",  "set mansion" -> "mansion",  "Van Pasillo" -> "van_pasillo"
    public static string NormalizarId(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";
        string s = texto.Trim().ToLowerInvariant().Replace(' ', '_').Replace('-', '_');
        if (s.StartsWith("set_")) s = s.Substring(4);
        return s;
    }

    public Transform BuscarPunto(string nombre)
    {
        Transform contenedor = Puntos;
        if (contenedor == null || string.IsNullOrEmpty(nombre)) return null;
        string buscado = nombre.Trim().ToLowerInvariant();
        foreach (Transform p in contenedor)
            if (p.name.ToLowerInvariant() == buscado) return p;
        return null;
    }

    private void OnValidate()
    {
        string normal = NormalizarId(id);
        if (!string.IsNullOrEmpty(id) && normal != id)
            id = normal; // corrige "Set_TV" a "tv" en el Inspector
    }

    // Puntos para personajes: círculo en los pies y una línea de 1.75 m
    private void OnDrawGizmos()
    {
        Transform contenedor = Puntos;
        if (contenedor == null) return;
        Gizmos.color = new Color(1f, 0.55f, 0.1f);
        foreach (Transform p in contenedor)
        {
            Vector3 pies = p.position;
            Gizmos.DrawWireSphere(pies, 0.12f);
            Gizmos.DrawLine(pies, pies + Vector3.up * AlturaPersonaje);
        }
    }
}
