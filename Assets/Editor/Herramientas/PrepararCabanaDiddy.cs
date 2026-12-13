using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static class PrepararCabanaDiddy
{
    private const string Arte="Assets/_Project/Jefes/Diddy/Sprites/";
    private const string Clips="Assets/_Project/Jefes/Diddy/Animaciones/";
    public static void Run()
    {
        AssetDatabase.Refresh();
        Sprite[] poses=Importar("DiddyPiscina.png","Piscina",4,2,120f,false);
        Sprite[] objetos=Importar("FlotadoresOlas.png","Objeto",4,2,200f,true);
        var fondoImportador=(TextureImporter)AssetImporter.GetAtPath(Arte+"CabanaPiscina.png");
        fondoImportador.textureType=TextureImporterType.Sprite;
        fondoImportador.spritePixelsPerUnit=100;
        fondoImportador.mipmapEnabled=false;
        fondoImportador.textureCompression=TextureImporterCompression.Uncompressed;
        fondoImportador.filterMode=FilterMode.Point;
        fondoImportador.maxTextureSize=4096;
        fondoImportador.SaveAndReimport();
        var fondo=AssetDatabase.LoadAssetAtPath<Sprite>(Arte+"CabanaPiscina.png");
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(Clips+"Diddy.controller");
        void Clip(string nombre,Sprite[] cuadros,float[] tiempos,float duracion,bool bucle=false)
        {
            string ruta=Clips+nombre+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
            if(clip==null){clip=new AnimationClip{name=nombre,frameRate=12};AssetDatabase.CreateAsset(clip,ruta);}
            AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),
                cuadros.Select((s,i)=>new ObjectReferenceKeyframe{time=tiempos[i],value=s}).ToArray());
            var ajustes=AnimationUtility.GetAnimationClipSettings(clip);
            ajustes.loopTime=bucle;ajustes.stopTime=duracion;
            AnimationUtility.SetAnimationClipSettings(clip,ajustes);
            PrepararRenatoFinal.Conectar(controller,clip);
            EditorUtility.SetDirty(clip);
        }
        var anteriores=AssetDatabase.LoadAllAssetsAtPath(Arte+"DiddyActuacion.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        Clip("Selfie",new[]{poses[0],anteriores[3],poses[0]},new[]{0f,.5f,.8f},1.3f);
        Clip("LanzarFlotador",new[]{poses[1],poses[2]},new[]{0f,.6f},.85f);
        Clip("Cubetazo",new[]{poses[4],poses[5],poses[6]},new[]{0f,.95f,1.25f},1.6f);
        Clip("Mojado",new[]{poses[6]},new[]{0f},.8f);
        Clip("Celebrar",new[]{poses[3],anteriores[7],poses[3]},new[]{0f,.25f,.45f},.75f);
        Clip("Derrota",new[]{poses[6],poses[7],poses[7]},new[]{0f,.25f,.9f},1.6f);
        var splash=SonidoAgua();
        string rutaPrefab="Assets/_Project/Jefes/Diddy/Prefabs/DiddyGonzalez.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(rutaPrefab);
        try
        {
            var jefe=prefab.GetComponent<DiddyGonzalez>();
            var datos=new SerializedObject(jefe);
            var ring=datos.FindProperty("flotador");
            ring.arraySize=4;
            var olas=datos.FindProperty("ola");
            olas.arraySize=4;
            for(int i=0;i<4;i++)
            {
                ring.GetArrayElementAtIndex(i).objectReferenceValue=objetos[i];
                olas.GetArrayElementAtIndex(i).objectReferenceValue=objetos[i+4];
            }
            datos.FindProperty("salpicadura").objectReferenceValue=splash;
            datos.FindProperty("umbralUltimoClip").floatValue=.25f;
            datos.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,rutaPrefab);
        }
        finally{PrefabUtility.UnloadPrefabContents(prefab);}
        EditorSceneManager.OpenScene("Assets/_Project/Escenas/Level3_Diddy.unity");
        var fondoRenderer=Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
            .First(r=>r.name=="Cancha del rodaje" || r.name=="Cabaña y piscina");
        fondoRenderer.sprite=fondo;
        fondoRenderer.name="Cabaña y piscina";
        fondoRenderer.transform.localScale=Vector3.one*(27f/fondo.bounds.size.x);
        if(fondoRenderer.GetComponent<AmbienteCabanaDiddy>()==null)fondoRenderer.gameObject.AddComponent<AmbienteCabanaDiddy>();
        var jugador=GameObject.FindGameObjectWithTag("Player");
        if(jugador.GetComponent<LimitesPatioDiddy>()==null)jugador.AddComponent<LimitesPatioDiddy>();
        EditorSceneManager.SaveScene(fondoRenderer.gameObject.scene);
        EditorSceneManager.OpenScene("Assets/_Project/Escenas/LevelSelect.unity");
        var selector=Object.FindFirstObjectByType<LevelSelectUI>();
        var lista=new SerializedObject(selector);
        lista.FindProperty("niveles").GetArrayElementAtIndex(2).FindPropertyRelative("escenario").objectReferenceValue=fondo;
        lista.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.SaveScene(selector.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("CABANA_DIDDY_PREPARADA");
        EditorApplication.Exit(0);
    }
    private static Sprite[] Importar(string archivo,string prefijo,int columnas,int filas,float ppu,bool props)
    {
        string ruta=Arte+archivo;
        var ti=(TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit=ppu;ti.filterMode=FilterMode.Bilinear;ti.mipmapEnabled=false;
        ti.textureCompression=TextureImporterCompression.Uncompressed;ti.alphaIsTransparency=true;ti.maxTextureSize=4096;
        var imagen=new Texture2D(2,2);imagen.LoadImage(File.ReadAllBytes(ruta));
        var pixeles=imagen.GetPixels32();int w=imagen.width,h=imagen.height;
        var cortes=new List<SpriteMetaData>();
        for(int fila=0;fila<filas;fila++)for(int col=0;col<columnas;col++)
        {
            int minX=w,maxX=0,minY=h,maxY=0;
            for(int y=(filas-1-fila)*h/filas;y<(filas-fila)*h/filas;y++)for(int x=col*w/columnas;x<(col+1)*w/columnas;x++)
                if(pixeles[y*w+x].a>180){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);}
            if(minX>maxX)throw new InvalidOperationException("Recorte vacío "+archivo+" "+fila+" "+col);
            if(!props)
            {
                var principal=RecortarFigura(pixeles,w,new RectInt(col*w/columnas,(filas-1-fila)*h/filas,w/columnas,h/filas));
                minX=principal.xMin;maxX=principal.xMax-1;minY=principal.yMin;maxY=principal.yMax-1;
            }
            bool centrado=props&&fila==0;
            cortes.Add(new SpriteMetaData{name=prefijo+(fila*columnas+col).ToString("D2"),
                rect=new Rect(minX,minY,maxX-minX+1,maxY-minY+1),alignment=9,pivot=new Vector2(.5f,centrado?.5f:0f)});
        }
        Object.DestroyImmediate(imagen);
        PrepararIntegracionFinal.Aplicar(ti,cortes.ToArray());
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }
    private static RectInt RecortarFigura(Color32[] pixeles,int anchoTextura,RectInt celda)
    {
        var vistos=new bool[celda.width*celda.height];
        var pendientes=new Queue<int>();
        int mayor=0;
        var resultado=celda;
        for(int i=0;i<vistos.Length;i++)
        {
            int x=i%celda.width,y=i/celda.width;
            if(vistos[i]||pixeles[(celda.y+y)*anchoTextura+celda.x+x].a<=180)continue;
            int cantidad=0,minX=x,maxX=x,minY=y,maxY=y;
            vistos[i]=true;pendientes.Enqueue(i);
            while(pendientes.Count>0)
            {
                int punto=pendientes.Dequeue();
                int px=punto%celda.width,py=punto/celda.width;
                cantidad++;
                minX=Math.Min(minX,px);maxX=Math.Max(maxX,px);
                minY=Math.Min(minY,py);maxY=Math.Max(maxY,py);
                void Agregar(int nx,int ny)
                {
                    if(nx<0||ny<0||nx>=celda.width||ny>=celda.height)return;
                    int indice=ny*celda.width+nx;
                    if(vistos[indice])return;
                    vistos[indice]=true;
                    if(pixeles[(celda.y+ny)*anchoTextura+celda.x+nx].a>180)pendientes.Enqueue(indice);
                }
                Agregar(px-1,py);Agregar(px+1,py);Agregar(px,py-1);Agregar(px,py+1);
            }
            if(cantidad<=mayor)continue;
            mayor=cantidad;
            resultado=new RectInt(celda.x+minX,celda.y+minY,maxX-minX+1,maxY-minY+1);
        }
        return resultado;
    }
    private static AudioClip SonidoAgua()
    {
        const int hz=22050;int cantidad=hz*3/5;
        var random=new System.Random(402);
        string ruta="Assets/_Project/Jefes/Diddy/Audio/Piscinazo.wav";
        using(var f=new BinaryWriter(File.Create(ruta)))
        {
            f.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));f.Write(36+cantidad*2);
            f.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));f.Write(16);f.Write((short)1);f.Write((short)1);
            f.Write(hz);f.Write(hz*2);f.Write((short)2);f.Write((short)16);
            f.Write(System.Text.Encoding.ASCII.GetBytes("data"));f.Write(cantidad*2);
            double anterior=0;
            for(int i=0;i<cantidad;i++)
            {
                double t=(double)i/hz;anterior=anterior*.65+(random.NextDouble()*2-1)*.35;
                double agua=anterior*Math.Exp(-t*5)*Math.Min(1,t*90);
                f.Write((short)(agua*23000));
            }
        }
        AssetDatabase.ImportAsset(ruta);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
    }
}
