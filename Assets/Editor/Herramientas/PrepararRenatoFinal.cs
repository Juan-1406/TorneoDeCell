using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PrepararRenatoFinal
{
    const string Cuerpo = "Assets/_Project/Jefes/Renato/Sprites/Renato_Final2026.png";
    const string Moco = "Assets/_Project/Jefes/Renato/Proyectiles/Sprites/Renato_MocoGigante2026.png";
    const string Mateo = "Assets/_Project/Jugador/Mateo/Sprites/Mateo_DerrotaRenato2026.png";
    const string Carpeta = "Assets/_Project/Jefes/Renato/Animaciones/";
    static readonly List<Rect> celdas = new List<Rect>();
    [MenuItem("Torneo/Preparar Renato definitivo")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        var prefab = PrefabUtility.LoadPrefabContents("Assets/_Project/Jefes/Renato/Prefabs/BossRenato.prefab");
        try
        {
            var vista = prefab.GetComponent<PresentacionRenato>();
            var referencia = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jefes/Renato/Sprites/Renato_Busto.png")
                .OfType<Sprite>().First(s => s.name.Contains("00_Reposo"));
            var cuerpo = Cortar(Cuerpo,6,6,"RenatoFinal", referencia.bounds.size.y,0f,true);
            var mocos = Cortar(Moco,6,3,"Moco",1f,0f,false);
            var referenciaMateo = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Reposo.png").OfType<Sprite>().First();
            var mateo = Cortar(Mateo,6,1,"DerrotaMateo",referenciaMateo.bounds.size.y,referenciaMateo.bounds.min.y,true);
            var recurso = AssetDatabase.LoadAssetAtPath<RecursosRenatoFinal>("Assets/_Project/Resources/RenatoFinal.asset");
            if (recurso == null) { recurso = ScriptableObject.CreateInstance<RecursosRenatoFinal>(); AssetDatabase.CreateAsset(recurso,"Assets/_Project/Resources/RenatoFinal.asset"); }
            recurso.moco = mocos.Take(6).ToArray(); recurso.impacto = mocos.Skip(6).Take(6).ToArray();
            recurso.residuo = mocos.Skip(12).Take(6).ToArray(); recurso.derrotaMateo = mateo;
            GenerarAudio(recurso); EditorUtility.SetDirty(recurso);
            string path = AnimationUtility.CalculateTransformPath(vista.Cuerpo.transform, vista.Animador.transform);
            var controller = (AnimatorController)vista.Animador.runtimeAnimatorController;
            Sprite[] Fila(int n) => cuerpo.Skip(n*6).Take(6).ToArray();
            void Animar(string nombre, Sprite[] frames, float duracion, bool loop=false, float[] tiempos=null)
            {
                string rutaClip = Carpeta + nombre + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(rutaClip);
                if (clip == null) clip = CrearClip(rutaClip,nombre,frames,duracion,loop,path,tiempos);
                Conectar(controller,clip);
            }
            Animar("Reposo",Fila(0),.8f,true); Animar("Entrada",Fila(0),.85f);
            Animar("Giro",Fila(0),.28f); Animar("Traslado",Fila(4),.5f,true);
            Animar("PrepararRafaga",Fila(1),.65f); Animar("PrepararAbanico",Fila(1),.8f);
            Animar("PrepararExterno",Fila(1),.5f);
            Animar("DisparoRafaga",Fila(2).Skip(2).ToArray(),.4f);
            Animar("DisparoExterno",Fila(2).Skip(2).ToArray(),.4f);
            Animar("DisparoAbanico",Fila(2),.5f);
            Animar("Recuperacion",Fila(1).Reverse().ToArray(),.4f);
            Animar("CambioFase",Fila(5).Take(2).Concat(Fila(0).Take(4)).ToArray(),.85f);
            Animar("Danio",Fila(0).Take(3).ToArray(),.12f);
            Animar("Derrota",Fila(5),.7f);
            Animar("Manotazo",Fila(3).Concat(new[]{Fila(0)[0]}).ToArray(),1.15f,false,new[]{0f,.18f,.4f,.56f,.7f,.92f,1.15f});
            Animar("TransformacionRenato",Fila(0).Concat(Fila(1)).Concat(Fila(5).Take(2)).Concat(Fila(0)).ToArray(),4.4f);
            Animar("RenatoDoradoReposo",Fila(0),.7f,true);
            Animar("RenatoDoradoDisparo",Fila(1).Skip(3).Concat(Fila(2).Skip(2)).ToArray(),.8f,false,new[]{0f,.12f,.3f,.48f,.57f,.68f,.8f});
            Animar("RenatoAbatido",Fila(5),1.2f);
            Animar("PrepararGigante",Fila(1),.85f); Animar("LanzarGigante",Fila(2),.54f);
            var datos = new SerializedObject(vista); var poses = datos.FindProperty("poses");
            var antiguas = new List<PresentacionRenato.PoseRenato>();
            // Conserva las poses originales para recursos y escenas que aún las referencien.
            var campo = typeof(PresentacionRenato).GetField("poses",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            antiguas.AddRange(((PresentacionRenato.PoseRenato[])campo.GetValue(vista)).Where(p=>p.sprite!=null && p.sprite.texture.name!="Renato_Final2026"));
            foreach(var sprite in cuerpo)
            {
                string[] n=sprite.name.Split('_'); int fila=int.Parse(n[1]), col=int.Parse(n[2]);
                float[] narizX={.45f,.43f,.30f,.30f,.49f,.49f};
                float nx = fila==2 ? narizX[col] : fila==1 && col>=3 ? .45f : .42f;
                float ny = fila==2 ? (col<=1?.63f:col<=3?.5f:.62f) : fila==3 && col==2 ? .52f : fila==5 ? .50f : .58f;
                Bounds b=sprite.bounds;
                var pose=new PresentacionRenato.PoseRenato {sprite=sprite,
                    origenNasal=new Vector2(Mathf.Lerp(b.min.x,b.max.x,nx),Mathf.Lerp(b.min.y,b.max.y,ny)),
                    centroVulnerable=new Vector2(0,b.size.y*.46f),tamanoVulnerable=new Vector2(Mathf.Min(2.2f,b.size.x*.68f),b.size.y*.82f)};
                if(fila==3 && col>=4)
                {
                    pose.brazoFrente=AssetDatabase.LoadAllAssetsAtPath(Cuerpo).OfType<Sprite>().First(s=>s.name=="Mano_"+col);
                    pose.palmaEnSuelo=true;
                }
                antiguas.Add(pose);
            }
            campo.SetValue(vista,antiguas.ToArray()); vista.Cuerpo.sprite=referencia;
            if(prefab.GetComponent<EfectosRenatoFinal>()==null)prefab.AddComponent<EfectosRenatoFinal>();
            if(prefab.GetComponent<AtaqueMocoGiganteRenato>()==null)prefab.AddComponent<AtaqueMocoGiganteRenato>();
            var segunda = new SerializedObject(prefab.GetComponent<SegundaFaseRenato>());
            segunda.FindProperty("maximoRefuerzos").intValue=1; segunda.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/_Project/Jefes/Renato/Prefabs/BossRenato.prefab");
            var mateoController=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Jugador/Mateo/Animaciones/Mateo.controller");
            Conectar(mateoController,CrearClip("Assets/_Project/Jugador/Mateo/Animaciones/DerrotaMateo.anim","DerrotaMateo",mateo,.8f,false,""));
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        // El gesto de derrota de Mateo solo se incorpora al nivel solicitado.
        var escena=EditorSceneManager.OpenScene("Assets/_Project/Escenas/Level1_Renato.unity");
        var jugador=GameObject.FindGameObjectWithTag("Player");
        if(jugador.GetComponent<DerrotaMateoRenato>()==null)jugador.AddComponent<DerrotaMateoRenato>();
        EditorSceneManager.MarkSceneDirty(escena); EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        Debug.Log("Renato final: 36 poses, 18 VFX, 6 derrota Mateo, clips, audio, prefab y escena conectados.");
    }

    private static Sprite[] Cortar(string ruta,int columnas,int filas,string nombre,float altura,float pies,bool personaje)
    {
        var ti=(TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Multiple;
        ti.isReadable=true;ti.mipmapEnabled=false;ti.alphaIsTransparency=true;ti.alphaSource=TextureImporterAlphaSource.FromInput;
        ti.filterMode=FilterMode.Point;ti.textureCompression=TextureImporterCompression.Uncompressed;
        ti.maxTextureSize=4096;ti.npotScale=TextureImporterNPOTScale.None;ti.SaveAndReimport();
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);var px=tex.GetPixels32();
        Rect Celda(int x,int y){int x0=Mathf.RoundToInt(x*tex.width/(float)columnas),x1=Mathf.RoundToInt((x+1)*tex.width/(float)columnas);
            int y0=Mathf.RoundToInt((filas-y-1)*tex.height/(float)filas),y1=Mathf.RoundToInt((filas-y)*tex.height/(float)filas);return new Rect(x0,y0,x1-x0,y1-y0);}
        Rect Opaco(Rect r)
        {
            int minX=(int)r.xMax,minY=(int)r.yMax,maxX=(int)r.xMin,maxY=(int)r.yMin;
            for(int y=(int)r.yMin;y<r.yMax;y++)for(int x=(int)r.xMin;x<r.xMax;x++)if(px[y*tex.width+x].a>160)
            {minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}
            if(maxX<=minX)throw new InvalidOperationException("Celda vacía: "+ruta+" "+r);
            return new Rect(minX,minY,maxX-minX+1,maxY-minY+1);
        }
        float ppu=personaje?Opaco(Celda(0,0)).height/altura:Celda(0,0).width;
        ti.spritePixelsPerUnit=ppu;
        var cortes=new List<SpriteMetaData>();
        for(int y=0;y<filas;y++)for(int x=0;x<columnas;x++)
        {
            Rect celda=Celda(x,y),area=Opaco(celda);
            Rect rect=personaje?area:celda;
            float pivotX=personaje?(celda.center.x-rect.xMin)/rect.width:.5f;
            float pivotY=personaje?(-pies*ppu)/rect.height:y==0?.5f:(area.yMin-celda.yMin)/celda.height;
            cortes.Add(new SpriteMetaData{name=$"{nombre}_{y:D2}_{x:D2}",rect=rect,alignment=(int)SpriteAlignment.Custom,pivot=new Vector2(pivotX,pivotY)});
            if(ruta==Cuerpo && y==3 && x>=4)
            {
                Rect mano=new Rect(area.xMin,area.yMin,area.width*.46f,area.height*.3f);
                cortes.Add(new SpriteMetaData{name="Mano_"+x,rect=mano,alignment=(int)SpriteAlignment.Custom,
                    pivot=new Vector2((celda.center.x-mano.xMin)/mano.width,0f)});
            }
        }
#pragma warning disable 618
        ti.spritesheet=cortes.ToArray();
#pragma warning restore 618
        ti.SaveAndReimport();ti.isReadable=false;ti.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().Where(s=>s.name.StartsWith(nombre+"_")).OrderBy(s=>s.name).ToArray();
    }
    internal static AnimationClip CrearClip(string ruta,string nombre,Sprite[] sprites,float duracion,bool loop,string path,float[] tiempos=null)
    {
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,ruta);}
        // Se retiran las deformaciones antiguas. Toda la acción pasa por dibujos nuevos.
        foreach(var b in AnimationUtility.GetCurveBindings(clip))AnimationUtility.SetEditorCurve(clip,b,null);
        foreach(var b in AnimationUtility.GetObjectReferenceCurveBindings(clip))AnimationUtility.SetObjectReferenceCurve(clip,b,null);
        clip.name=nombre;clip.frameRate=30f;
        var claves=new List<ObjectReferenceKeyframe>();
        for(int i=0;i<sprites.Length;i++)claves.Add(new ObjectReferenceKeyframe{time=tiempos!=null?tiempos[i]:i*duracion/sprites.Length,value=sprites[i]});
        if(claves.Last().time<duracion)claves.Add(new ObjectReferenceKeyframe{time=duracion,value=sprites.Last()});
        AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve(path,typeof(SpriteRenderer),"m_Sprite"),claves.ToArray());
        var a=AnimationUtility.GetAnimationClipSettings(clip);a.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,a);
        EditorUtility.SetDirty(clip);return clip;
    }
    internal static void Conectar(AnimatorController controller,AnimationClip clip)
    {
        var maquina=controller.layers[0].stateMachine;
        var estado=maquina.states.FirstOrDefault(s=>s.state.name==clip.name).state;
        if(estado==null)estado=maquina.AddState(clip.name);
        estado.motion=clip;estado.writeDefaultValues=false;EditorUtility.SetDirty(controller);
    }
    private static void GenerarAudio(RecursosRenatoFinal recurso)
    {
        const string carpeta="Assets/_Project/Jefes/Renato/Audio/";Directory.CreateDirectory(carpeta);
        AudioClip Crear(string nombre,double duracion,Func<double,double> onda)
        {
            string ruta=carpeta+nombre+".wav";
            if(!File.Exists(ruta))
            {
                const int hz=24000;int n=(int)(duracion*hz);
                using(var w=new BinaryWriter(File.Create(ruta)))
                {
                    w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                    w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(hz);w.Write(hz*2);w.Write((short)2);w.Write((short)16);
                    w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(n*2);
                    for(int i=0;i<n;i++){double t=i/(double)hz;double borde=Math.Min(1,t*300)*Math.Min(1,(duracion-t)*300);
                        w.Write((short)(Math.Max(-.8,Math.Min(.8,onda(t)*borde))*32767));}
                }
            }
            AssetDatabase.ImportAsset(ruta,ImportAssetOptions.ForceSynchronousImport);
            var ai=(AudioImporter)AssetImporter.GetAtPath(ruta);var s=ai.defaultSampleSettings;
            s.compressionFormat=AudioCompressionFormat.PCM;s.loadType=AudioClipLoadType.DecompressOnLoad;ai.defaultSampleSettings=s;ai.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(ruta);
        }
        double Ruido(double t){double v=Math.Sin(Math.Floor(t*24000)*12.9898)*43758.5453;return(v-Math.Floor(v))*2-1;}
        double Tono(double f,double t)=>Math.Sin(2*Math.PI*f*t);
        recurso.lanzamiento=Crear("Moco_Lanzamiento",.24,t=>(.35*Tono(180-300*t,t)+.15*Ruido(t))*Math.Exp(-t*15));
        recurso.traslado=Crear("Arco_Traslado",.32,t=>.27*Ruido(t)*Math.Sin(Math.PI*t/.32)*(.65+.35*Tono(90,t)));
        recurso.golpeMoco=Crear("Moco_Impacto",.6,t=>(.4*Tono(62,t)+.24*Ruido(t)*(.5+.5*Tono(240,t)))*Math.Exp(-t*8));
        recurso.golpeMano=Crear("Manotazo_Cancha",.45,t=>(.48*Tono(48,t)+.2*Ruido(t))*Math.Exp(-t*11));
        recurso.transformacion=Crear("Renato_Transformacion",2,t=>(.14*Tono(80+80*t,t)+.1*Tono(160+160*t,t)+.08*Ruido(t))*Math.Sin(Math.PI*t/2));
        recurso.derrota=Crear("Renato_Derrota",1.2,t=>.24*Tono(180-70*t,t)*Math.Exp(-t*2)+.08*Ruido(t)*Math.Exp(-t*5));
        recurso.parryNormal=Crear("Parry_Normal",.2,t=>(.28*Tono(780,t)+.12*Tono(1290,t))*Math.Exp(-t*22));
        recurso.parryPerfecto=Crear("Parry_Perfecto",.35,t=>(.26*Tono(1046,t)+.16*Tono(1568,t)+.08*Tono(2093,t))*Math.Exp(-t*12));
        recurso.ambiente=Crear("Cancha_Ambiente",8,t=>.13*Ruido(t)*(.5+.3*Tono(.25,t))+.045*Tono(75,t)*Math.Pow(Math.Max(0,Math.Sin(Math.PI*t)),20));
        recurso.musica=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Interfaz/MenuPrincipal/Audio/Torneo_Nocturno.wav");
    }
}
