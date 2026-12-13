using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Siluetas y teclas como las referencias; cada dispositivo usa una sola variante visual.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class IconoDispositivo : MaskableGraphic
{
    private bool mando;
    private float Aspecto => mando ? 1.5f : 1.6f;
    private static readonly Color Tinta = new Color32(8, 9, 12, 255);

    internal static IconoDispositivo Crear(Transform padre, bool esMando, TMP_FontAsset fuente)
    {
        var espacio = EstiloTorneo.Caja(padre, esMando ? "Icono mando" : "Icono teclado");
        EstiloTorneo.Ubicar(espacio, .045f, .12f, .48f, .76f);
        var interior = EstiloTorneo.Caja(espacio, "Dibujo del dispositivo");
        var ajuste = interior.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        ajuste.aspectRatio = esMando ? 1.5f : 1.6f;
        var icono = interior.gameObject.AddComponent<IconoDispositivo>();
        icono.mando = esMando;
        icono.color = Color.white;
        icono.raycastTarget = false;
        if (!esMando) icono.CrearLetras(fuente);
        return icono;
    }

    private void CrearLetras(TMP_FontAsset fuente)
    {
        string[] letras = { "W", "A", "S", "D" };
        float[] x = { .365f, .04f, .365f, .69f };
        for (int i = 0; i < letras.Length; i++)
        {
            float y = i == 0 ? .535f : .03f;
            var texto = EstiloTorneo.Texto(transform, letras[i], fuente, 40,
                x[i] + .04f, y + .27f * Aspecto * .25f, .19f, .27f * Aspecto * .71f, Tinta);
            texto.fontStyle = FontStyles.Bold;
            texto.fontSizeMin = 1;
        }
    }

    protected override void OnPopulateMesh(VertexHelper malla)
    {
        malla.Clear();
        if (mando) DibujarMando(malla);
        else DibujarTeclado(malla);
    }

    private void DibujarTeclado(VertexHelper malla)
    {
        Tecla(malla, .365f, .535f);
        Tecla(malla, .04f, .03f);
        Tecla(malla, .365f, .03f);
        Tecla(malla, .69f, .03f);
    }

    private void Tecla(VertexHelper malla, float x, float y)
    {
        const float w = .27f;
        float h = w * Aspecto;
        Redondeado(malla, x, y, w, h, .04f, Tinta);
        Redondeado(malla, x + .012f, y + .012f * Aspecto, w - .024f, h - .024f * Aspecto, .025f, Color.white);
        Redondeado(malla, x + .032f, y + h * .25f, w - .064f, h * .71f, .025f, Tinta);
        Redondeado(malla, x + .038f, y + h * .25f + .006f * Aspecto,
            w - .076f, h * .71f - .012f * Aspecto, .015f, Color.white);
        Trazo(malla, new Vector2(x + .013f, y + .014f * Aspecto), new Vector2(x + .033f, y + h * .26f));
        Trazo(malla, new Vector2(x + w - .013f, y + .014f * Aspecto), new Vector2(x + w - .033f, y + h * .26f));
    }

    private void Trazo(VertexHelper malla, Vector2 a, Vector2 b)
    {
        Vector2 perpendicular = new Vector2(-(b.y - a.y) / Aspecto, (b.x - a.x) * Aspecto).normalized * .0035f;
        Convexo(malla, new[] { a - perpendicular, a + perpendicular, b + perpendicular, b - perpendicular }, Tinta);
    }

    private void DibujarMando(VertexHelper malla)
    {
        var borde = new[] {
            new Vector2(.11f,.05f), new Vector2(.07f,.07f), new Vector2(.035f,.15f),
            new Vector2(.02f,.28f), new Vector2(.025f,.45f), new Vector2(.06f,.69f),
            new Vector2(.11f,.86f), new Vector2(.19f,.95f), new Vector2(.26f,.98f),
            new Vector2(.34f,.94f), new Vector2(.42f,.87f), new Vector2(.5f,.85f),
            new Vector2(.58f,.87f), new Vector2(.66f,.94f), new Vector2(.74f,.98f),
            new Vector2(.81f,.95f), new Vector2(.89f,.86f), new Vector2(.94f,.69f),
            new Vector2(.975f,.45f), new Vector2(.98f,.28f), new Vector2(.965f,.15f),
            new Vector2(.93f,.07f), new Vector2(.89f,.05f), new Vector2(.83f,.07f),
            new Vector2(.76f,.18f), new Vector2(.69f,.33f), new Vector2(.66f,.31f),
            new Vector2(.62f,.28f), new Vector2(.58f,.29f), new Vector2(.54f,.33f),
            new Vector2(.53f,.39f), new Vector2(.47f,.39f), new Vector2(.46f,.33f),
            new Vector2(.42f,.29f), new Vector2(.38f,.28f), new Vector2(.34f,.31f),
            new Vector2(.31f,.33f), new Vector2(.24f,.18f), new Vector2(.17f,.07f)
        };
        Silueta(malla, Suavizar(borde, .025f), Tinta);
        var cruz = new[] { new Vector2(.25f,.79f), new Vector2(.31f,.79f),
            new Vector2(.31f,.67f), new Vector2(.40f,.67f), new Vector2(.40f,.57f),
            new Vector2(.31f,.57f), new Vector2(.31f,.45f), new Vector2(.25f,.45f),
            new Vector2(.25f,.57f), new Vector2(.16f,.57f), new Vector2(.16f,.67f), new Vector2(.25f,.67f) };
        Silueta(malla, Suavizar(cruz, .012f), Color.white);
        Circulo(malla, .75f, .79f, .037f, Color.white);
        Circulo(malla, .65f, .64f, .037f, Color.white);
        Circulo(malla, .85f, .64f, .037f, Color.white);
        Circulo(malla, .75f, .49f, .037f, Color.white);
        Circulo(malla, .375f, .43f, .062f, Color.white);
        Circulo(malla, .625f, .43f, .062f, Color.white);
    }

    private static Vector2[] Suavizar(Vector2[] puntos, float distancia)
    {
        var curva = new List<Vector2>();
        for (int i = 0; i < puntos.Length; i++)
        {
            Vector2 p = puntos[i], anterior = puntos[(i + puntos.Length - 1) % puntos.Length], siguiente = puntos[(i + 1) % puntos.Length];
            Vector2 a = p + (anterior - p).normalized * Mathf.Min(distancia, Vector2.Distance(anterior, p) * .4f);
            Vector2 b = p + (siguiente - p).normalized * Mathf.Min(distancia, Vector2.Distance(siguiente, p) * .4f);
            for (int paso = 0; paso < 4; paso++)
            {
                float t = paso / 3f;
                curva.Add((1 - t) * (1 - t) * a + 2 * (1 - t) * t * p + t * t * b);
            }
        }
        return curva.ToArray();
    }

    private void Redondeado(VertexHelper malla, float x, float y, float ancho, float alto, float radio, Color tono)
    {
        float ry = Mathf.Min(radio, alto * .5f, ancho * Aspecto * .5f), rx = ry / Aspecto;
        var puntos = new Vector2[20];
        for (int esquina = 0; esquina < 4; esquina++)
        {
            Vector2 centro = new Vector2(x + (esquina == 0 || esquina == 3 ? rx : ancho - rx),
                y + (esquina < 2 ? ry : alto - ry));
            for (int i = 0; i < 5; i++)
            {
                float a = (180 + esquina * 90 + i * 22.5f) * Mathf.Deg2Rad;
                puntos[esquina * 5 + i] = centro + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
            }
        }
        Convexo(malla, puntos, tono);
    }

    private void Circulo(VertexHelper malla, float x, float y, float radio, Color tono)
    {
        var puntos = new Vector2[20];
        for (int i = 0; i < puntos.Length; i++)
        {
            float a = i * Mathf.PI * 2 / puntos.Length;
            puntos[i] = new Vector2(x + Mathf.Cos(a) * radio, y + Mathf.Sin(a) * radio * Aspecto);
        }
        Convexo(malla, puntos, tono);
    }

    private void Convexo(VertexHelper malla, Vector2[] puntos, Color tono)
    {
        int inicio = malla.currentVertCount;
        foreach (var p in puntos) Vertice(malla, p, tono);
        for (int i = 1; i < puntos.Length - 1; i++) malla.AddTriangle(inicio, inicio + i, inicio + i + 1);
    }

    // Recorta orejas para que los agarres cóncavos no dibujen triángulos superpuestos.
    private void Silueta(VertexHelper malla, Vector2[] puntos, Color tono)
    {
        int inicio = malla.currentVertCount;
        var pendientes = new List<int>();
        for (int i = 0; i < puntos.Length; i++) { Vertice(malla, puntos[i], tono); pendientes.Add(i); }
        while (pendientes.Count > 2)
        {
            bool recortado = false;
            for (int i = 0; i < pendientes.Count; i++)
            {
                int a = pendientes[(i + pendientes.Count - 1) % pendientes.Count];
                int b = pendientes[i], c = pendientes[(i + 1) % pendientes.Count];
                if (Cruz(puntos[a], puntos[b], puntos[c]) >= -.000001f) continue;
                bool ocupado = false;
                foreach (int p in pendientes)
                    if (p != a && p != b && p != c && Cruz(puntos[a], puntos[b], puntos[p]) <= 0 &&
                        Cruz(puntos[b], puntos[c], puntos[p]) <= 0 && Cruz(puntos[c], puntos[a], puntos[p]) <= 0)
                    { ocupado = true; break; }
                if (ocupado) continue;
                malla.AddTriangle(inicio + a, inicio + b, inicio + c);
                pendientes.RemoveAt(i); recortado = true; break;
            }
            if (!recortado) break;
        }
    }

    private static float Cruz(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

    private void Vertice(VertexHelper malla, Vector2 p, Color tono)
    {
        Rect r = rectTransform.rect;
        malla.AddVert(new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height), tono, Vector2.zero);
    }
}
