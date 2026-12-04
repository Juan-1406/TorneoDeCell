using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

public static class PrepararEstornudosRenato
{
    private const string Arte = "Assets/_Project/Art/Sprites/Bosses/RenatoExpresivo/";
    private const string Clips = "Assets/_Project/Art/Animations/Renato/";
    private const string Prefab = "Assets/_Project/Prefabs/Bosses/BossRenato.prefab";
    private const string Mocos = "Assets/_Project/Art/Sprites/Proyectiles/Neon2026/MocosEspeciales.png";

    private static Sprite[] Importar(string ruta, float ppu, List<(string nombre, RectInt zona, bool pies)> zonas)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(ruta);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = ppu;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.filterMode = ruta == Mocos ? FilterMode.Point : FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.maxTextureSize = 4096;
        var lectura = new Texture2D(2, 2);
        lectura.LoadImage(System.IO.File.ReadAllBytes(ruta));
        var pix = lectura.GetPixels32();
        int w = lectura.width, h = lectura.height;
        Object.DestroyImmediate(lectura);
        var cortes = new List<SpriteMetaData>();
        foreach (var z in zonas)
        {
            int iz = w, de = 0, bajo = h, alto = 0;
            for (int y = h-z.zona.yMax; y < h-z.zona.yMin; y++)
                for (int x=z.zona.xMin; x<z.zona.xMax; x++)
                    if (pix[y*w+x].a >= 110)
                    { iz=Math.Min(iz,x); de=Math.Max(de,x); bajo=Math.Min(bajo,y); alto=Math.Max(alto,y); }
            if (iz > de) throw new Exception("Celda vacía: " + z.nombre);
            var rect = new Rect(iz,bajo,de-iz+1,alto-bajo+1);
            // El apoyo de los bustos permanece en la cintura. Las masas vuelan desde su centro.
            cortes.Add(new SpriteMetaData { name=z.nombre, rect=rect, alignment=9,
                pivot=new Vector2(.5f,z.pies ? 0f : .5f) });
        }
        PrepararIntegracionFinal.Aplicar(ti, cortes.ToArray());
        var sprites = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().ToDictionary(s=>s.name);
        return zonas.Select(z=>sprites[z.nombre]).ToArray();
    }

    private static Sprite[] Personajes(string hoja, bool jefe)
    {
        var rects = new List<(string,RectInt,bool)>();
        int[] filas = jefe ? new[]{0,352,721,1086} : new[]{0,356,726,1086};
        for(int i=0;i<12;i++)
        {
            int col=i%4, fila=i/4;
            int[] xs = hoja=="EstornudoCellMorado" && fila==2 ? new[]{0,393,710,1070,1448} : new[]{0,362,724,1086,1448};
            rects.Add((hoja+i.ToString("D2"),new RectInt(xs[col],filas[fila],xs[col+1]-xs[col],filas[fila+1]-filas[fila]),
                jefe || i>=2 && i<=5 || i>=8));
        }
        return Importar(Arte+hoja+".png",86f,rects);
    }

    public static void Run()
    {
        var recurso = Resources.Load<RecursosRenatoFinal>("RenatoFinal");
        Sprite[] gestos = Personajes("EstornudoRenato",true);
        recurso.cellRojo = Personajes("EstornudoCellRojo",false);
        recurso.cellMorado = Personajes("EstornudoCellMorado",false);
        var rects = new List<(string,RectInt,bool)>();
        void Fila(string n, int y, int fin, bool pies, params int[] xs)
        {
            for (int i=0;i<xs.Length-1;i++)
                rects.Add((n+i,new RectInt(xs[i],y,xs[i+1]-xs[i],fin-y),pies));
        }
        Fila("Gota",0,145,false,68,161,302,493,686,921,1152,1378);
        Fila("Curva",148,282,false,26,121,296,546,850,1158,1457);
        Fila("Nube",294,451,false,67,168,313,519,748,1050,1331,1608,1857,2116);
        Fila("Charco",609,716,true,475,584,687,811,973,1145);
        rects.Add(("Burbuja0",new RectInt(98,509,41,42),false));
        rects.Add(("Burbuja1",new RectInt(219,463,69,70),false));
        rects.Add(("Burbuja2",new RectInt(426,462,68,69),false));
        var baba = Importar(Mocos,205f,rects);
        Sprite[] Serie(string n,int inicio,int numero) => Enumerable.Range(inicio,numero).Select(i=>baba.First(s=>s.name==n+i)).ToArray();
        recurso.gota=Serie("Gota",3,4);
        recurso.burbuja=Serie("Burbuja",0,3);
        recurso.curva=Serie("Curva",2,4);
        recurso.nube=Serie("Nube",3,4);
        recurso.charco=Serie("Nube",6,3);
        recurso.salpicar=Serie("Charco",0,5);
        EditorUtility.SetDirty(recurso);
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Clips+"RenatoPresentacion.controller");
        void Clip(string n,Sprite[] cuadros,float[] tiempos)
        {
            PrepararRenatoFinal.Conectar(ctrl,PrepararRenatoFinal.CrearClip(Clips+n+".anim",n,
                cuadros,tiempos.Last()+.10f,false,"",tiempos));
        }
        Clip("AlertaNasal",new[]{gestos[0],gestos[1]},new[]{0f,.25f});
        Clip("SuperEstornudo",new[]{gestos[0],gestos[10],gestos[6],gestos[8],gestos[9],gestos[11]},
            new[]{0f,.20f,.46f,.74f,.96f,1.16f});
        foreach(var pareja in new[]{("AtascoRojo",recurso.cellRojo),("AtascoMorado",recurso.cellMorado)})
        {
            var c=pareja.Item2;
            Clip(pareja.Item1,new[]{c[2],c[3],c[4],gestos[6],c[5],gestos[8],gestos[9],gestos[11]},
                new[]{0f,.17f,.34f,.58f,.83f,.94f,1.15f,1.37f});
        }
        var go=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var vista=new SerializedObject(go.GetComponent<PresentacionRenato>());
            var poses=vista.FindProperty("poses");
            foreach(var s in gestos.Concat(recurso.cellRojo.Skip(2).Take(4)).Concat(recurso.cellMorado.Skip(2).Take(4)))
            {
                int indice=0;
                while(indice<poses.arraySize && poses.GetArrayElementAtIndex(indice).FindPropertyRelative("sprite").objectReferenceValue!=s) indice++;
                if(indice==poses.arraySize)poses.arraySize++;
                var p=poses.GetArrayElementAtIndex(indice);
                p.FindPropertyRelative("sprite").objectReferenceValue=s;
                p.FindPropertyRelative("brazoFrente").objectReferenceValue=null;
                p.FindPropertyRelative("palmaEnSuelo").boolValue=false;
                p.FindPropertyRelative("centroVulnerable").vector2Value=new Vector2(.06f,1.55f);
                p.FindPropertyRelative("tamanoVulnerable").vector2Value=new Vector2(2.25f,2.8f);
                float narizX=s==gestos[8] ? -.23f : s.name.StartsWith("EstornudoCell") ? -.46f : -.12f;
                p.FindPropertyRelative("origenNasal").vector2Value=new Vector2(narizX,s.bounds.size.y*.58f);
            }
            vista.ApplyModifiedPropertiesWithoutUndo();
            var ataques=go.transform.Find("Ataques");
            var original=new SerializedObject(ataques.GetComponentInChildren<AtaqueRafaga>()).FindProperty("balaPrefab").objectReferenceValue;
            var fases=new SerializedObject(go.GetComponent<BossController>());
            var tramos=fases.FindProperty("fases");
            void Incluir(SerializedProperty lista, BossAttack ataque)
            {
                for(int i=0;i<lista.arraySize;i++) if(lista.GetArrayElementAtIndex(i).objectReferenceValue==ataque)return;
                lista.arraySize++;
                lista.GetArrayElementAtIndex(lista.arraySize-1).objectReferenceValue=ataque;
            }
            foreach(AtaqueNasalRenato.Tipo tipo in Enum.GetValues(typeof(AtaqueNasalRenato.Tipo)))
            {
                var tr=ataques.Find(tipo.ToString());
                if(tr==null){tr=new GameObject(tipo.ToString()).transform;tr.SetParent(ataques,false);}
                var a=tr.GetComponent<AtaqueNasalRenato>()??tr.gameObject.AddComponent<AtaqueNasalRenato>();
                var so=new SerializedObject(a);
                so.FindProperty("balaPrefab").objectReferenceValue=original;
                so.FindProperty("tipo").enumValueIndex=(int)tipo;
                so.FindProperty("peso").floatValue=tipo==AtaqueNasalRenato.Tipo.Lluvia?.76f:1f;
                so.FindProperty("recarga").floatValue=tipo==AtaqueNasalRenato.Tipo.Burbuja?7f:4.6f;
                so.FindProperty("aviso").floatValue=tipo==AtaqueNasalRenato.Tipo.Burbuja?1.05f:.72f;
                so.ApplyModifiedPropertiesWithoutUndo();
                int inicial=tipo==AtaqueNasalRenato.Tipo.Rastrero || tipo==AtaqueNasalRenato.Tipo.Saltarin ? 0 : 1;
                for(int i=inicial;i<tramos.arraySize;i++)Incluir(tramos.GetArrayElementAtIndex(i).FindPropertyRelative("ataques"),a);
            }
            fases.ApplyModifiedPropertiesWithoutUndo();
            var segunda=new SerializedObject(go.GetComponent<SegundaFaseRenato>());
            var lista=segunda.FindProperty("repertorio");
            float[] pesos={1.2f,1f,1f,.9f,.85f,.9f,.65f,.7f,.48f};
            float[] tiempos={.52f,.58f,.70f,.66f,.62f,.65f,1.08f,.78f,1.14f};
            float[] velocidades={1f,1f,1f,.84f,.78f,.88f,1.55f,.62f,1f};
            lista.arraySize=pesos.Length;
            for(int i=0;i<pesos.Length;i++){
                var p=lista.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("trayectoria").enumValueIndex=i;
                p.FindPropertyRelative("peso").floatValue=pesos[i];
                p.FindPropertyRelative("recarga").floatValue=i==8?14f:i>=6?6.5f:2.8f;
                p.FindPropertyRelative("preparacion").floatValue=tiempos[i];
                p.FindPropertyRelative("recuperacion").floatValue=i>=6?.56f:.30f;
                p.FindPropertyRelative("velocidad").floatValue=velocidades[i];
            }
            segunda.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go,Prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(go); }
        AssetDatabase.SaveAssets();
        Debug.Log("Renato: repertorio conectado, cuatro atlas importados");
        EditorApplication.Exit(0);
    }
}
