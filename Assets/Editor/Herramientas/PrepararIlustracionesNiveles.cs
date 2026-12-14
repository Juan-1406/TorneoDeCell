using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Importa únicamente las ilustraciones del selector y conserva los sprites de combate.
public static class PrepararIlustracionesNiveles
{
    private const string Carpeta = "Assets/_Project/Interfaz/SeleccionNiveles/Arte/";
    private static readonly string[] Archivos =
    {
        "RenatoSeleccion.png", "PadrePastaSeleccion.png", "DiddySeleccion.png", "JBLSeleccion.png"
    };
    private static readonly string[] Escenas =
    {
        "Level1_Renato", "Level2_PadrePasta", "Level3_Diddy", "Level4_JBL"
    };

    public static void Run()
    {
        var sprites = new Sprite[Archivos.Length];
        for (int i = 0; i < Archivos.Length; i++)
        {
            string ruta = Carpeta + Archivos[i];
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceSynchronousImport);
            var importador = (TextureImporter)AssetImporter.GetAtPath(ruta);
            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Single;
            importador.maxTextureSize = 2048;
            importador.mipmapEnabled = false;
            importador.alphaIsTransparency = false;
            importador.sRGBTexture = true;
            importador.npotScale = TextureImporterNPOTScale.None;
            importador.filterMode = FilterMode.Bilinear;
            importador.wrapMode = TextureWrapMode.Clamp;
            importador.textureCompression = TextureImporterCompression.CompressedHQ;
            var ajustes = new TextureImporterSettings();
            importador.ReadTextureSettings(ajustes);
            ajustes.spriteMeshType = SpriteMeshType.FullRect;
            importador.SetTextureSettings(ajustes);
            importador.SaveAndReimport();
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            if (sprites[i] == null) throw new InvalidOperationException("No se pudo importar " + ruta);
        }

        var escena = EditorSceneManager.OpenScene("Assets/_Project/Escenas/LevelSelect.unity");
        var selector = UnityEngine.Object.FindFirstObjectByType<LevelSelectUI>();
        var serializado = new SerializedObject(selector);
        var niveles = serializado.FindProperty("niveles");
        for (int i = 0; i < niveles.arraySize; i++)
        {
            var nivel = niveles.GetArrayElementAtIndex(i);
            int indice = Array.IndexOf(Escenas, nivel.FindPropertyRelative("escena").stringValue);
            if (indice < 0) continue;
            nivel.FindPropertyRelative("ilustracion").objectReferenceValue = sprites[indice];
        }
        serializado.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        ProbarDispositivosCooperativos.Run();
    }
}
