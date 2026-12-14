using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Reimport is idempotent and extends the existing prefab/controller only.
public static class PrepararDiddyFase2
{
    private const string Raiz="Assets/_Project/Jefes/Diddy/";
    [Serializable] private class Hoja
    {
        public string name;
        public int columns,rows,count,fps,cellWidth,cellHeight;
        public bool actor;
        public float pivotX,pivotY;
        public Vector2[] lenses;
    }
    [Serializable] private class Manifest { public Hoja[] sheets; }
    public static void Run() { Preparar(); EditorApplication.Exit(0); }
    [MenuItem("Torneo de Cell/Diddy/Importar segunda fase")]
    public static void Preparar()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Raiz+"Sprites/Fase2/Recursos.json"));
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Raiz+"Animaciones/Diddy.controller");
        foreach(var hoja in manifest.sheets)
        {
            string path=Raiz+"Sprites/Fase2/"+hoja.name+".png";
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);
            Configurar(ti); ti.spriteImportMode=SpriteImportMode.Multiple;
            var cortes=Enumerable.Range(0,hoja.count).Select(i=>new SpriteMetaData{
                name=hoja.name+"_"+i.ToString("D2"),alignment=9,pivot=new Vector2(hoja.pivotX,hoja.pivotY),
                rect=new Rect(i%hoja.columns*hoja.cellWidth,(hoja.rows-1-i/hoja.columns)*hoja.cellHeight,hoja.cellWidth,hoja.cellHeight)
            }).ToArray();
            PrepararIntegracionFinal.Aplicar(ti,cortes);
            if(!hoja.actor) continue;
            var sprites=Cargar(hoja.name);
            if(sprites.Length!=hoja.count) throw new InvalidOperationException("Missing frames: "+hoja.name);
            string nombre="Fase2"+hoja.name, clipPath=Raiz+"Animaciones/"+nombre+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if(clip==null) { clip=new AnimationClip(); AssetDatabase.CreateAsset(clip,clipPath); }
            clip.name=nombre; clip.frameRate=hoja.fps;
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),
                Enumerable.Range(0,hoja.count+1).Select(i=>new ObjectReferenceKeyframe{time=(float)i/hoja.fps,value=sprites[Mathf.Min(i,hoja.count-1)]}).ToArray());
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=hoja.name=="Idle" || hoja.name=="Caminar" || hoja.name=="Correr";
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            var machine=controller.layers[0].stateMachine;
            var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==nombre)??machine.AddState(nombre);
            state.motion=clip; EditorUtility.SetDirty(clip);
        }
        string arena=Raiz+"Sprites/Fase2/Arena.png";
        var fondo=(TextureImporter)AssetImporter.GetAtPath(arena); Configurar(fondo);
        fondo.spriteImportMode=SpriteImportMode.Single; fondo.SaveAndReimport();
        string prefabPath=Raiz+"Prefabs/DiddyGonzalez.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var so=new SerializedObject(prefab.GetComponent<DiddyGonzalez>());
            so.FindProperty("arenaFase2").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(arena);
            var hojas=so.FindProperty("hojasFase2"); hojas.arraySize=manifest.sheets.Length;
            for(int i=0;i<manifest.sheets.Length;i++)
            {
                var h=manifest.sheets[i]; var elemento=hojas.GetArrayElementAtIndex(i);
                elemento.FindPropertyRelative("nombre").stringValue=h.name;
                var array=elemento.FindPropertyRelative("cuadros"); var sprites=Cargar(h.name); array.arraySize=sprites.Length;
                for(int j=0;j<sprites.Length;j++) array.GetArrayElementAtIndex(j).objectReferenceValue=sprites[j];
                var lentes=elemento.FindPropertyRelative("lentes"); lentes.arraySize=h.lenses.Length;
                for(int j=0;j<h.lenses.Length;j++) lentes.GetArrayElementAtIndex(j).vector2Value=h.lenses[j];
            }
            so.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        EditorUtility.SetDirty(controller); AssetDatabase.SaveAssets();
        Debug.Log("DIDDY_FASE2_IMPORTADA: 126 frames; existing controller and prefab updated.");
    }
    private static Sprite[] Cargar(string nombre)=>AssetDatabase.LoadAllAssetsAtPath(Raiz+"Sprites/Fase2/"+nombre+".png").OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
    private static void Configurar(TextureImporter ti)
    {
        ti.textureType=TextureImporterType.Sprite; ti.spritePixelsPerUnit=120;
        ti.textureCompression=TextureImporterCompression.Uncompressed; ti.filterMode=FilterMode.Bilinear;
        ti.mipmapEnabled=false; ti.alphaIsTransparency=true; ti.npotScale=TextureImporterNPOTScale.None;
        ti.maxTextureSize=4096; ti.wrapMode=TextureWrapMode.Clamp;
    }
}
