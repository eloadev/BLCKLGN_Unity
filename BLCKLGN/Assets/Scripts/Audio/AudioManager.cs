using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

// =====================================================
// AudioManager — BLCKLGN
// Sistema de audio con tres canales separados: música, efectos y ambiente.
//
// Este script SOLO reproduce audio. No lee tags ni busca archivos:
//   - El TagHandler lee los tags del guion (#sfx:, #bgm:, #amb:),
//     busca el clip en la BibliotecaAssets y se lo pasa a este script.
//   - Este script lo reproduce por el canal correcto y controla su volumen.
//
// Cada canal sale por su propio grupo del AudioMixer, así que cada
// uno tiene su volumen independiente (de 0 a 1).
//
// Uso desde otros scripts:
//   AudioManager.Instance.ReproducirSFX(clip);
//   AudioManager.Instance.ReproducirMusica(clip);
//   AudioManager.Instance.DetenerAmbiente();
//   AudioManager.Instance.PonerVolumenMusica(0.5f);
//
// Si falta algo en el Inspector, sale un error rojo en la consola.
// =====================================================
public class AudioManager : MonoBehaviour
{
    // Instancia única: así cualquier script lo llama sin buscarlo en la escena
    public static AudioManager Instance { get; private set; }

    [Header("Mixer")]
    [Tooltip("Arrastra aquí el AudioMixer")]
    [SerializeField] private AudioMixer mixer;
    [Tooltip("Arrastra el GRUPO Music (no el mixer completo)")]
    [FormerlySerializedAs("music_group")]
    [SerializeField] private AudioMixerGroup grupoMusica;
    [Tooltip("Arrastra el GRUPO SFX (no el mixer completo)")]
    [FormerlySerializedAs("sfx_group")]
    [SerializeField] private AudioMixerGroup grupoSFX;
    [Tooltip("Arrastra el GRUPO Ambience (no el mixer completo)")]
    [FormerlySerializedAs("ambience_group")]
    [SerializeField] private AudioMixerGroup grupoAmbiente;

    [Header("Parámetros expuestos en el Mixer")]
    [Tooltip("Deben llamarse EXACTAMENTE igual que en Exposed Parameters (mayúsculas y guion bajo)")]
    [FormerlySerializedAs("music_param")]
    [SerializeField] private string parametroMusica = "Music_Vol";
    [FormerlySerializedAs("sfx_param")]
    [SerializeField] private string parametroSFX = "SFX_Vol";
    [FormerlySerializedAs("ambience_param")]
    [SerializeField] private string parametroAmbiente = "Ambience_Vol";

    // Un reproductor por canal (se crean solos en Awake).
    // La música tiene DOS (A y B) para poder hacer crossfade:
    // mientras una baja de volumen, la otra sube.
    private AudioSource fuenteMusica;    // música A
    private AudioSource fuenteMusicaB;   // música B
    private AudioSource fuenteSFX;
    private AudioSource fuenteAmbiente;

    private AudioSource musicaActiva;    // la fuente de música que suena ahora
    private AudioClip musicaDestino;     // la pista que debe estar sonando (null = ninguna)

    // Guardan el fade en curso de cada loop, para cancelarlo si llega otro cambio
    private Coroutine fadeMusica;
    private Coroutine fadeAmbiente;
    private Coroutine fadeSFX;

    private void Awake()
    {
        // Si ya existe otro AudioManager, este sobra: se destruye y no hace nada más
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[Audio] Ya existe un AudioManager: se destruye este duplicado.");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject); // el audio no se corta al cambiar de escena

        // Avisos si falta algo en el Inspector (así no falla en silencio)
        if (mixer == null) Debug.LogError("[Audio] Falta asignar el AudioMixer en el AudioManager.");
        if (grupoMusica == null) Debug.LogError("[Audio] Falta asignar el grupo Music en el AudioManager.");
        if (grupoSFX == null) Debug.LogError("[Audio] Falta asignar el grupo SFX en el AudioManager.");
        if (grupoAmbiente == null) Debug.LogError("[Audio] Falta asignar el grupo Ambience en el AudioManager.");

        // true = el canal se repite en loop (música y ambiente); SFX suena una vez
        fuenteMusica = CrearFuente("FuenteMusica", grupoMusica, true);
        fuenteMusicaB = CrearFuente("FuenteMusicaB", grupoMusica, true);
        musicaActiva = fuenteMusica;
        fuenteSFX = CrearFuente("FuenteSFX", grupoSFX, false);
        fuenteAmbiente = CrearFuente("FuenteAmbiente", grupoAmbiente, true);
    }

