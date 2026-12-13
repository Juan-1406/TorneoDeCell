using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Reuses the existing controller and prefab. Safe to rerun without duplicating states.
public static class PrepararDiddyFase1
{
    private const string Raiz = "Assets/_Project/Jefes/Diddy/";
    [Serializable] private class Hoja
    {
        public string name;
        public int columns, rows, count, fps, cellWidth, cellHeight;
        public bool actor;
        public float pivotX, pivotY;
        public Corte[] cuts;
    }
    [Serializable] private class Corte { public float x,y,width,height,pivotX,pivotY; }
    [Serializable] private class Recursos { public Hoja[] sheets; }
    public static void Run() { Preparar(); EditorApplication.Exit(0); }
    //public static void Probar() { Preparar(); ProbarDiddyFase1.Run(); }

    [MenuItem("Torneo de Cell/Diddy/Importar animaciones de fase 1")]
    public static void Preparar()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var recursos = JsonUtility.FromJson<Recursos>(File.ReadAllText(Raiz+"Sprites/Fase1/Recursos.json"));
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Raiz+"Animaciones/Diddy.controller");
        var estados = controller.layers[0].stateMachine;
        foreach (var hoja in recursos.sheets)
        {
            string ruta = Raiz+"Sprites/Fase1/"+hoja.name+".png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.spritePixelsPerUnit = 120;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 4096;
            ti.wrapMode = TextureWrapMode.Clamp;
            var cortes = Enumerable.Range(0,hoja.count).Select(i => new SpriteMetaData {
                name=hoja.name+"_"+i.ToString("D2"), alignment=9,
                pivot=new Vector2(hoja.pivotX,hoja.pivotY),
                rect=new Rect((i%hoja.columns)*hoja.cellWidth,
                    (hoja.rows-1-i/hoja.columns)*hoja.cellHeight,hoja.cellWidth,hoja.cellHeight)
            }).ToArray();
            if (!hoja.actor) for (int i=0;i<cortes.Length;i++)
            {
                var c=hoja.cuts[i];
                cortes[i].rect=new Rect(c.x,c.y,c.width,c.height);
                cortes[i].pivot=new Vector2(c.pivotX,c.pivotY);
            }
            PrepararIntegracionFinal.Aplicar(ti,cortes);
            var sprites = Cargar(hoja.name);
            if (sprites.Length != hoja.count) throw new InvalidOperationException("Cortes incompletos: "+hoja.name);
            if (!hoja.actor) continue;
            string nombre = "Fase1"+hoja.name;
            string clipPath = Raiz+"Animaciones/"+nombre+".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip,clipPath); }
            clip.name = nombre;
            clip.frameRate = hoja.fps;
            // The repeated terminal key gives the last drawing a full frame of exposure.
            var keys = Enumerable.Range(0,hoja.count+1).Select(i=>new ObjectReferenceKeyframe {
                time=(float)i/hoja.fps, value=sprites[Mathf.Min(i,hoja.count-1)] }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = hoja.name == "Idle";
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            var estado = estados.states.Select(s=>s.state).FirstOrDefault(s=>s.name==nombre) ?? estados.AddState(nombre);
            estado.motion = clip;
            EditorUtility.SetDirty(clip);
        }
        string prefabPath = Raiz+"Prefabs/DiddyGonzalez.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var jefe = prefab.GetComponent<DiddyGonzalez>();
            var so = new SerializedObject(jefe);
            foreach (string nombre in new[]{"AguaFX","SalpicaduraFX","SalpicaduraSuaveFX","FlashFX","ReticulaFX","FlotadorFX","OlaFX"})
            {
                var array = so.FindProperty("fase1"+nombre);
                var sprites = Cargar(nombre);
                array.arraySize = sprites.Length;
                for (int i=0;i<sprites.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("DIDDY_FASE1_IMPORTADO: 8 animaciones, 7 hojas de efectos; controlador existente.");
    }
    private static Sprite[] Cargar(string nombre) => AssetDatabase.LoadAllAssetsAtPath(Raiz+"Sprites/Fase1/"+nombre+".png")
        .OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
}
