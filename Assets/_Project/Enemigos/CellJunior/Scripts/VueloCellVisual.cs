using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

// Deforma sólo la malla gráfica de las alas del atlas existente. No mueve la raíz física.
internal sealed class VueloCellVisual
{
    private sealed class Ala
    {
        internal Sprite sprite;
        internal Vector2[] reposo;
        internal NativeArray<Vector3> vertices;
        internal NativeArray<Vector2> uv;
        internal float[] pesos;
        internal ushort[] triangulos;
        internal Vector2 pivote, tamano;
        internal float ppu;
    }

    private readonly SpriteRenderer imagen;
    private readonly Transform balanceo;
    private readonly Dictionary<Sprite, Ala> alas = new Dictionary<Sprite, Ala>();
    private readonly List<Sprite> copias = new List<Sprite>();
    private float ciclo;

    internal VueloCellVisual(SpriteRenderer cuerpo)
    {
        imagen = cuerpo;
        balanceo = new GameObject("Aleteo visual").transform;
        balanceo.SetParent(imagen.transform.parent, false);
        imagen.transform.SetParent(balanceo, false);
        ciclo = (Mathf.Abs(imagen.GetInstanceID()) % 97) / 97f * Mathf.PI * 2f;
    }

    internal void Animar(Vector2 velocidad, int orientacion, bool picando)
    {
        ciclo += Time.deltaTime * Mathf.PI * 2f * (picando ? 5.5f : 4.5f);
        float batida = Mathf.Sin(ciclo);
        // El esfuerzo de cada aleteo también se lee en suspensión y durante la picada.
        balanceo.localPosition = Vector3.up * (batida * (picando ? .04f : .09f));
        float inclinacion = Mathf.Clamp(-velocidad.x * orientacion * 4f, -22f, 22f);
        balanceo.localRotation = Quaternion.Euler(0f, 0f, inclinacion + Mathf.Sin(ciclo * .5f) * 3f);
        balanceo.localScale = new Vector3(1f - batida * .025f, 1f + batida * .035f, 1f);

        Sprite fuente = imagen.sprite;
        if (fuente == null) return;
        if (!alas.TryGetValue(fuente, out Ala ala)) ala = CrearMalla(fuente);
        for (int i = 0; i < ala.vertices.Length; i++)
        {
            Vector2 p = ala.reposo[i];
            float peso = ala.pesos[i];
            float x = (p.x * ala.ppu + ala.pivote.x) / ala.tamano.x;
            // El ala se pliega hacia el hombro y vuelve a extenderse, sin estirar el torso.
            p.x += (.4f - x) * (.25f + .25f * batida) * peso * ala.tamano.x / ala.ppu;
            p.y += Mathf.Cos(ciclo) * peso * .15f;
            ala.vertices[i] = p;
        }
        // Conserva los UV de reposo: OverrideGeometry recalcularía los UV al deformar.
        ala.sprite.SetVertexAttribute(VertexAttribute.Position, ala.vertices);
        ala.sprite.SetVertexAttribute(VertexAttribute.TexCoord0, ala.uv);
        imagen.sprite = ala.sprite;
    }

    private Ala CrearMalla(Sprite fuente)
    {
        const int columnas = 16, filas = 24;
        var ala = new Ala
        {
            ppu = fuente.pixelsPerUnit, pivote = fuente.pivot, tamano = fuente.rect.size,
            reposo = new Vector2[(columnas + 1) * (filas + 1)],
            vertices = new NativeArray<Vector3>((columnas + 1) * (filas + 1), Allocator.Persistent),
            pesos = new float[(columnas + 1) * (filas + 1)],
            triangulos = new ushort[columnas * filas * 6]
        };
        ala.sprite = Sprite.Create(fuente.texture, fuente.rect, fuente.pivot / fuente.rect.size,
            fuente.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        ala.sprite.name = fuente.name + "_Aleteo";
        ala.sprite.hideFlags = HideFlags.DontSave;
        var geometriaRect = new Vector2[ala.reposo.Length];
        for (int y = 0; y <= filas; y++) for (int x = 0; x <= columnas; x++)
        {
            int i = y * (columnas + 1) + x;
            Vector2 uv = new Vector2(x / (float)columnas, y / (float)filas);
            // Margen subpíxel: evita que el redondeo lleve el borde justo fuera del rectángulo del sprite.
            Vector2 pixel = new Vector2(Mathf.Lerp(.01f, ala.tamano.x - .01f, uv.x),
                Mathf.Lerp(.01f, ala.tamano.y - .01f, uv.y));
            geometriaRect[i] = pixel;
            ala.reposo[i] = (pixel - ala.pivote) / ala.ppu;
            // En estas poses, las alas oscuras están detrás del hombro izquierdo del atlas.
            ala.pesos[i] = (1f - Suavizar(.18f, .43f, uv.x)) *
                Suavizar(.30f, .42f, uv.y) * (1f - Suavizar(.65f, .76f, uv.y));
            if (x == columnas || y == filas) continue;
            int t = (y * columnas + x) * 6;
            ala.triangulos[t] = (ushort)i;
            ala.triangulos[t + 1] = (ushort)(i + columnas + 1);
            ala.triangulos[t + 2] = (ushort)(i + 1);
            ala.triangulos[t + 3] = (ushort)(i + 1);
            ala.triangulos[t + 4] = (ushort)(i + columnas + 1);
            ala.triangulos[t + 5] = (ushort)(i + columnas + 2);
        }
        // OverrideGeometry recibe píxeles del rectángulo; Position usa unidades locales del renderer.
        ala.sprite.OverrideGeometry(geometriaRect, ala.triangulos);
        ala.uv = new NativeArray<Vector2>(ala.sprite.uv, Allocator.Persistent);
        alas.Add(fuente, ala);
        alas.Add(ala.sprite, ala);
        copias.Add(ala.sprite);
        return ala;
    }

    private static float Suavizar(float desde, float hasta, float valor) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(desde, hasta, valor));

    internal void Destruir()
    {
        foreach (Sprite sprite in copias)
        {
            alas[sprite].vertices.Dispose();
            alas[sprite].uv.Dispose();
            Object.Destroy(sprite);
        }
        alas.Clear(); copias.Clear();
    }
}
