using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// =====================================================
// PersonajesSet — BLCKLGN
// Sprint 2, tarjetas "Personajes dentro del set" y
// "Expresiones y cambios de ánimo".
//
// Pone a los personajes DENTRO del set 2.5D cargado: entran, salen y
// se colocan en los puntos del set (Puntos > izquierda, centro...),
// a distinta profundidad. Quien habla se ve normal y los demás se
// oscurecen.
//
// Lo usa el TagHandler cuando hay un set cargado:
//   #sprite: alex izquierda    entra en el punto 'izquierda' (o camina ahí si ya estaba)
//   #sprite: alex              entra en el primer punto libre
//   #sprite: alex_burla        entra en un punto libre con el sprite chr_alex_burla,
//                              o, si ya está, cambia a ese sprite
//   #sprite: alex salir        sale con fade
//   #sprite: roses izquierda burla   entra en 'izquierda' ya con burla
//   #sprite: roses burla       si 'burla' no es un punto pero sí una expresión, es expresión
//   #hide: alex  ·  #hide: todos
//   #expr: noah irritacion     cambia a chr_noah_irritacion sin parpadear ni brincar
//   #expr: noah_irritacion · #expr: chr_noah_irritacion   igual (el nombre del archivo)
//
// Se agrega a la escena con BLCKLGN > Sets > Agregar sistemas 2.5D
// a la escena abierta (va en el mismo objeto que el GestorSets).
// =====================================================
public class PersonajesSet : MonoBehaviour
{
    public static PersonajesSet Instancia { get; private set; }

    [Header("Referencias")]
    [Tooltip("La misma BibliotecaAssets del TagHandler (de ahí salen los sprites chr_)")]
    [SerializeField] private BibliotecaAssets biblioteca;
    [Tooltip("Opcional: si está vacío, se busca solo en la escena")]
    [SerializeField] private GestorSets gestorSets;

    [Header("Personajes")]
    [Tooltip("Altura del personaje en metros = alto del lienzo del sprite")]
    [Min(0.1f)] [SerializeField] private float alturaMetros = SetEscena.AlturaPersonaje;
    [Tooltip("Segundos del fade al entrar y salir")]
    [Min(0f)] [SerializeField] private float duracionFade = 0.25f;
    [Tooltip("Segundos para caminar de un punto a otro")]
    [Min(0f)] [SerializeField] private float duracionMovimiento = 0.4f;

    [Header("Expresiones")]
    [Tooltip("Segundos en que la expresión anterior se desvanece encima de la nueva (0 = cambio instantáneo)")]
    [Min(0f)] [SerializeField] private float duracionCambioExpresion = 0.12f;

    [Header("Quién habla")]
    [Tooltip("Brillo de los que no hablan (1 = normal, 0 = negro)")]
    [Range(0f, 1f)] [SerializeField] private float brilloOscurecido = 0.45f;
    [Tooltip("Segundos que tarda en cambiar el brillo")]
    [Min(0f)] [SerializeField] private float duracionResaltado = 0.15f;

    [Header("Puntos")]
    [Tooltip("Orden en que se ocupan los puntos cuando el guion no dice cuál (#sprite: alex). " +
             "Después se usan los demás puntos del set.")]
    [SerializeField] private List<string> ordenPuntosLibres = new List<string> { "centro", "izquierda", "derecha", "fondo" };

    private readonly Dictionary<string, PersonajeEnSet> enEscena = new Dictionary<string, PersonajeEnSet>();
    private readonly HashSet<string> avisadosSinArte = new HashSet<string>();
    private readonly HashSet<string> avisadosFueraDeGuia = new HashSet<string>();

