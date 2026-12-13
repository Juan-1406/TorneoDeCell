using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PrepararDashMateo
{
    private const string Hoja = "Assets/_Project/Jugador/Mateo/Sprites/Mateo_Dash2026.png";
    private const string Base = "Assets/_Project/Jugador/Mateo/Animaciones/";
    [MenuItem("Torneo/Preparar dash de Mateo")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        var referencia = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Reposo.png").OfType<Sprite>().First();
        var importador = (TextureImporter)AssetImporter.GetAtPath(Hoja);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Multiple;
        importador.isReadable = true;
        importador.mipmapEnabled = false;
        importador.alphaIsTransparency = true;
        importador.alphaSource = TextureImporterAlphaSource.FromInput;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.npotScale = TextureImporterNPOTScale.None;
        importador.maxTextureSize = 4096;
        importador.SaveAndReimport();
        var textura = AssetDatabase.LoadAssetAtPath<Texture2D>(Hoja);
        var pixels = textura.GetPixels32();
        Rect Celda(int x, int y)
        {
            int x0 = Mathf.RoundToInt(x * textura.width / 6f), x1 = Mathf.RoundToInt((x + 1) * textura.width / 6f);
            int y0 = Mathf.RoundToInt((2 - y) * textura.height / 3f), y1 = Mathf.RoundToInt((3 - y) * textura.height / 3f);
            return new Rect(x0, y0, x1 - x0, y1 - y0);
        }
        int Borde(Rect r, bool superior)
        {
            for (int i = 0; i < r.height; i++)
            {
                int y = superior ? (int)r.yMax - 1 - i : (int)r.yMin + i;
                for (int x = (int)r.xMin; x < r.xMax; x++)
                    if (pixels[y * textura.width + x].a > 160) return y - (int)r.yMin;
            }
            throw new System.InvalidOperationException("Fotograma sin personaje: " + r);
        }
        Rect dePie = Celda(5, 2);
        float ppu = (Borde(dePie, true) - Borde(dePie, false) + 1) / referencia.bounds.size.y;
        importador.spritePixelsPerUnit = ppu;
        var cortes = new SpriteMetaData[18];
        for (int y = 0; y < 3; y++) for (int x = 0; x < 6; x++)
        {
            Rect celda = Celda(x, y);
            cortes[y * 6 + x] = new SpriteMetaData { name = $"Dash_{y:D2}_{x:D2}", rect = celda,
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(.5f, (Borde(celda, false) - referencia.bounds.min.y * ppu) / celda.height) };
        }
#pragma warning disable 618
        importador.spritesheet = cortes;
#pragma warning restore 618
        importador.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Hoja).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Base + "Mateo.controller");
        var maquina = controller.layers[0].stateMachine;
        string[] nombres = { "DashFrontal", "DashRetroceso", "DashSalida" };
        for (int fila = 0; fila < nombres.Length; fila++)
        {
            string nombre = nombres[fila], ruta = Base + nombre + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, ruta); }
            clip.name = nombre; clip.frameRate = fila == 2 ? 75f : 40f;
            var claves = new ObjectReferenceKeyframe[7];
            for (int i = 0; i < claves.Length; i++) claves[i] = new ObjectReferenceKeyframe {
                time = i / clip.frameRate, value = sprites[fila * 6 + Mathf.Min(i, 5)] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), claves);
            var estado = maquina.states.FirstOrDefault(s => s.state.name == nombre).state;
            if (estado == null) estado = maquina.AddState(nombre);
            estado.motion = clip; estado.writeDefaultValues = false;
            EditorUtility.SetDirty(clip);
        }
        EditorUtility.SetDirty(controller);
        var puntos = AssetDatabase.LoadAssetAtPath<PuntosDisparoMateo>("Assets/_Project/Resources/PuntosDisparoMateo.asset");
        if (puntos == null) { puntos = ScriptableObject.CreateInstance<PuntosDisparoMateo>(); AssetDatabase.CreateAsset(puntos, "Assets/_Project/Resources/PuntosDisparoMateo.asset"); }
        var mapa = new List<PuntosDisparoMateo.Cuadro>();
        Calibrar(Hoja, mapa);
        Calibrar("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Acciones2026.png", mapa);
        puntos.cuadros = mapa.ToArray(); EditorUtility.SetDirty(puntos);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("Dash preparado: 18 fotogramas, 3 clips, " + mapa.Count + " bocas calibradas.");
    }

    private static void Calibrar(string ruta, List<PuntosDisparoMateo.Cuadro> mapa)
    {
        var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
        bool legible = importador.isReadable;
        importador.isReadable = true; importador.SaveAndReimport();
        try
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
            var pixels = texture.GetPixels32();
            foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>())
            {
                Rect r = sprite.rect;
                bool Azul(Color32 p) => p.a > 180 && p.b > 100 && p.g > 65 && p.b > p.r * 1.25f && p.g > p.r * 1.2f;
                int punta = -1;
                for (int x = (int)r.xMax - 1; x >= r.xMin && punta < 0; x--)
                    for (int y = (int)r.yMin; y < r.yMax; y++)
                        if (Azul(pixels[y * texture.width + x])) { punta = x; break; }
                if (punta < 0) throw new System.InvalidOperationException("No se encontró el arma azul: " + sprite.name);
                float altura = 0f; int total = 0;
                for (int x = Mathf.Max((int)r.xMin, punta - 2); x <= punta; x++)
                    for (int y = (int)r.yMin; y < r.yMax; y++)
                        if (Azul(pixels[y * texture.width + x])) { altura += y + .5f; total++; }
                var pixel = new Vector2(punta + 1f - r.xMin, altura / total - r.yMin);
                mapa.Add(new PuntosDisparoMateo.Cuadro { sprite = sprite, boca = (pixel - sprite.pivot) / sprite.pixelsPerUnit });
            }
        }
        finally { importador.isReadable = ruta == Hoja ? false : legible; importador.SaveAndReimport(); }
    }
}
