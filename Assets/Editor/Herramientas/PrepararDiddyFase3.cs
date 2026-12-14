using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class PrepararDiddyFase3
{
    private const string Raiz="Assets/_Project/Jefes/Diddy/";
    [Serializable] private class Hoja
    {
        public string name,path;
        public int columns,rows,count,fps,cellWidth,cellHeight;
        public bool actor;
        public float pivotX,pivotY;
        public Vector2[] lenses,hands,launchers,slots,cabins;
    }
    [Serializable] private class Manifest {public Hoja[] sheets;}
    public static void Run(){Preparar();EditorApplication.Exit(0);}
    [MenuItem("Torneo de Cell/Diddy/Importar recursos de tercera fase")]
    public static void Preparar()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var datos=JsonUtility.FromJson<Manifest>(File.ReadAllText(Raiz+"Fase3/Recursos.json"));
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Raiz+"Animaciones/Diddy.controller");
        foreach(var h in datos.sheets)
        {
            string path=Raiz+"Fase3/"+h.path;
            var ti=(TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Multiple;ti.spritePixelsPerUnit=120;
            ti.textureCompression=TextureImporterCompression.Uncompressed;ti.filterMode=FilterMode.Bilinear;ti.mipmapEnabled=false;
            ti.alphaIsTransparency=true;ti.npotScale=TextureImporterNPOTScale.None;ti.maxTextureSize=4096;ti.wrapMode=TextureWrapMode.Clamp;
            var cortes=Enumerable.Range(0,h.count).Select(i=>new SpriteMetaData{
                name=h.name+"_"+i.ToString("D2"),alignment=9,pivot=new Vector2(h.pivotX,h.pivotY),
                rect=new Rect(i%h.columns*h.cellWidth,(h.rows-1-i/h.columns)*h.cellHeight,h.cellWidth,h.cellHeight)}).ToArray();
            PrepararIntegracionFinal.Aplicar(ti,cortes);
            if(!h.actor)continue;
            var sprites=Cargar(h.path);
            if(sprites.Length!=h.count)throw new InvalidOperationException("Recorte incompleto: "+h.name);
            string nombre="Fase3"+h.name,clipPath=Raiz+"Fase3/Robot/Animaciones/"+nombre+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,clipPath);}
            clip.name=nombre;clip.frameRate=h.fps;
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),
                Enumerable.Range(0,h.count+1).Select(i=>new ObjectReferenceKeyframe{time=(float)i/h.fps,value=sprites[Mathf.Min(i,h.count-1)]}).ToArray());
            var ajustes=AnimationUtility.GetAnimationClipSettings(clip);ajustes.loopTime=h.name=="Idle"||h.name=="Averiado"||h.name=="Critico";
            AnimationUtility.SetAnimationClipSettings(clip,ajustes);
            var machine=controller.layers[0].stateMachine;
            var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==nombre)??machine.AddState(nombre);state.motion=clip;EditorUtility.SetDirty(clip);
        }
        string prefabPath=Raiz+"Prefabs/DiddyGonzalez.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var so=new SerializedObject(prefab.GetComponent<DiddyGonzalez>());var array=so.FindProperty("recursosFase3");array.arraySize=datos.sheets.Length;
            for(int i=0;i<datos.sheets.Length;i++)
            {
                var h=datos.sheets[i];var item=array.GetArrayElementAtIndex(i);item.FindPropertyRelative("nombre").stringValue=h.name;
                var sprites=Cargar(h.path);var dibujos=item.FindPropertyRelative("cuadros");dibujos.arraySize=sprites.Length;
                for(int j=0;j<sprites.Length;j++)dibujos.GetArrayElementAtIndex(j).objectReferenceValue=sprites[j];
                foreach(string prop in new[]{"lentes","manos","lanzadores","rodillos","cabinas"})
                {
                    var puntos=prop=="lentes"?h.lenses:prop=="manos"?h.hands:prop=="lanzadores"?h.launchers:prop=="rodillos"?h.slots:h.cabins;
                    if(puntos==null)puntos=Array.Empty<Vector2>();
                    var vector=item.FindPropertyRelative(prop);vector.arraySize=puntos.Length;
                    for(int j=0;j<puntos.Length;j++)vector.GetArrayElementAtIndex(j).vector2Value=puntos[j];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();Debug.Log("DIDDY_FASE3_RECURSOS_INTEGRADOS");
    }
    private static Sprite[] Cargar(string path)=>AssetDatabase.LoadAllAssetsAtPath(Raiz+"Fase3/"+path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
}
