using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PrepararActuacionRenato
{
    [MenuItem("Torneo/Preparar actuación y balcón de René")]
    public static void Run()
    {
        const string carpeta="Assets/_Project/Jefes/Renato/Animaciones/Cinematicas";
        if(!AssetDatabase.IsValidFolder(carpeta))AssetDatabase.CreateFolder("Assets/_Project/Jefes/Renato/Animaciones","Cinematicas");
        var sprites=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jefes/Renato/Sprites/Renato_Final2026.png").OfType<Sprite>().ToArray();
        Sprite Pose(int indice)=>sprites.Single(s=>s.name==$"RenatoFinal_{indice/6:00}_{indice%6:00}");
        var prefab=PrefabUtility.LoadPrefabContents("Assets/_Project/Jefes/Renato/Prefabs/BossRenato.prefab");
        try
        {
            var datos=new SerializedObject(prefab.GetComponent<CinematicaRenato>());
            var cuerpo=prefab.GetComponent<PresentacionRenato>().Cuerpo.transform;
            void Clip(string propiedad,string nombre,float duracion,int[] cuadros,bool risa=false)
            {
                string ruta=$"{carpeta}/{nombre}.anim";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
                if(clip==null){clip=new AnimationClip {name=nombre,frameRate=12};AssetDatabase.CreateAsset(clip,ruta);}
                var claves=cuadros.Select((p,i)=>new ObjectReferenceKeyframe {time=i*duracion/(cuadros.Length-1),value=Pose(p)}).ToArray();
                AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding {path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},claves);
                clip.SetCurve("",typeof(Transform),"localEulerAnglesRaw.z",new AnimationCurve(
                    new Keyframe(0,cuerpo.localEulerAngles.z),new Keyframe(duracion*.25f,cuerpo.localEulerAngles.z+(risa?-2f:0)),
                    new Keyframe(duracion*.5f,cuerpo.localEulerAngles.z+(risa?1.5f:0)),new Keyframe(duracion,cuerpo.localEulerAngles.z)));
                clip.SetCurve("",typeof(Transform),"m_LocalPosition.y",new AnimationCurve(
                    new Keyframe(0,cuerpo.localPosition.y),new Keyframe(duracion*.25f,cuerpo.localPosition.y+(risa?.025f:0)),
                    new Keyframe(duracion*.5f,cuerpo.localPosition.y),new Keyframe(duracion*.75f,cuerpo.localPosition.y+(risa?.025f:0)),new Keyframe(duracion,cuerpo.localPosition.y)));
                EditorUtility.SetDirty(clip);datos.FindProperty(propiedad).objectReferenceValue=clip;
            }
            Clip("risaClip","Rene_RisaBurlona",.9f,new[]{0,31,30,31,30,31,2},true);
            Clip("ordenClip","Rene_OrdenarAtaque",.8f,new[]{0,19,20,21,21,19,0});
            Clip("retiradaClip","Rene_Retirada",.75f,new[]{0,24,25,29,24,25,29});
            Clip("caidaClip","Rene_Caida",.55f,new[]{24,26,20,21,22});
            Clip("aterrizajeClip","Rene_Aterrizaje",.24f,new[]{22,23,23});
            Clip("incorporacionClip","Rene_Incorporacion",.7f,new[]{23,22,18,1,0});
            Clip("gritoClip","Rene_GritoIntimidante",1.45f,new[]{31,30,14,30,31,30,15,30,31,30,31});
            Clip("lentesClip","Rene_AcomodarLentes",.85f,new[]{0,19,19,1,0});
            datos.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/_Project/Jefes/Renato/Prefabs/BossRenato.prefab");
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        AssetDatabase.SaveAssets();
        Debug.Log("Ocho clips de actuación creados con poses originales; no se generaron dibujos ni PNG nuevos.");
    }
}
