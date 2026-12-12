using UnityEngine;
using UnityEngine.UI;

// Cada región toma píxeles de la imagen completa, sin generar recortes ni editar el PNG.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RegionComic : MaskableGraphic
{
    private Texture2D pagina;
    private Vector2[] poligono;
    public override Texture mainTexture => pagina != null ? pagina : Texture2D.whiteTexture;
    public void Configurar(Texture2D imagen, Vector2[] region)
    {
        pagina = imagen; poligono = region; raycastTarget = false;
        SetAllDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (pagina == null || poligono == null || poligono.Length < 3) return;
        Rect r = rectTransform.rect;
        foreach (var uv in poligono)
            vh.AddVert(new Vector3(r.xMin + uv.x * r.width, r.yMin + uv.y * r.height), color, uv);
        for (int i = 1; i < poligono.Length - 1; i++) vh.AddTriangle(0, i, i + 1);
    }
}
