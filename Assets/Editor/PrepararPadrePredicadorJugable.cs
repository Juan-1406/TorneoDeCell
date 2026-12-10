using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class PrepararPadrePredicadorJugable
{
    private const string Dir = "Assets/_Project/Art/Sprites/PadrePredicador/";
    private const string Concepto = "Assets/_Project/Art/Conceptos/PadrePredicador/ProcesionV2/";
    public static void Run() { Preparar(); EditorApplication.Exit(0); }
    internal static void Preparar()
    {
        AssetDatabase.Refresh();
        var poses = Importar("Predicador_TrajeComico", true);
        var montaje = Importar("Pulpito_Ambulante", false);
        var fondo = Importar("Muelle_Atardecer", false);
        const string ruta = "Assets/_Project/Resources/PadrePredicador.asset";
        var datos = AssetDatabase.LoadAssetAtPath<RecursosPadrePredicador>(ruta);
        if (datos == null) { datos = ScriptableObject.CreateInstance<RecursosPadrePredicador>(); AssetDatabase.CreateAsset(datos, ruta); }
        datos.poses = poses.Where(s => s.name != "Predicador_Retrato").ToArray();
        datos.retrato = poses.Single(s => s.name == "Predicador_Retrato");
        datos.montaje = montaje.Single(s => s.name == "Pulpito_Ambulante_00"); datos.atardecer = fondo.Single();
        datos.cabina = montaje.Single(s => s.name == "Cabina");
        datos.carroIzquierdo = montaje.Single(s => s.name == "CarroIzquierdo");
        datos.carroDerecho = montaje.Single(s => s.name == "CarroDerecho");
        datos.cuerda = montaje.Single(s => s.name == "Cuerda");
        datos.gestos = ImportarGestos();
        datos.avisoAmen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/MenuAfiche/Confirmar.wav");
        datos.avisoCortina = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/MenuAfiche/Papel.wav");
        datos.avisoEco = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/MenuAfiche/Seleccion.wav");
        datos.premioParry = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/RenatoFinal/Parry_Perfecto.wav");
        EditorUtility.SetDirty(datos);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Bosses/PadrePasta.prefab");
        var ajustes = new SerializedObject(prefab.GetComponent<PadrePasta>());
        if (!ajustes.FindProperty("habilitarProcesion").boolValue || ajustes.FindProperty("habilitarContratiempo").boolValue ||
            ajustes.FindProperty("vidaPredicador").intValue != 600)
        {
            ajustes.FindProperty("habilitarProcesion").boolValue = true;
            ajustes.FindProperty("habilitarContratiempo").boolValue = false;
            ajustes.FindProperty("vidaPredicador").intValue = 600;
            ajustes.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(prefab);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PADRE_PREDICADOR_JUGABLE_PREPARADO: cuatro poses, retrato, montaje y atardecer; segunda barra 600; prototipo antiguo apagado.");
    }

    private static Sprite[] Importar(string nombre, bool personaje)
    {
        string ruta = Dir + nombre + ".png";
        var fuente = AssetDatabase.LoadAllAssetsAtPath(Concepto + nombre + ".png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
        if (fuente.Length != (personaje ? 4 : 1)) throw new InvalidOperationException("Falta la versión aprobada: " + nombre);
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = personaje ? 140 : nombre == "Muelle_Atardecer" ? 83.6f : 256;
        ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = 4096;
        var ajustes = new TextureImporterSettings(); ti.ReadTextureSettings(ajustes); ajustes.spriteMeshType = SpriteMeshType.FullRect;
        ajustes.spriteGenerateFallbackPhysicsShape = false; ti.SetTextureSettings(ajustes);
        var rects = fuente.Select((s, i) => new SpriteMetaData { name = nombre + "_" + i.ToString("00"), rect = s.rect,
            alignment = 9, pivot = nombre == "Muelle_Atardecer" ? Vector2.one * .5f : new Vector2(.5f, 0) }).ToList();
        if (personaje) rects.Add(new SpriteMetaData { name = "Predicador_Retrato", rect = new Rect(278, 843, 160, 180), alignment = 0, pivot = Vector2.one * .5f });
        if (nombre == "Pulpito_Ambulante")
        {
            // Piezas del mismo PNG, recortadas únicamente en el importador.
            rects.Add(new SpriteMetaData { name = "Cabina", rect = new Rect(20, 12, 1070, 430), alignment = 9, pivot = new Vector2(.5f, 0) });
            rects.Add(new SpriteMetaData { name = "CarroIzquierdo", rect = new Rect(65, 1062, 360, 320), alignment = 0, pivot = Vector2.one * .5f });
            rects.Add(new SpriteMetaData { name = "CarroDerecho", rect = new Rect(715, 1062, 360, 320), alignment = 0, pivot = Vector2.one * .5f });
            rects.Add(new SpriteMetaData { name = "Cuerda", rect = new Rect(196, 500, 42, 550), alignment = 9, pivot = new Vector2(.5f, 0) });
        }
#pragma warning disable 618
        ti.spritesheet = rects.ToArray();
#pragma warning restore 618
        ti.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }

    private static Sprite[] ImportarGestos()
    {
        string ruta = Dir + "Predicador_GestosV3.png";
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 140; ti.alphaIsTransparency = true; ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 2048;
        ti.npotScale = TextureImporterNPOTScale.None; ti.filterMode = FilterMode.Bilinear;
        var ajustes = new TextureImporterSettings(); ti.ReadTextureSettings(ajustes);
        ajustes.spriteMeshType = SpriteMeshType.FullRect; ajustes.spriteGenerateFallbackPhysicsShape = false; ti.SetTextureSettings(ajustes);
#pragma warning disable 618
        ti.spritesheet = new[] {
            new SpriteMetaData { name = "Gesto_0_Amen", rect = new Rect(190, 524, 430, 500), alignment = 9, pivot = new Vector2(.5f, 0) },
            new SpriteMetaData { name = "Gesto_1_Cortina", rect = new Rect(850, 524, 500, 500), alignment = 9, pivot = new Vector2(.44f, 0) },
            new SpriteMetaData { name = "Gesto_2_Eco", rect = new Rect(200, 12, 430, 500), alignment = 9, pivot = new Vector2(.5f, 0) },
            new SpriteMetaData { name = "Gesto_3_Recuperacion", rect = new Rect(900, 12, 380, 500), alignment = 9, pivot = new Vector2(.5f, 0) } };
#pragma warning restore 618
        ti.SaveAndReimport(); return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s => s.name).ToArray();
    }
}
