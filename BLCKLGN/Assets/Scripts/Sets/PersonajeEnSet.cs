using System.Collections;
using UnityEngine;

// =====================================================
// PersonajeEnSet — BLCKLGN
// Sprint 2, tarjetas "Personajes dentro del set" y
// "Expresiones y cambios de ánimo".
//
// Un personaje dentro de un set 2.5D. Lo crea el PersonajesSet;
// no se pone a mano.
//
//   chr alex                  (este script + MirarCamara) — está en los pies
//   ├── Sprite                SpriteRenderer, subido para que el borde
//   │                         de abajo del lienzo quede en los pies
//   └── Sprite (anterior)     solo durante un cambio de expresión: la
//                             expresión vieja, encima, desvaneciéndose
//
// Hace: fade de entrada y salida, caminar a otro punto,
// oscurecerse cuando no habla, cambiar de expresión sin parpadear
// y ordenarse por distancia igual que las capas del set.
// =====================================================
public class PersonajeEnSet : MonoBehaviour
{
    public string Id { get; private set; }
    public Transform Punto { get; private set; }
    public bool Saliendo { get; private set; }
    public bool EsPlaceholder { get; private set; }
    public Sprite SpriteActual => sr != null ? sr.sprite : null;
    public string Expresion { get; private set; }

    private SpriteRenderer sr;
    private Transform set;           // para medir la distancia (orden de dibujo)
    private float escala = 1f;       // se calcula una vez, con el primer sprite

    private float alfa, alfaObjetivo;
    private float brillo = 1f, brilloObjetivo = 1f;
    private float duracionFade = 0.25f;
    private float duracionResaltado = 0.15f;
    private Coroutine movimiento;

    // Cambio de expresión: la anterior se queda encima y se desvanece
    private SpriteRenderer anterior;
    private float cruce;            // 1 = la anterior se ve completa, 0 = ya no se ve
    private float duracionCruce;

    // ----------------------------------------------------
    // CREAR
    // ----------------------------------------------------
    public static PersonajeEnSet Crear(string id, Transform set, Transform punto, Sprite sprite, bool esPlaceholder,
                                       string expresion, float alturaMetros, float duracionFade,
                                       float duracionResaltado, float brilloInicial)
    {
        GameObject raiz = new GameObject("chr " + id);
        raiz.transform.SetParent(set, false);
        raiz.transform.position = punto.position;

        GameObject hijo = new GameObject("Sprite", typeof(SpriteRenderer));
        hijo.transform.SetParent(raiz.transform, false);

        PersonajeEnSet p = raiz.AddComponent<PersonajeEnSet>();
        raiz.AddComponent<MirarCamara>();
        p.Id = id;
        p.Punto = punto;
        p.set = set;
        p.sr = hijo.GetComponent<SpriteRenderer>();
        p.duracionFade = duracionFade;
        p.duracionResaltado = duracionResaltado;

        // La escala sale del primer sprite: alto del lienzo = altura del personaje
        float alto = sprite.bounds.size.y;
        p.escala = alto > 0f ? alturaMetros / alto : 1f;
        p.CambiarSprite(sprite, esPlaceholder, expresion, 0f);

        // Entra transparente y con el brillo que le toca (si alguien más habla, ya entra oscuro)
        p.alfa = 0f;
        p.alfaObjetivo = 1f;
        p.brillo = p.brilloObjetivo = brilloInicial;
        p.AplicarColor();
        p.ActualizarOrden();
        if (duracionFade <= 0f) { p.alfa = 1f; p.AplicarColor(); }
        return p;
    }