    private void Start()
    {
        // Restaura los volúmenes guardados (0.8 la primera vez que se juega)
        Debug.Log($"[Audio] Volumen guardado -> música: {PlayerPrefs.GetFloat(parametroMusica, 0.8f)}, SFX: {PlayerPrefs.GetFloat(parametroSFX, 0.8f)}, ambiente: {PlayerPrefs.GetFloat(parametroAmbiente, 0.8f)}");
        PonerVolumen(parametroMusica, PlayerPrefs.GetFloat(parametroMusica, 0.8f));
        PonerVolumen(parametroSFX, PlayerPrefs.GetFloat(parametroSFX, 0.8f));
        PonerVolumen(parametroAmbiente, PlayerPrefs.GetFloat(parametroAmbiente, 0.8f));
    }

    // Crea un objeto hijo con un AudioSource conectado a un grupo del mixer.
    // Esa conexión es lo que hace que el volumen del mixer afecte a este canal.
    private AudioSource CrearFuente(string nombre, AudioMixerGroup grupo, bool loop)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(transform);

        AudioSource fuente = go.AddComponent<AudioSource>();
        fuente.outputAudioMixerGroup = grupo;
        fuente.loop = loop;
        fuente.playOnAwake = false; // no suena solo al arrancar
        return fuente;
    }

    // ----------------------------------------------------
    // REPRODUCCIÓN (el TagHandler llama estas funciones)
    // El parámetro "fade" son los segundos que dura la transición.
    // ----------------------------------------------------

    // Efecto de una sola vez. Varios pueden sonar a la vez.
    public void ReproducirSFX(AudioClip clip)
    {
        if (clip == null) return;

        // Si había un fade apagando los efectos, se cancela para que este suene normal
        if (fadeSFX != null)
        {
            StopCoroutine(fadeSFX);
            fadeSFX = null;
            fuenteSFX.volume = 1f;
        }
        fuenteSFX.PlayOneShot(clip);
    }

    public void DetenerSFX(float fade = 0.5f)
    {
        CambiarLoop(ref fadeSFX, fuenteSFX, null, fade);
    }

    // Cambia la música con CROSSFADE: la pista que suena baja mientras la nueva
    // sube, al mismo tiempo. "fade" es la duración TOTAL del cruce, en segundos.
    // Si esa pista ya es la que suena (o la que va a sonar), no hace nada.
    public void ReproducirMusica(AudioClip clip, float fade = 1f)
    {
        if (clip == null) return;
        if (clip == musicaDestino) return;
        musicaDestino = clip;

        // La que suena sale; la otra entra. Después se intercambian los papeles.
        AudioSource saliente = musicaActiva;
        AudioSource entrante = (musicaActiva == fuenteMusica) ? fuenteMusicaB : fuenteMusica;
        musicaActiva = entrante;

        if (fadeMusica != null) StopCoroutine(fadeMusica);
        fadeMusica = StartCoroutine(Crossfade(saliente, entrante, clip, fade));
    }

    // Apaga la música con fade (con fade = 0 se corta al instante).
    public void DetenerMusica(float fade = 1f)
    {
        musicaDestino = null;
        if (fadeMusica != null) StopCoroutine(fadeMusica);
        fadeMusica = StartCoroutine(ApagarMusica(fade));
    }

    // Cambia el ambiente con fade. Si ya suena ese mismo, no lo reinicia.
    public void ReproducirAmbiente(AudioClip clip, float fade = 1.5f)
    {
        if (clip == null) return;
        if (fuenteAmbiente.clip == clip && fuenteAmbiente.isPlaying) return;
        CambiarLoop(ref fadeAmbiente, fuenteAmbiente, clip, fade);
    }

    public void DetenerAmbiente(float fade = 1.5f)
    {
        CambiarLoop(ref fadeAmbiente, fuenteAmbiente, null, fade);
    }

    public void DetenerTodo()
    {
        CambiarLoop(ref fadeAmbiente, fuenteAmbiente, null, 0);
        DetenerMusica(0f);
        CambiarLoop(ref fadeSFX, fuenteSFX, null, 0);
    }

    // ----------------------------------------------------
    // FADES
    // ----------------------------------------------------

    // Cancela el fade anterior (si lo hay) e inicia uno nuevo.
    // Así dos fades no se pelean por el mismo canal.
    private void CambiarLoop(ref Coroutine actual, AudioSource fuente, AudioClip siguiente, float fade)
    {
        if (actual != null) StopCoroutine(actual);
        actual = StartCoroutine(FadeCambio(fuente, siguiente, fade));
    }

    // (Lo usan el ambiente y los efectos; la música usa Crossfade.)
    // Baja el volumen, cambia el clip y lo sube de nuevo.
    // Si "siguiente" es null, solo baja y se detiene (es un Detener).
    // El volume del AudioSource es solo para el fade; el volumen que
    // controla el jugador vive en el Mixer.
    private IEnumerator FadeCambio(AudioSource fuente, AudioClip siguiente, float fade)
    {
        // Fade out: baja poco a poco mientras suene algo
        float inicio = fuente.volume;
        for (float t = 0f; t < fade && fuente.isPlaying; t += Time.unscaledDeltaTime)
        {
            fuente.volume = Mathf.Lerp(inicio, 0f, t / fade);
            yield return null;
        }
        fuente.Stop();

        if (siguiente == null)
        {
            fuente.volume = 1f;
            yield break;
        }

        // Fade in: empieza en silencio y sube hasta el volumen completo
        fuente.clip = siguiente;
        fuente.volume = 0f;
        fuente.Play();
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            fuente.volume = Mathf.Lerp(0f, 1f, t / fade);
            yield return null;
        }
        fuente.volume = 1f;
    }

    // CROSSFADE: en el mismo bucle baja la fuente saliente y sube la entrante,
    // con el mismo t / fade. Al terminar detiene la saliente.
    // Si el cruce se interrumpe, la nueva pista parte del volumen que llevaba
    // la fuente (para no dar un salto de volumen).
    private IEnumerator Crossfade(AudioSource saliente, AudioSource entrante, AudioClip clip, float fade)
    {
        float inicioSaliente = saliente.isPlaying ? saliente.volume : 0f;
        float inicioEntrante = entrante.isPlaying ? entrante.volume : 0f;

        entrante.clip = clip;
        entrante.volume = inicioEntrante;
        entrante.Play();

        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            float avance = t / fade; // va de 0 a 1 durante el cruce
            saliente.volume = Mathf.Lerp(inicioSaliente, 0f, avance);
            entrante.volume = Mathf.Lerp(inicioEntrante, 1f, avance);
            yield return null;
        }

        saliente.Stop();
        saliente.volume = 1f;   // lista para la próxima vez
        entrante.volume = 1f;
    }

    // Baja las dos fuentes de música (por si había un crossfade a medias) y las detiene.
    private IEnumerator ApagarMusica(float fade)
    {
        float inicioA = fuenteMusica.isPlaying ? fuenteMusica.volume : 0f;
        float inicioB = fuenteMusicaB.isPlaying ? fuenteMusicaB.volume : 0f;

        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            float avance = t / fade;
            fuenteMusica.volume = Mathf.Lerp(inicioA, 0f, avance);
            fuenteMusicaB.volume = Mathf.Lerp(inicioB, 0f, avance);
            yield return null;
        }

        fuenteMusica.Stop();
        fuenteMusicaB.Stop();
        fuenteMusica.volume = 1f;
        fuenteMusicaB.volume = 1f;
    }

    // ----------------------------------------------------
    // VOLUMEN POR CANAL (de 0 a 1, para los sliders del menú)
    // ----------------------------------------------------
    public void PonerVolumenMusica(float v) { PonerVolumen(parametroMusica, v); }
    public void PonerVolumenSFX(float v) { PonerVolumen(parametroSFX, v); }
    public void PonerVolumenAmbiente(float v) { PonerVolumen(parametroAmbiente, v); }

    private void PonerVolumen(string parametro, float lineal)
    {
        if (mixer == null) return;

        // El Mixer trabaja en decibeles: 0..1 se convierte a -80..0 dB.
        // El Clamp evita el 0, porque el logaritmo de 0 no existe.
        float db = Mathf.Log10(Mathf.Clamp(lineal, 0.0001f, 1f)) * 20f;

        // SetFloat devuelve false si el parámetro expuesto no existe
        if (!mixer.SetFloat(parametro, db))
            Debug.LogWarning($"[Audio] No existe el parámetro expuesto '{parametro}' en el mixer. ¿Está mal escrito?");

        PlayerPrefs.SetFloat(parametro, lineal); // se recuerda para la próxima vez
    }
}