    // Expresiones mínimas de la Guía de nombres. Mientras un personaje no tiene arte,
    // el #expr se revisa contra esta lista, así los errores del guion salen desde ahora.
    // Si la Guía cambia, actualizar aquí.
    private static readonly Dictionary<string, string[]> expresionesGuia = new Dictionary<string, string[]>
    {
        { "oliver",      new[] { "neutral", "frustracion", "enojo", "desconcierto", "decaimiento", "terror" } },
        { "alex",        new[] { "neutral", "enojo", "burla", "vacio", "fumando" } },
        { "benny",       new[] { "neutral", "burla", "seriedad", "reto", "dormido", "enojo" } },
        { "noah",        new[] { "neutral", "burla", "irritacion", "dormido" } },
        { "roses",       new[] { "neutral", "risa", "burla", "cinismo", "seguridad" } },
        { "presentador", new[] { "sonrisa", "nervios", "sorpresa", "incredulidad" } },
        { "stiller",     new[] { "cinismo", "burla", "enojo", "dolor" } },
        { "asistente",   new[] { "neutral", "llanto" } },
        { "estudiante1", new[] { "neutral", "burla", "seriedad" } },
        { "estudiante2", new[] { "neutral", "burla", "seriedad" } },
    };
    private SetEscena setDeLosPersonajes;
    private string hablante; // null = narración (nadie se oscurece)

    // ----------------------------------------------------
    // INICIO
    // ----------------------------------------------------
    private void Awake()
    {
        if (Instancia != null && Instancia != this)
            Debug.LogWarning("[Personajes] Hay más de un PersonajesSet en la escena; se usa el último.");
        Instancia = this;

        if (biblioteca == null)
            Debug.LogWarning("[Personajes] Falta asignar la BibliotecaAssets en el PersonajesSet: todos saldrán como silueta.");

        if (gestorSets == null) gestorSets = FindFirstObjectByType<GestorSets>();
        if (gestorSets != null) gestorSets.OnSetCambiado += AlCambiarSet;
    }

    private void OnDestroy()
    {
        if (gestorSets != null) gestorSets.OnSetCambiado -= AlCambiarSet;
        if (Instancia == this) Instancia = null;
    }

    // Al cambiar de set, los personajes del set anterior se quitan
    private void AlCambiarSet(SetEscena nuevo)
    {
        QuitarTodosAlInstante();
        setDeLosPersonajes = nuevo;
    }

    // ----------------------------------------------------
    // IDS
    // ----------------------------------------------------
    // "Alex" -> "alex", "chr_noah" -> "noah", "bennedict" -> "benny" (id de la Guía de nombres)
    public static string NormalizarId(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return "";
        string s = id.Trim().ToLowerInvariant();
        if (s.StartsWith("chr_")) s = s.Substring(4);
        if (s == "bennedict") s = "benny";
        return s;
    }

    // Sin id, oliver_vo, camarografo_vo, tecnico_os... = narración o voz fuera de cuadro
    public static bool EsNarracion(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return true;
        string s = id.Trim().ToLowerInvariant();
        return s.EndsWith("_vo") || s.EndsWith("_os");
    }

    // "presentador_de_pie" -> id "presentador", expresión "de_pie"
    private static void SepararIdExpresion(string texto, out string id, out string expresion)
    {
        string s = texto.Trim().ToLowerInvariant();
        if (s.StartsWith("chr_")) s = s.Substring(4);
        int guion = s.IndexOf('_');
        if (guion < 0) { id = NormalizarId(s); expresion = null; return; }
        id = NormalizarId(s.Substring(0, guion));
        expresion = s.Substring(guion + 1);
        if (expresion.Length == 0) expresion = null;
    }

    public bool EstaEnEscena(string id) => enEscena.ContainsKey(NormalizarId(id));

