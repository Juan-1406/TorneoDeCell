using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Cambia únicamente la ambientación y su miniatura, conservando suelo y combate.
public static class PrepararGalaDiddy
{
    public static void Run() { Preparar(); EditorApplication.Exit(0); }
    public static void Probar() { Preparar(); ProbarNivelDiddy.Run(); }
    private static void Preparar()
    {
        const string ruta="Assets/_Project/Jefes/Diddy/Sprites/GalaTorneo.png";
        AssetDatabase.ImportAsset(ruta,ImportAssetOptions.ForceSynchronousImport);
        var ti=(TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType=TextureImporterType.Sprite;
        ti.spriteImportMode=SpriteImportMode.Single;
        ti.spritePixelsPerUnit=100;
        ti.filterMode=FilterMode.Point;
        ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled=false;
        ti.maxTextureSize=4096;
        ti.SaveAndReimport();
        var imagen=AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        if(imagen==null)throw new InvalidOperationException("Falta el fondo de gala.");
        var escena=EditorSceneManager.OpenScene("Assets/_Project/Escenas/Level3_Diddy.unity");
        var fondo=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .Single(r=>r.name=="Cabaña y piscina"||r.name=="Gala del Torneo");
        fondo.name="Gala del Torneo";
        fondo.sprite=imagen;
        fondo.transform.localScale=Vector3.one*(27f/imagen.bounds.size.x);
        var agua=fondo.GetComponent<AmbienteCabanaDiddy>();
        if(agua!=null)Object.DestroyImmediate(agua);
        // El recorte del primer plano y la superficie física conservan su misma altura.
        EditorSceneManager.SaveScene(escena);
        EditorSceneManager.OpenScene("Assets/_Project/Escenas/LevelSelect.unity");
        var selector=Object.FindFirstObjectByType<LevelSelectUI>();
        var datos=new SerializedObject(selector);
        datos.FindProperty("niveles").GetArrayElementAtIndex(2).FindPropertyRelative("escenario").objectReferenceValue=imagen;
        datos.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(selector.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("GALA_DIDDY_PREPARADA");
    }
}
