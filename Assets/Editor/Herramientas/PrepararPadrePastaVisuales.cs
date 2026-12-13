using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PrepararPadrePastaVisuales
{
    private const string Dir = "Assets/_Project/Jefes/PadrePasta/Compartido/Sprites/Animados/";
    public static void Run()
    {
        Preparar();
        EditorApplication.Exit(0);
    }

    internal static void Preparar()
    {
        AssetDatabase.Refresh();
        var datos = AssetDatabase.LoadAssetAtPath<RecursosPadrePastaVisuales>("Assets/_Project/Resources/PadrePastaVisuales.asset");
        if (datos == null)
        {
            datos = ScriptableObject.CreateInstance<RecursosPadrePastaVisuales>();
            AssetDatabase.CreateAsset(datos, "Assets/_Project/Resources/PadrePastaVisuales.asset");
        }
        datos.celestes = Importar("NotasCelestes", 256f, new Vector2(.33f, .34f));
        datos.naranjas = Importar("NotasNaranjas", 256f, new Vector2(.33f, .34f));
        datos.rosadas = Importar("NotasRosadas", 256f, new Vector2(.37f, .275f));
        datos.plataformas = Importar("Plataformas", 148f, new Vector2(.5f, .65f));
        datos.lateral = Importar("ParlanteLateral", 512f, new Vector2(.45f, .45f));
        datos.suspendido = Importar("ParlanteSuspendido", 300f, new Vector2(.5f, .135f));
        EditorUtility.SetDirty(datos);
        AssetDatabase.SaveAssets();
        Debug.Log("PADRE_PASTA_ARTE_PREPARADO: seis atlas, 48 cuadros; sin editar otros niveles.");
    }

    private static Sprite[] Importar(string nombre, float ppu, Vector2 pivote)
    {
        string ruta = Dir + nombre + ".png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = ppu;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.maxTextureSize = 2048;
        var ajustes = new TextureImporterSettings();
        ti.ReadTextureSettings(ajustes);
        ajustes.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(ajustes);
        var cuadros = new SpriteMetaData[8];
        for (int i = 0; i < cuadros.Length; i++)
        {
            Vector2 centro = pivote;
            if (nombre.StartsWith("Notas") && i >= 4) centro = new Vector2(.5f, .4f);
            if (nombre == "ParlanteLateral" && i >= 4)
                centro = i == 4 || i == 5 ? new Vector2(.5f, .0625f) : new Vector2(.5f, .4f);
            if (nombre == "ParlanteSuspendido" && i >= 4) centro.y = .125f;
            cuadros[i] = new SpriteMetaData { name = nombre + "_" + i.ToString("00"),
                rect = new Rect(i % 4 * 384, i < 4 ? 512 : 0, 384, 512), alignment = 9, pivot = centro };
        }
#pragma warning disable 618
        ti.spritesheet = cuadros;
#pragma warning restore 618
        ti.SaveAndReimport();
        var resultado = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        if (resultado.Length != 8) throw new InvalidOperationException("Faltan cuadros en " + ruta);
        return resultado;
    }
}
