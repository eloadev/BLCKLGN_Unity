using System.Collections.Generic;
using UnityEngine;

// =====================================================
// Placeholders — BLCKLGN
// Sprint 2, tarjetas "Personajes dentro del set" y
// "Expresiones y cambios de ánimo".
//
// Siluetas de color para los personajes que todavía no tienen arte.
// Se generan en memoria (no son archivos) y miden lo mismo que el
// arte real: el lienzo es el alto del personaje y los pies tocan
// el borde de abajo. Todas usan el mismo lienzo, como pide la Guía.
//
// Cada expresión mueve la cabeza a otro lugar (neutral = centrada),
// para que el cambio de expresión se note aunque no haya arte.
// =====================================================
public static class Placeholders
{
    private const int Ancho = 64;
    private const int Alto = 176;

    private static readonly Dictionary<string, Color> colores = new Dictionary<string, Color>
    {
        { "presentador", new Color(0.95f, 0.80f, 0.20f) }, // amarillo
        { "alex",        new Color(0.85f, 0.25f, 0.25f) }, // rojo
        { "benny",       new Color(0.25f, 0.45f, 0.90f) }, // azul
        { "noah",        new Color(0.30f, 0.75f, 0.35f) }, // verde
        { "roses",       new Color(0.95f, 0.45f, 0.70f) }, // rosa
        { "oliver",      new Color(0.60f, 0.60f, 0.60f) }, // gris
        { "stiller",     new Color(0.55f, 0.35f, 0.20f) }, // café
        { "asistente",   new Color(0.30f, 0.80f, 0.80f) }, // turquesa
    };
    private static readonly Color colorOtros = new Color(0.85f, 0.85f, 0.85f);

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Color ColorDe(string id) => colores.TryGetValue(id, out Color c) ? c : colorOtros;

    public static Sprite Silueta(string id, string expresion = null)
    {
        if (string.IsNullOrEmpty(expresion)) expresion = "neutral";
        string clave = id + "|" + expresion;
        if (cache.TryGetValue(clave, out Sprite existente) && existente != null) return existente;
        Vector2Int cabeza = DesplazamientoCabeza(expresion);

        Color relleno = ColorDe(id);
        Color borde = relleno * 0.55f; borde.a = 1f;
        Color nada = new Color(0f, 0f, 0f, 0f);

        Texture2D tex = new Texture2D(Ancho, Alto, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        for (int y = 0; y < Alto; y++)
        {
            for (int x = 0; x < Ancho; x++)
            {
                Color c = nada;
                if (Dentro(x, y, cabeza))
                {
                    bool esBorde = !Dentro(x - 2, y, cabeza) || !Dentro(x + 2, y, cabeza) ||
                                   !Dentro(x, y - 2, cabeza) || !Dentro(x, y + 2, cabeza);
                    c = esBorde ? borde : relleno;
                }
                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();

        // Pivote abajo al centro: los pies
        Sprite s = Sprite.Create(tex, new Rect(0, 0, Ancho, Alto), new Vector2(0.5f, 0f), 100f);
        s.name = $"placeholder chr_{id}_{expresion}";
        s.hideFlags = HideFlags.HideAndDontSave;
        cache[clave] = s;
        return s;
    }

    // Cada expresión, siempre la misma posición de cabeza (neutral = centrada)
    private static Vector2Int DesplazamientoCabeza(string expresion)
    {
        if (expresion == "neutral") return Vector2Int.zero;
        int h = 0;
        foreach (char c in expresion) h = (h * 31 + c) & 0x7fffffff;
        int[] xs = { -9, -5, 5, 9 };
        int[] ys = { -7, -3, 1 };
        return new Vector2Int(xs[h % xs.Length], ys[(h / xs.Length) % ys.Length]);
    }

    // Silueta: cabeza redonda arriba y cuerpo que se angosta hacia los pies
    private static bool Dentro(int x, int y, Vector2Int cabeza)
    {
        if (x < 0 || y < 0 || x >= Ancho || y >= Alto) return false;
        float cx = Ancho * 0.5f;
        float dx = x - cx;

        // Cabeza (se mueve según la expresión)
        float hx = x - (cx + cabeza.x), hy = y - (Alto - 18f + cabeza.y);
        if (hx * hx + hy * hy <= 15f * 15f) return true;

        // Cuello (sigue a la cabeza)
        if (y >= 138 && y < 150 + Mathf.Min(0, cabeza.y) && Mathf.Abs(x - (cx + cabeza.x * 0.5f)) <= 6f) return true;

        // Cuerpo (hombros redondeados arriba, más angosto en los pies)
        if (y < 140)
        {
            float t = y / 140f;                       // 0 = pies, 1 = hombros
            float mitad = Mathf.Lerp(12f, 28f, t);
            if (y > 128) mitad -= (y - 128) * 1.2f;   // redondear hombros
            return Mathf.Abs(dx) <= mitad;
        }
        return false;
    }
}