    // ----------------------------------------------------
    // ACCIONES (las llama el PersonajesSet)
    // ----------------------------------------------------
    // Cambia la imagen sin cambiar la escala: con el mismo lienzo, el personaje no brinca.
    // Con duracionCruce > 0, la imagen anterior se queda ENCIMA y se desvanece: la nueva
    // ya está completa debajo, así que en ningún cuadro el personaje se ve transparente.
    public void CambiarSprite(Sprite sprite, bool esPlaceholder, string expresion, float duracionCruce)
    {
        if (sprite == null) return;

        if (duracionCruce > 0f && sr.sprite != null && sr.sprite != sprite)
        {
            if (anterior == null)
            {
                GameObject go = new GameObject("Sprite (anterior)", typeof(SpriteRenderer));
                go.transform.SetParent(transform, false);
                anterior = go.GetComponent<SpriteRenderer>();
            }
            anterior.sprite = sr.sprite;
            anterior.transform.localPosition = sr.transform.localPosition;
            anterior.transform.localScale = sr.transform.localScale;
            anterior.gameObject.SetActive(true);
            cruce = 1f;
            this.duracionCruce = duracionCruce;
        }

        sr.sprite = sprite;
        EsPlaceholder = esPlaceholder;
        Expresion = expresion;
        Transform hijo = sr.transform;
        hijo.localScale = Vector3.one * escala;
        // El borde de abajo del lienzo queda en los pies (el punto), sin importar el pivote
        hijo.localPosition = new Vector3(0f, -sprite.bounds.min.y * escala, 0f);

        if (anterior != null) ActualizarOrden();
        AplicarColor();
    }

    public void MoverA(Transform nuevoPunto, float duracion)
    {
        Punto = nuevoPunto;
        if (movimiento != null) StopCoroutine(movimiento);
        if (duracion <= 0f)
        {
            transform.position = nuevoPunto.position;
            ActualizarOrden();
            return;
        }
        movimiento = StartCoroutine(Mover(nuevoPunto.position, duracion));
    }

    public void Salir()
    {
        Saliendo = true;
        alfaObjetivo = 0f;
        if (duracionFade <= 0f) Destroy(gameObject);
    }

    public void Resaltar(float nuevoBrillo)
    {
        brilloObjetivo = nuevoBrillo;
    }

    // ----------------------------------------------------
    // CADA CUADRO: fade y brillo
    // ----------------------------------------------------
    private void Update()
    {
        if (!Mathf.Approximately(alfa, alfaObjetivo))
            alfa = Mathf.MoveTowards(alfa, alfaObjetivo, Time.deltaTime / Mathf.Max(0.0001f, duracionFade));
        if (!Mathf.Approximately(brillo, brilloObjetivo))
            brillo = Mathf.MoveTowards(brillo, brilloObjetivo, Time.deltaTime / Mathf.Max(0.0001f, duracionResaltado));
        if (cruce > 0f)
        {
            cruce = Mathf.MoveTowards(cruce, 0f, Time.deltaTime / Mathf.Max(0.0001f, duracionCruce));
            if (cruce <= 0f) anterior.gameObject.SetActive(false);
        }
        AplicarColor();

        if (Saliendo && alfa <= 0f) Destroy(gameObject);
    }

    private IEnumerator Mover(Vector3 destino, float duracion)
    {
        Vector3 inicio = transform.position;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duracion;
            transform.position = Vector3.Lerp(inicio, destino, Mathf.SmoothStep(0f, 1f, t));
            ActualizarOrden();
            yield return null;
        }
        movimiento = null;
    }

    // El brillo baja el color, no la transparencia
    private void AplicarColor()
    {
        sr.color = new Color(brillo, brillo, brillo, alfa);
        if (anterior != null) anterior.color = new Color(brillo, brillo, brillo, alfa * cruce);
    }

    // Igual que SetCapas: más lejos = se dibuja antes (atrás).
    // Así un personaje en el fondo (5.5 m) queda delante del plano medio (7 m)
    // y detrás del primer plano (2.2 m).
    private void ActualizarOrden()
    {
        float distancia = set != null ? set.InverseTransformPoint(transform.position).z : transform.position.z;
        sr.sortingOrder = -Mathf.RoundToInt(distancia * 100f);
        if (anterior != null) anterior.sortingOrder = sr.sortingOrder + 1; // la expresión vieja va encima
    }
}
