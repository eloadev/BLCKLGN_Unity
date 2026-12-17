using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// =====================================================
// TagHandler — BLCKLGN
// Paso 5.3: lee los tags de cada línea y los manda a quien corresponda.
//
// Cada tag viene como "clave: valor" (ej. "bg: set_tv").
// Este script separa la clave del valor y, según la clave,
// cambia el fondo, el personaje, el nombre, el sonido, etc.
//
// REGLA DE ASSETS: el nombre del archivo = el valor del tag.
//   #bg: set_tv            -> Assets/Art/Backgrounds/.../set_tv
//   #sprite: roses_botella -> Assets/Art/Characters/.../roses_botella
//                             (con un set 2.5D cargado, #sprite, #hide y #expr
//                              los maneja el PersonajesSet: ver ese script)
//   #expr: noah irritacion -> cambia la expresión (sin set: noah_irritacion en el Canvas)
//   #cam: close_alex       -> cambia de plano de cámara (ver PlanosCamara)
//   #pan / #zoom / #shake  -> movimientos de cámara (ver MovimientosCamara)
//   #cg: anomalia_cristal  -> Assets/Art/CG/.../anomalia_cristal
//   #sfx: aplausos_publico -> Assets/Audio/SFX/.../aplausos_publico
//   #amb: foro_zumbido     -> Assets/Audio/Ambience/.../foro_zumbido
//   #bgm: tema_final       -> Assets/Audio/Music/.../tema_final
// Los busca a través de la BibliotecaAssets.
// Si falta un archivo, sale un aviso amarillo en la consola (no truena).
// =====================================================
public class TagHandler : MonoBehaviour
{
    [Header("Assets")]
    [Tooltip("Arrastra aquí el archivo BibliotecaAssets")]
    [SerializeField] private BibliotecaAssets biblioteca;

    [Header("Diálogo")]
    [SerializeField] private TMP_Text textoNombre;
    [Tooltip("Opcional: el panel del nombre, para ocultarlo cuando nadie habla")]
    [SerializeField] private GameObject cajaNombre;
    [SerializeField] private TMP_Text textoDialogo;
    [Tooltip("Speakers que NO muestran caja de nombre (narración de Oliver)")]
    [SerializeField] private List<string> idsSinCajaDeNombre = new List<string> { "oliver_vo" };

    [Header("Imágenes")]
    [SerializeField] private Image fondo;
    [SerializeField] private TransitionManager transiciones;
    [SerializeField] private Image imagenCG;
    [Tooltip("Objeto con Horizontal Layout Group donde aparecen los personajes")]
    [SerializeField] private Transform contenedorPersonajes;

    [Header("Títulos")]
    [SerializeField] private TMP_Text tituloEscena;
    [SerializeField] private TMP_Text tituloActo;
    [SerializeField] private float tiempoVisibleTitulo = 2f;
    [SerializeField] private float duracionFade = 1.5f;

    [Header("Sets 2.5D")]
    [Tooltip("Opcional: si está vacío, se busca solo en la escena")]
    [SerializeField] private GestorSets gestorSets;
    [Tooltip("Opcional: si está vacío, se busca solo en la escena")]
    [SerializeField] private PersonajesSet personajesSet;
    [Tooltip("Opcional: si está vacío, se busca solo en la escena")]
    [SerializeField] private PlanosCamara planosCamara;
    [Tooltip("Opcional: si está vacío, se busca solo en la escena")]
    [SerializeField] private MovimientosCamara movimientosCamara;

    // Tags que todavía no se implementan aquí. Otros scripts se pueden
    // "suscribir" a estos eventos (cámara, efectos, transiciones, QTE).
    public event Action<string> OnCamara;
    public event Action<string> OnVFX;
    public event Action<string> OnTransicion;
    public event Action<Dictionary<string, string>> OnQTE; // paso 6