    // ----------------------------------------------------
    // #sprite
    // ----------------------------------------------------
    public void ProcesarSprite(string valor)
    {
        string[] partes = valor.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (partes.Length == 0)
        {
            Debug.LogWarning("[Personajes] #sprite vacío. Ejemplo: #sprite: alex izquierda");
            return;
        }

        SetEscena set = SetActual();
        SepararIdExpresion(partes[0], out string id, out string expresion);
        if (set == null)
        {
            Debug.LogWarning($"[Personajes] '{id}' no puede entrar: no hay un set cargado. Pon un #set antes.");
            return;
        }

        // Lo que sigue al personaje: 'salir', un punto del set y/o una expresión, en cualquier orden.
        // Una palabra que no es punto pero sí expresión conocida se toma como expresión.
        string punto = null;
        bool salir = false;
        for (int i = 1; i < partes.Length; i++)
        {
            string p = partes[i].ToLowerInvariant();
            if (p == "salir") salir = true;
            else if (punto == null && (set.BuscarPunto(p) != null || !EsExpresionConocida(id, p))) punto = p;
            else if (expresion == null) expresion = p;
            else Debug.LogWarning($"[Personajes] #sprite: {valor} — sobra '{partes[i]}'. " +
                                  "El formato es #sprite: personaje punto expresión.");
        }

        if (salir)
        {
            Sacar(id);
            return;
        }

        // Ya está en escena: cambia de expresión y/o camina a otro punto
        if (enEscena.TryGetValue(id, out PersonajeEnSet presente) && presente != null)
        {
            if (expresion != null) CambiarExpresion(presente, expresion);
            if (punto != null)
            {
                Transform destinoPresente = BuscarPuntoConAviso(set, punto, id);
                if (destinoPresente != null && destinoPresente != presente.Punto)
                {
                    AvisarSiOcupado(destinoPresente, id);
                    presente.MoverA(destinoPresente, duracionMovimiento);
                }
            }
            return;
        }

        // Entra
        Transform destino;
        if (punto != null)
        {
            destino = BuscarPuntoConAviso(set, punto, id);
            if (destino == null) return;
            AvisarSiOcupado(destino, id);
        }
        else
        {
            destino = PrimerPuntoLibre(set);
            if (destino == null)
            {
                Debug.LogWarning($"[Personajes] No hay puntos libres en el set '{set.Id}' para '{id}'. " +
                                 "Di el punto en el #sprite o agrega puntos al set.");
                return;
            }
        }

        // Con expresión: esa; si no existe (ya avisó), entra con su sprite de siempre
        Sprite sprite = null;
        bool esPlaceholder = false;
        string expresionFinal = expresion;
        if (expresion != null) sprite = SpriteDeExpresion(id, expresion, out esPlaceholder);
        if (sprite == null)
        {
            sprite = SpritePorDefecto(id, out esPlaceholder);
            expresionFinal = null;
        }

        enEscena[id] = PersonajeEnSet.Crear(id, set.transform, destino, sprite, esPlaceholder, expresionFinal,
                                             alturaMetros, duracionFade, duracionResaltado, BrilloPara(id));
        AplicarResaltado(); // si el que entra es quien habla, los demás se oscurecen
    }

    // ----------------------------------------------------
    // #expr
    // ----------------------------------------------------
    // "noah irritacion", "noah_irritacion" o "chr_noah_irritacion"
    public void ProcesarExpr(string valor)
    {
        string[] partes = valor.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        string id = null, expresion = null;
        if (partes.Length == 1) SepararIdExpresion(partes[0], out id, out expresion);
        else if (partes.Length >= 2)
        {
            id = NormalizarId(partes[0]);
            expresion = partes[1].ToLowerInvariant();
            if (partes.Length > 2)
                Debug.LogWarning($"[Personajes] #expr: {valor} — sobra '{string.Join(" ", partes.Skip(2))}'.");
        }

        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(expresion))
        {
            Debug.LogWarning($"[Personajes] #expr: '{valor}' no dice personaje y expresión. Ejemplo: #expr: noah irritacion");
            return;
        }

