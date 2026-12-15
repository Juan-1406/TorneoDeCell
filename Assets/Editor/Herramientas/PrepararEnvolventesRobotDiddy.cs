using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PrepararEnvolventesRobotDiddy
{
    public static void Preparar()
    {
        const string ruta = "Assets/_Project/Jefes/Diddy/Resources/EnvolventesRobotDiddy.asset";
        var recurso = AssetDatabase.LoadAssetAtPath<EnvolventesRobotDiddy>(ruta);
        if (recurso != null && recurso.franjas != null && recurso.franjas.Length == recurso.dibujos.Length * EnvolventesRobotDiddy.FranjasPorDibujo) return;
        var controlador = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Jefes/Diddy/Animaciones/Diddy.controller");
        var dibujos = controlador.animationClips.Where(c => c.name.StartsWith("Fase3") && !c.name.Contains("Destruccion"))
            .SelectMany(c => AnimationUtility.GetObjectReferenceCurveBindings(c)
                .Where(b => b.type == typeof(SpriteRenderer) && b.propertyName == "m_Sprite")
                .SelectMany(b => AnimationUtility.GetObjectReferenceCurve(c, b)).Select(k => k.value as Sprite))
            .Where(s => s != null).Distinct().ToArray();
        var cajas = new Dictionary<Sprite, Bounds>();
        var bandas = new Dictionary<Sprite, Bounds[]>();
        foreach (var grupo in dibujos.GroupBy(AssetDatabase.GetAssetPath))
        {
            var textura = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                textura.LoadImage(File.ReadAllBytes(grupo.Key)); var pixeles = textura.GetPixels32();
                foreach (var sprite in grupo)
                {
                    float escalaX = (float)textura.width / sprite.texture.width, escalaY = (float)textura.height / sprite.texture.height;
                    Rect r = sprite.rect;
                    int x0 = Mathf.RoundToInt(r.xMin * escalaX), y0 = Mathf.RoundToInt(r.yMin * escalaY);
                    int x1 = Mathf.RoundToInt(r.xMax * escalaX), y1 = Mathf.RoundToInt(r.yMax * escalaY);
                    int minX = x1, minY = y1, maxX = x0, maxY = y0;
                    int cantidad = EnvolventesRobotDiddy.FranjasPorDibujo;
                    int[] bx0 = Enumerable.Repeat(x1, cantidad).ToArray(), by0 = Enumerable.Repeat(y1, cantidad).ToArray();
                    int[] bx1 = Enumerable.Repeat(x0, cantidad).ToArray(), by1 = Enumerable.Repeat(y0, cantidad).ToArray();
                    for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                    {
                        if (pixeles[y * textura.width + x].a < 24) continue;
                        minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x + 1);
                        minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y + 1);
                        int franja = Mathf.Min(cantidad - 1, (y - y0) * cantidad / (y1 - y0));
                        bx0[franja] = Mathf.Min(bx0[franja], x); bx1[franja] = Mathf.Max(bx1[franja], x + 1);
                        by0[franja] = Mathf.Min(by0[franja], y); by1[franja] = Mathf.Max(by1[franja], y + 1);
                    }
                    Vector2 min = (new Vector2((minX - x0) / escalaX, (minY - y0) / escalaY) - sprite.pivot) / sprite.pixelsPerUnit;
                    Vector2 max = (new Vector2((maxX - x0) / escalaX, (maxY - y0) / escalaY) - sprite.pivot) / sprite.pixelsPerUnit;
                    cajas[sprite] = new Bounds((min + max) * .5f, max - min);
                    var franjas = new Bounds[cantidad];
                    for (int i = 0; i < cantidad; i++)
                    {
                        if (bx1[i] <= bx0[i]) continue;
                        min = (new Vector2((bx0[i] - x0) / escalaX, (by0[i] - y0) / escalaY) - sprite.pivot) / sprite.pixelsPerUnit;
                        max = (new Vector2((bx1[i] - x0) / escalaX, (by1[i] - y0) / escalaY) - sprite.pivot) / sprite.pixelsPerUnit;
                        franjas[i] = new Bounds((min + max) * .5f, max - min);
                    }
                    bandas[sprite] = franjas;
                }
            }
            finally { Object.DestroyImmediate(textura); }
        }
        bool nuevo = recurso == null;
        if (nuevo) recurso = ScriptableObject.CreateInstance<EnvolventesRobotDiddy>();
        recurso.dibujos = dibujos; recurso.siluetas = dibujos.Select(s => cajas[s]).ToArray();
        recurso.franjas = dibujos.SelectMany(s => bandas[s]).ToArray();
        if (nuevo) AssetDatabase.CreateAsset(recurso, ruta); else EditorUtility.SetDirty(recurso);
        AssetDatabase.SaveAssets();
    }
}