    // ID del speaker -> nombre que se ve en pantalla.
    // Los que terminan en _vo se muestran en itálica (voz en off).
    private static readonly Dictionary<string, string> nombres = new Dictionary<string, string>
    {
        { "oliver", "Oliver" },
        { "oliver_vo", "Oliver" },
        { "alex", "Alex" },
        { "bennedict", "Bennedict" },
        { "benny", "Bennedict" },
        { "noah", "Noah" },
        { "roses", "Roses" },
        { "presentador", "Presentador" },
        { "camarografo_vo", "Camarógrafo" },
        { "tecnico_os", "Técnico" },
        { "stiller", "Stiller" },
        { "asistente", "Asistente" },
        { "estudiante_1", "Estudiante 1" },
        { "estudiante_2", "Estudiante 2" },
        { "estudiante1", "Estudiante 1" },   // ids de la Guía de nombres
        { "estudiante2", "Estudiante 2" },
    };

    private readonly Dictionary<string, Image> personajesEnPantalla = new Dictionary<string, Image>();
    private readonly Dictionary<TMP_Text, Coroutine> fadesActivos = new Dictionary<TMP_Text, Coroutine>();
    private bool avisadoSinPersonajes;

    private void Awake()
    {
        if (biblioteca == null)
            Debug.LogError("[Tags] Falta asignar la BibliotecaAssets en el TagHandler.");

        if (imagenCG != null) imagenCG.gameObject.SetActive(false);
        if (tituloEscena != null) tituloEscena.gameObject.SetActive(false);
        if (tituloActo != null) tituloActo.gameObject.SetActive(false);
        LimpiarSpeaker();
    }

    // ----------------------------------------------------
    // PUNTO DE ENTRADA: el InkManager llama esto en cada línea.
    // Regresa cuántos segundos esperar (#wait), o 0.
    // ----------------------------------------------------
    public float ProcesarTags(List<string> tags)
    {
        LimpiarSpeaker(); // cada línea trae su propio #speaker

        float espera = 0f;
        Dictionary<string, string> datosQTE = null;

        // Quién habla en esta línea, antes que todo: así un personaje que entra
        // en la misma línea ya entra con el brillo que le toca
        string hablante = BuscarHablante(tags);
        if (personajesSet == null) personajesSet = FindFirstObjectByType<PersonajesSet>();
        if (personajesSet != null) personajesSet.Resaltar(hablante);

        foreach (string tag in tags)
        {
            Separar(tag, out string clave, out string valor);

            // Todos los tags que empiezan con "qte" se juntan para el QTEManager
            if (clave.StartsWith("qte"))
            {
                if (datosQTE == null) datosQTE = new Dictionary<string, string>();
                datosQTE[clave] = valor;
                continue;
            }

            switch (clave)
            {
                case "speaker":    PonerSpeaker(valor); break;
                case "bg":         CambiarFondo(valor); break;
                case "set":        CargarSet(valor); break;
                case "sprite":
                    if (EnModoSet()) personajesSet.ProcesarSprite(valor);
                    else MostrarPersonaje(valor);
                    break;
                case "hide":
                    if (EnModoSet()) personajesSet.ProcesarHide(valor);
                    else OcultarPersonaje(valor);
                    break;
                case "expr":
                    if (EnModoSet()) personajesSet.ProcesarExpr(valor);
                    else MostrarPersonaje(ExprComoNombre(valor));
                    break;
                case "cg":         MostrarCG(valor); break;
                case "title":      MostrarTitulo(tituloEscena, valor); break;
                case "act":        MostrarTitulo(tituloActo, valor); break;
                case "sfx":        TocarSFX(valor); break;
                case "amb":        CambiarAmbiente(valor); break;
                case "bgm":        CambiarMusica(valor); break;
                case "cut":        DetenerSonido(valor); break;
                case "wait":       espera = LeerNumero(valor, tag); break;
                case "cam":
                    // Con planos de cámara (Sprint 2), #cam cambia de plano; si no, se publica como antes
                    if (planosCamara == null) planosCamara = FindFirstObjectByType<PlanosCamara>();
                    if (planosCamara != null) planosCamara.CambiarPlano(valor);
                    else Reenviar(OnCamara, "cam", valor);
                    break;
                case "pan":        MoverCamara(clave, valor); break;
                case "zoom":       MoverCamara(clave, valor); break;
                case "shake":      MoverCamara(clave, valor); break;
                case "vfx":        Reenviar(OnVFX, "vfx", valor); break;
                case "transition": Reenviar(OnTransicion, "transition", valor); break;
                default:
                    Debug.LogWarning($"[Tags] Tag desconocido: '#{tag}'. ¿Está mal escrito?");
                    break;
            }
        }

        // Ya entraron y salieron los de esta línea: resaltar a quien habla
        if (personajesSet != null) personajesSet.Resaltar(hablante);

        if (datosQTE != null)
        {
            if (OnQTE != null) OnQTE.Invoke(datosQTE);
            else Debug.Log("[Tags] QTE detectado (se implementa en el paso 6): " + string.Join(", ", datosQTE));
        }

        if (transiciones != null) transiciones.LimpiarPendiente();
        return espera;
    }

