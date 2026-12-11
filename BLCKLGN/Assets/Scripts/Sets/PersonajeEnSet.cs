using System.Collections;
using UnityEngine;

// =====================================================
// PersonajeEnSet — BLCKLGN
// Sprint 2, tarjeta "Personajes dentro del set".
//
// Un personaje dentro de un set 2.5D. Lo crea el PersonajesSet;
// no se pone a mano.
//
//   chr alex                  (este script + MirarCamara) — está en los pies
//   └── Sprite                SpriteRenderer, subido para que el borde
//                             de abajo del lienzo quede en los pies
//
// Hace: fade de entrada y salida, caminar a otro punto,
// oscurecerse cuando no habla, y ordenarse por distancia
// igual que las capas del set.
// =====================================================
public class PersonajeEnSet : MonoBehaviour
{
    public string Id { get; private set; }
    public Transform Punto { get; private set; }
    public bool Saliendo { get; private set; }
    public bool EsPlaceholder { get; private set; }
    public Sprite SpriteActual => sr != null ? sr.sprite : null;

    private SpriteRenderer sr;
    private Transform set;           // para medir la distancia (orden de dibujo)
    private float escala = 1f;       // se calcula una vez, con el primer sprite

    private float alfa, alfaObjetivo;
    private float brillo = 1f, brilloObjetivo = 1f;
    private float duracionFade = 0.25f;
    private float duracionResaltado = 0.15f;
    private Coroutine movimiento;

    // ----------------------------------------------------
    // CREAR
    // ----------------------------------------------------
    public static PersonajeEnSet Crear(string id, Transform set, Transform punto, Sprite sprite, bool esPlaceholder,
                                       float alturaMetros, float duracionFade, float duracionResaltado, float brilloInicial)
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
        p.CambiarSprite(sprite, esPlaceholder);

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
    // Cambia la imagen sin cambiar la escala: con el mismo lienzo, el personaje no brinca
    public void CambiarSprite(Sprite sprite, bool esPlaceholder)
    {
        if (sprite == null) return;
        sr.sprite = sprite;
        EsPlaceholder = esPlaceholder;
        Transform hijo = sr.transform;
        hijo.localScale = Vector3.one * escala;
        // El borde de abajo del lienzo queda en los pies (el punto), sin importar el pivote
        hijo.localPosition = new Vector3(0f, -sprite.bounds.min.y * escala, 0f);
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
    }

    // Igual que SetCapas: más lejos = se dibuja antes (atrás).
    // Así un personaje en el fondo (5.5 m) queda delante del plano medio (7 m)
    // y detrás del primer plano (2.2 m).
    private void ActualizarOrden()
    {
        float distancia = set != null ? set.InverseTransformPoint(transform.position).z : transform.position.z;
        sr.sortingOrder = -Mathf.RoundToInt(distancia * 100f);
    }
}