        SetActual(); // si cambió el set, limpia a los del set anterior
        if (!enEscena.TryGetValue(id, out PersonajeEnSet personaje) || personaje == null)
        {
            Debug.LogWarning($"[Personajes] #expr: '{id}' no está en escena. Mételo primero con #sprite: {id}");
            return;
        }
        CambiarExpresion(personaje, expresion);
    }

    // ----------------------------------------------------
    // #hide
    // ----------------------------------------------------
    public void ProcesarHide(string valor)
    {
        string[] ids = valor.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (ids.Length == 0)
        {
            Debug.LogWarning("[Personajes] #hide vacío. Ejemplo: #hide: alex  ·  #hide: todos");
            return;
        }
        foreach (string id in ids) Sacar(NormalizarId(id));
    }

    private void Sacar(string id)
    {
        if (id == "todos")
        {
            foreach (PersonajeEnSet p in enEscena.Values) if (p != null) p.Salir();
            enEscena.Clear();
            AplicarResaltado();
            return;
        }
        if (enEscena.TryGetValue(id, out PersonajeEnSet personaje) && personaje != null)
        {
            personaje.Salir();
            enEscena.Remove(id); // el punto queda libre aunque todavía se esté desvaneciendo
            AplicarResaltado();
            return;
        }
        Debug.LogWarning($"[Personajes] '{id}' no está en escena; no se puede sacar.");
    }

    // ----------------------------------------------------
    // QUIÉN HABLA
    // ----------------------------------------------------
    // Lo llama el TagHandler en cada línea con el #speaker (o null si nadie habla)
    public void Resaltar(string idHablante)
    {
        hablante = EsNarracion(idHablante) ? null : NormalizarId(idHablante);
        AplicarResaltado();
    }

    private float BrilloPara(string id)
    {
        // Narración, o habla alguien que no está en escena: nadie se oscurece
        if (hablante == null || !enEscena.ContainsKey(hablante)) return 1f;
        return id == hablante ? 1f : brilloOscurecido;
    }

    private void AplicarResaltado()
    {
        foreach (var par in enEscena)
            if (par.Value != null) par.Value.Resaltar(BrilloPara(par.Key));
    }

    // ----------------------------------------------------
    // SPRITES Y EXPRESIONES
    // ----------------------------------------------------
    // Sin expresión: chr_<id>_neutral, o el primero del personaje. Sin arte: silueta.
    private Sprite SpritePorDefecto(string id, out bool esPlaceholder)
    {
        Sprite s = null;
        if (biblioteca != null)
        {
            s = BuscarExpresion(id, "neutral");
            if (s == null) s = biblioteca.PrimerSpriteDe(id);
        }
        if (s != null)
        {
            esPlaceholder = false;
            return s;
        }
        AvisarSinArte(id);
        esPlaceholder = true;
        return Placeholders.Silueta(id);
    }

    // El sprite de una expresión, o null si no se puede (y avisa por qué).
    //   - Si el personaje ya tiene arte: tiene que existir chr_<id>_<expresion>.
    //   - Si todavía no tiene arte: la expresión tiene que estar en la Guía de nombres,
    //     y se usa la silueta con esa expresión.
    private Sprite SpriteDeExpresion(string id, string expresion, out bool esPlaceholder)
    {
        esPlaceholder = false;
        if (biblioteca != null)
        {
            Sprite s = BuscarExpresion(id, expresion);
            if (s != null) return s;
            if (biblioteca.PrimerSpriteDe(id) != null)
            {
                Debug.LogWarning($"[Personajes] No existe la expresión '{expresion}' de '{id}': " +
                                 $"no encontré chr_{id}_{expresion} en Assets/Art/Characters.");
                return null;
            }
        }

        if (!EstaEnGuia(id, expresion))
        {
            if (avisadosFueraDeGuia.Add(id + "|" + expresion))
                Debug.LogWarning($"[Personajes] La expresión '{expresion}' de '{id}' no está en la Guía de nombres " +
                                 $"({string.Join(", ", expresionesGuia[id])}). Corrige el guion o agrégala a la Guía.");
            return null;
        }
        AvisarSinArte(id);
        esPlaceholder = true;
        return Placeholders.Silueta(id, expresion);
    }

    private void CambiarExpresion(PersonajeEnSet personaje, string expresion)
    {
        if (personaje.Expresion == expresion) return; // ya tiene esa cara
        Sprite s = SpriteDeExpresion(personaje.Id, expresion, out bool esPlaceholder);
        if (s == null) return; // ya avisó; se queda como estaba
        personaje.CambiarSprite(s, esPlaceholder, expresion, duracionCambioExpresion);
    }

    private Sprite BuscarExpresion(string id, string expresion)
    {
        if (biblioteca == null) return null;
        Sprite s = biblioteca.PersonajeSinAviso($"chr_{id}_{expresion}");
        if (s == null) s = biblioteca.PersonajeSinAviso($"{id}_{expresion}"); // formato anterior
        return s;
    }

    // Personajes que no están en la tabla (extras) aceptan cualquier expresión
    private static bool EstaEnGuia(string id, string expresion)
    {
        return !expresionesGuia.TryGetValue(id, out string[] lista) || Array.IndexOf(lista, expresion) >= 0;
    }

    // Para #sprite: roses burla — ¿'burla' es una expresión de Roses?
    private bool EsExpresionConocida(string id, string palabra)
    {
        if (BuscarExpresion(id, palabra) != null) return true;
        return expresionesGuia.TryGetValue(id, out string[] lista) && Array.IndexOf(lista, palabra) >= 0;
    }

    private void AvisarSinArte(string id)
    {
        if (avisadosSinArte.Add(id))
            Debug.LogWarning($"[Personajes] Todavía no hay arte de '{id}' en Assets/Art/Characters " +
                             $"(se busca chr_{id}_neutral). Se usa una silueta de color.");
    }

    // ----------------------------------------------------
    // PUNTOS
    // ----------------------------------------------------
    private Transform BuscarPuntoConAviso(SetEscena set, string nombre, string id)
    {
        Transform punto = set.BuscarPunto(nombre);
        if (punto == null)
        {
            Debug.LogWarning($"[Personajes] El set '{set.Id}' no tiene el punto '{nombre}' (para '{id}'). " +
                             $"Puntos: {string.Join(", ", NombresPuntos(set))}.");
        }
        return punto;
    }

    private void AvisarSiOcupado(Transform punto, string id)
    {
        foreach (var par in enEscena)
        {
            if (par.Key == id || par.Value == null) continue;
            if (par.Value.Punto == punto)
            {
                Debug.LogWarning($"[Personajes] '{id}' va al punto '{punto.name}', donde ya está '{par.Key}'. " +
                                 "Saca o mueve a uno antes.");
                return;
            }
        }
    }

    private Transform PrimerPuntoLibre(SetEscena set)
    {
        var ocupados = new HashSet<Transform>(enEscena.Values.Where(p => p != null).Select(p => p.Punto));

        foreach (string nombre in ordenPuntosLibres)
        {
            Transform p = set.BuscarPunto(nombre);
            if (p != null && !ocupados.Contains(p)) return p;
        }
        // Los puntos "entrada..." (fuera de cuadro) solo se usan si el guion los pide
        Transform contenedor = set.Puntos;
        if (contenedor != null)
            foreach (Transform p in contenedor)
                if (!ocupados.Contains(p) && !p.name.StartsWith("entrada")) return p;
        return null;
    }

    private static IEnumerable<string> NombresPuntos(SetEscena set)
    {
        Transform contenedor = set.Puntos;
        if (contenedor == null) yield break;
        foreach (Transform p in contenedor) yield return p.name;
    }

    // ----------------------------------------------------
    // UTILIDADES
    // ----------------------------------------------------
    private SetEscena SetActual()
    {
        if (gestorSets == null)
        {
            gestorSets = FindFirstObjectByType<GestorSets>();
            if (gestorSets != null) gestorSets.OnSetCambiado += AlCambiarSet;
        }
        SetEscena set = gestorSets != null ? gestorSets.SetActual : null;
        if (set != null && set != setDeLosPersonajes)
        {
            QuitarTodosAlInstante();
            setDeLosPersonajes = set;
        }
        return set;
    }

    private void QuitarTodosAlInstante()
    {
        // Incluye a los que se estaban desvaneciendo
        if (setDeLosPersonajes != null)
            foreach (PersonajeEnSet p in setDeLosPersonajes.GetComponentsInChildren<PersonajeEnSet>(true))
                Destroy(p.gameObject);
        foreach (PersonajeEnSet p in enEscena.Values)
            if (p != null) Destroy(p.gameObject);
        enEscena.Clear();
    }

#if UNITY_EDITOR
    // Lo usa el menú BLCKLGN > Sets
    public void AsignarReferencias(BibliotecaAssets b, GestorSets g)
    {
        if (b != null) biblioteca = b;
        if (g != null) gestorSets = g;
    }
#endif
}