    // Acepta los dos formatos:
    //   "bg: set_tv"  ->  clave = "bg", valor = "set_tv"
    //   "set tv"      ->  clave = "set", valor = "tv"   (formato de la Guía de nombres)
    // Corta en lo PRIMERO que aparezca, ':' o espacio, para que
    // "title: 1.1: La entrevista" y "title 1.1: La entrevista" funcionen.
    private void Separar(string tag, out string clave, out string valor)
    {
        tag = tag.Trim();
        int dosPuntos = tag.IndexOf(':');
        int espacio = tag.IndexOf(' ');
        int i = dosPuntos < 0 ? espacio : (espacio < 0 ? dosPuntos : Mathf.Min(dosPuntos, espacio));
        if (i < 0)
        {
            clave = tag.ToLower();
            valor = "";
            return;
        }
        clave = tag.Substring(0, i).Trim().ToLower();
        valor = tag.Substring(i + 1).Trim();
        // "set : tv" o "set  tv": quitar un ':' que haya quedado al inicio del valor
        if (valor.StartsWith(":")) valor = valor.Substring(1).Trim();
    }

    // El valor del #speaker de la línea, o null si es narración
    private string BuscarHablante(List<string> tags)
    {
        foreach (string tag in tags)
        {
            Separar(tag, out string clave, out string valor);
            if (clave == "speaker") return valor;
        }
        return null;
    }

    // ----------------------------------------------------
    // NOMBRE / SPEAKER
    // ----------------------------------------------------
    private void PonerSpeaker(string id)
    {
        if (!nombres.TryGetValue(id, out string nombre))
        {
            Debug.LogWarning($"[Tags] Speaker '{id}' no está en la tabla de nombres del TagHandler.");
            nombre = id;
        }

        // La voz en off (_vo) siempre va en itálica
        textoDialogo.fontStyle = id.EndsWith("_vo") ? FontStyles.Italic : FontStyles.Normal;

        // Tarjeta "Caja de texto": cuando narra Oliver no aparece caja de nombre
        if (idsSinCajaDeNombre.Contains(id)) return; // se queda oculta (LimpiarSpeaker ya la ocultó)

        textoNombre.text = nombre;
        if (cajaNombre != null) cajaNombre.SetActive(true);
    }

    private void LimpiarSpeaker()
    {
        if (textoNombre != null) textoNombre.text = "";
        if (cajaNombre != null) cajaNombre.SetActive(false);
        if (textoDialogo != null) textoDialogo.fontStyle = FontStyles.Normal;
    }

    // ----------------------------------------------------
    // IMÁGENES
    // ----------------------------------------------------
    private void CambiarFondo(string id)
    {
        Sprite s = biblioteca.Fondo(id);
        if (s != null)
        {
            if (transiciones != null) transiciones.PonerFondo(s);
            else fondo.sprite = s;
        }
        // Un fondo plano vuelve a tapar al set 2.5D
        fondo.gameObject.SetActive(true);
    }

    // ----------------------------------------------------
    // SETS 2.5D (Sprint 2, tarjeta "Sistema de sets 2.5D")
    // ----------------------------------------------------
    private void CargarSet(string id)
    {
        if (gestorSets == null) gestorSets = FindFirstObjectByType<GestorSets>();
        if (gestorSets == null)
        {
            Debug.LogWarning($"[Tags] #set: {id} — no hay GestorSets en la escena. " +
                             "Usa BLCKLGN > Sets > Agregar sistemas 2.5D a la escena abierta.");
            return;
        }

        bool cargado = false;
        if (transiciones != null) transiciones.CambiarConDisolver(() => cargado = gestorSets.CargarSet(id));
        else cargado = gestorSets.CargarSet(id);

        // El Fondo del Canvas se dibuja encima de todo: con un set cargado se oculta
        if (cargado && fondo != null) fondo.gameObject.SetActive(false);
    }

    // #pan, #zoom y #shake (Sprint 2, movimientos de cámara)
    private void MoverCamara(string clave, string valor)
    {
        if (movimientosCamara == null) movimientosCamara = FindFirstObjectByType<MovimientosCamara>();
        if (movimientosCamara == null)
        {
            Debug.LogWarning($"[Tags] #{clave}: {valor} — no hay MovimientosCamara en la escena. " +
                             "Usa BLCKLGN > Sets > Agregar sistemas 2.5D a la escena abierta.");
            return;
        }
        if (clave == "pan") movimientosCamara.Panear(valor);
        else if (clave == "zoom") movimientosCamara.Zoom(valor);
        else movimientosCamara.Temblar(valor);
    }

    // Hay un set 2.5D a la vista (cargado y sin un #bg encima):
    // los personajes van dentro del set y no en el Canvas
    private bool EnModoSet()
    {
        if (gestorSets == null) gestorSets = FindFirstObjectByType<GestorSets>();
        if (gestorSets == null || gestorSets.SetActual == null) return false;
        if (fondo != null && fondo.gameObject.activeSelf) return false;
        if (personajesSet == null) personajesSet = FindFirstObjectByType<PersonajesSet>();
        if (personajesSet == null)
        {
            if (avisadoSinPersonajes) return false;
            avisadoSinPersonajes = true;
            Debug.LogWarning("[Tags] Hay un set cargado pero no hay PersonajesSet en la escena: " +
                             "los personajes van al Canvas. Usa BLCKLGN > Sets > Agregar sistemas 2.5D a la escena abierta.");
            return false;
        }
        return true;
    }

    private void MostrarCG(string id)
    {
        if (id == "ocultar")
        {
            imagenCG.gameObject.SetActive(false);
            return;
        }
        Sprite s = biblioteca.CG(id);
        if (s == null) return;
        imagenCG.sprite = s;
        imagenCG.gameObject.SetActive(true);
    }

    // "roses_botella" -> personaje "roses", expresión "botella".
    // Si Roses ya está en pantalla, solo cambia su imagen.
    private void MostrarPersonaje(string id)
    {
        string personaje = id.Split('_')[0];
        Sprite s = biblioteca.Personaje(id);
        if (s == null) return;

        if (!personajesEnPantalla.TryGetValue(personaje, out Image img))
        {
            GameObject go = new GameObject(personaje, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(contenedorPersonajes, false);
            img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false; // para que no bloquee el clic de avanzar
            personajesEnPantalla[personaje] = img;
        }
        img.sprite = s;
    }

    // Sin set: "#expr: noah irritacion" muestra noah_irritacion en el Canvas, como #sprite
    private static string ExprComoNombre(string valor)
    {
        string[] partes = valor.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        string nombre = string.Join("_", partes).ToLowerInvariant();
        return nombre.StartsWith("chr_") ? nombre.Substring(4) : nombre;
    }

    // "#hide: alex" quita a Alex.  "#hide: todos" limpia la pantalla.
    private void OcultarPersonaje(string personaje)
    {
        if (personaje == "todos")
        {
            foreach (Image img in personajesEnPantalla.Values) Destroy(img.gameObject);
            personajesEnPantalla.Clear();
            return;
        }
        if (personajesEnPantalla.TryGetValue(personaje, out Image imagen))
        {
            Destroy(imagen.gameObject);
            personajesEnPantalla.Remove(personaje);
        }
    }

    // ----------------------------------------------------
    // TÍTULOS (aparece, se queda un rato y se desvanece)
    // ----------------------------------------------------
    private void MostrarTitulo(TMP_Text texto, string contenido)
    {
        if (texto == null) return;
        if (fadesActivos.TryGetValue(texto, out Coroutine anterior) && anterior != null)
            StopCoroutine(anterior);
        fadesActivos[texto] = StartCoroutine(TituloConFade(texto, contenido));
    }

    private IEnumerator TituloConFade(TMP_Text texto, string contenido)
    {
        texto.text = contenido;
        texto.alpha = 1f;
        texto.gameObject.SetActive(true);

        yield return new WaitForSeconds(tiempoVisibleTitulo);

        float t = 0f;
        while (t < duracionFade)
        {
            t += Time.deltaTime;
            texto.alpha = 1f - (t / duracionFade);
            yield return null;
        }
        texto.gameObject.SetActive(false);
    }

    // ----------------------------------------------------
    // AUDIO
    // ----------------------------------------------------
    // Si falta el AudioManager en la escena, avisa en vez de tronar
    private bool HayAudio()
    {
        if (AudioManager.Instance != null) return true;
        Debug.LogWarning("[Tags] No hay AudioManager en la escena: no se reproduce el sonido.");
        return false;
    }

    // "tema_final, 3" -> id = "tema_final", fade = 3, devuelve true
    // "tema_final"    -> id = "tema_final", fade = 0, devuelve false
    private bool LeerIdYFade(string valor, out string id, out float fade)
    {
        int i = valor.IndexOf(',');
        if (i < 0)
        {
            id = valor.Trim();
            fade = 0f;
            return false;
        }
        id = valor.Substring(0, i).Trim();
        fade = LeerNumero(valor.Substring(i + 1).Trim(), valor);
        return true;
    }

    private void TocarSFX(string id)
    {
        if (!HayAudio()) return;
        if (id == "stop")
        {
            AudioManager.Instance.DetenerSFX();
            return;
        }
        AudioClip clip = biblioteca.SFX(id);
        if (clip != null) AudioManager.Instance.ReproducirSFX(clip);
    }

    // Música y ambiente se repiten en loop y cambian con fade.
    // "#bgm: stop" y "#amb: stop" los detienen.
    private void CambiarMusica(string valor)
    {
        if (!HayAudio()) return;

        bool hayFade = LeerIdYFade(valor, out string id, out float fade);

        if (id == "stop")
        {
            if (hayFade) AudioManager.Instance.DetenerMusica(fade);
            else AudioManager.Instance.DetenerMusica();
            return;
        }

        AudioClip clip = biblioteca.Musica(id);
        if (clip == null) return;

        if (hayFade) AudioManager.Instance.ReproducirMusica(clip, fade);
        else AudioManager.Instance.ReproducirMusica(clip);
    }

    private void CambiarAmbiente(string id)
    {
        if (!HayAudio()) return;
        if (id == "stop")
        {
            AudioManager.Instance.DetenerAmbiente();
            return;
        }
        AudioClip clip = biblioteca.Ambiente(id);
        if (clip != null) AudioManager.Instance.ReproducirAmbiente(clip);
    }

    private void DetenerSonido(string id)
    {
        if (!HayAudio()) return;
        if (id == "all")
        {
            AudioManager.Instance.DetenerTodo();
        }
    }

    // ----------------------------------------------------
    // UTILIDADES
    // ----------------------------------------------------
    // InvariantCulture: "3.5" se lee igual en cualquier computadora
    private float LeerNumero(string valor, string tag)
    {
        if (float.TryParse(valor, NumberStyles.Float, CultureInfo.InvariantCulture, out float n))
            return n;
        Debug.LogWarning($"[Tags] '#{tag}' no tiene un número válido.");
        return 0f;
    }

    private void Reenviar(Action<string> evento, string clave, string valor)
    {
        if (evento != null) evento.Invoke(valor);
        else Debug.Log($"[Tags] #{clave}: {valor} (pendiente: nadie lo escucha todavía)");
    }
}
