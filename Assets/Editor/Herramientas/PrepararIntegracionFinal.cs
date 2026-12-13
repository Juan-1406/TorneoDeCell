using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.U2D.Sprites;
public static class PrepararIntegracionFinal {
 static void RepararReferencias(){
  foreach(string path in new[]{"Assets/_Project/Jugador/Mateo/Sprites/Mateo_Retroceso2026.png","Assets/_Project/Compartido/Proyectiles/Sprites/NeonFuente.png"}){
   var proceso=new System.Diagnostics.Process{StartInfo=new System.Diagnostics.ProcessStartInfo("git","show HEAD:"+path+".meta"){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true}};proceso.Start();string viejo=proceso.StandardOutput.ReadToEnd();proceso.WaitForExit();string guid=AssetDatabase.AssetPathToGUID(path);var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();var mapa=new Dictionary<string,string>();
   foreach(var sprite in sprites){var m=System.Text.RegularExpressions.Regex.Match(viejo,@"^      "+System.Text.RegularExpressions.Regex.Escape(sprite.name)+@": (-?\d+)",System.Text.RegularExpressions.RegexOptions.Multiline);if(!m.Success)continue;AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite,out string g,out long id);mapa[m.Groups[1].Value]=id.ToString();}
   foreach(string f in Directory.GetFiles("Assets","*",SearchOption.AllDirectories).Where(f=>new[]{".anim",".asset",".prefab",".unity"}.Contains(Path.GetExtension(f)))){string texto=File.ReadAllText(f);string nuevo=System.Text.RegularExpressions.Regex.Replace(texto,@"fileID: (-?\d+), guid: "+guid,m=>mapa.TryGetValue(m.Groups[1].Value,out string id)?"fileID: "+id+", guid: "+guid:m.Value);if(nuevo!=texto)File.WriteAllText(f,nuevo);}
  }
  AssetDatabase.Refresh();var datos=RecursosNeon.Cargar();var actuales=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Compartido/Proyectiles/Sprites/NeonFuente.png").OfType<Sprite>().ToArray();datos.gigantes=actuales.Where(s=>s.name.StartsWith("Gigante")).OrderBy(s=>s.name).ToArray();datos.impactoGigante=actuales.Where(s=>s.name.StartsWith("ImpactoGigante")).OrderBy(s=>s.name).ToArray();datos.iniciales=new[]{"Azul0","Moco0","Morado0","Gigante0"}.Select(n=>actuales.First(s=>s.name==n)).ToArray();EditorUtility.SetDirty(datos);
 }
 static float PieVisible(Sprite s){var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(s.texture)));var px=t.GetPixels32();var r=s.rect;int min=(int)r.yMax;for(int y=(int)r.y;y<r.yMax;y++)for(int x=(int)r.x;x<r.xMax;x++)if(px[y*t.width+x].a>128)min=Mathf.Min(min,y);UnityEngine.Object.DestroyImmediate(t);return (min-r.y-s.pivot.y)/s.pixelsPerUnit;}
 static ISpriteEditorDataProvider Proveedor(TextureImporter ti){var f=new SpriteDataProviderFactories();f.Init();var d=f.GetSpriteEditorDataProviderFromObject(ti);d.InitSpriteEditorDataProvider();return d;}
 internal static void Aplicar(TextureImporter ti,SpriteMetaData[] cuadros){var d=Proveedor(ti);var existentes=d.GetSpriteRects();var rects=cuadros.Select(c=>new SpriteRect{name=c.name,rect=c.rect,pivot=c.pivot,alignment=SpriteAlignment.Custom,spriteID=existentes.FirstOrDefault(r=>r.name==c.name)?.spriteID??GUID.Generate()}).ToArray();d.SetSpriteRects(rects);d.GetDataProvider<ISpriteNameFileIdDataProvider>()?.SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));d.Apply();ti.SaveAndReimport();}
 public static void Run(){
  string retro="Assets/_Project/Jugador/Mateo/Sprites/Mateo_Retroceso2026.png";var referencia=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Reposo.png").OfType<Sprite>().First();float pies=PieVisible(referencia);
  var ti=(TextureImporter)AssetImporter.GetAtPath(retro);
#pragma warning disable 618
  var cortes=ti.spritesheet;for(int i=0;i<cortes.Length;i++){var c=cortes[i];c.pivot.y=-pies*ti.spritePixelsPerUnit/c.rect.height;c.alignment=9;cortes[i]=c;}
#pragma warning restore 618
  Aplicar(ti,cortes);Debug.Log("Alineacion visual: pie referencia="+pies+". Sin cambios fisicos.");
  string neon="Assets/_Project/Compartido/Proyectiles/Sprites/NeonFuente.png";var nt=(TextureImporter)AssetImporter.GetAtPath(neon);
#pragma warning disable 618
  var ns=nt.spritesheet;var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(neon);var pixels=tex.GetPixels32();
  for(int i=0;i<ns.Length;i++)if(ns[i].name.StartsWith("ImpactoMoco")||ns[i].name.StartsWith("ImpactoGigante")){var c=ns[i];int min=(int)c.rect.yMax;for(int y=(int)c.rect.y;y<c.rect.yMax;y++)for(int x=(int)c.rect.x;x<c.rect.xMax;x++)if(pixels[y*tex.width+x].a>100)min=Mathf.Min(min,y);c.pivot.y=(min-c.rect.y)/c.rect.height;c.alignment=9;ns[i]=c;}
#pragma warning restore 618
  Aplicar(nt,ns);var datos=RecursosNeon.Cargar();var contornos=new List<RecursosNeon.Contorno>();
  var texturas=new Dictionary<Texture2D,Color32[]>();
  foreach(var sprite in AssetDatabase.LoadAllAssetsAtPath(neon).OfType<Sprite>().Concat(AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jefes/Renato/Proyectiles/Sprites/Renato_MocoGigante2026.png").OfType<Sprite>())){
   if(!texturas.TryGetValue(sprite.texture,out var px)){var lectura=new Texture2D(2,2);lectura.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));px=lectura.GetPixels32();UnityEngine.Object.DestroyImmediate(lectura);texturas[sprite.texture]=px;}
   var puntos=new Vector2[16];var maximos=Enumerable.Repeat(float.NegativeInfinity,16).ToArray();var r=sprite.rect;
   for(int y=(int)r.y;y<r.yMax;y++)for(int x=(int)r.x;x<r.xMax;x++){if(px[y*sprite.texture.width+x].a<100)continue;Vector2 p=(new Vector2(x-r.x+.5f,y-r.y+.5f)-sprite.pivot)/sprite.pixelsPerUnit;
    for(int j=0;j<16;j++){float ang=j*Mathf.PI/8;float v=p.x*Mathf.Cos(ang)+p.y*Mathf.Sin(ang);if(v>maximos[j]){maximos[j]=v;puntos[j]=p;}}
   }contornos.Add(new RecursosNeon.Contorno{sprite=sprite,puntos=puntos.Distinct().ToArray()});
  }datos.contornos=contornos.ToArray();EditorUtility.SetDirty(datos);
  string ruta="Assets/_Project/Recompensas/Sprites/Capsulas2026.png";var imp=(TextureImporter)AssetImporter.GetAtPath(ruta);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Multiple;imp.isReadable=true;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.npotScale=TextureImporterNPOTScale.None;imp.maxTextureSize=4096;imp.spritePixelsPerUnit=300;imp.SaveAndReimport();var img=AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);var splits=new List<SpriteMetaData>();
  for(int fila=0;fila<2;fila++)for(int col=0;col<6;col++)splits.Add(new SpriteMetaData{name=(fila==0?"Vida":"Rapido")+col,rect=new Rect(col*img.width/6,(1-fila)*img.height/2,img.width/6,img.height/2),pivot=Vector2.one*.5f,alignment=9});
#pragma warning disable 618
  
#pragma warning restore 618
  Aplicar(imp,splits.ToArray());var sprites=AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().ToArray();
  foreach(string tipo in new[]{"Curacion","Cadencia"}){string path="Assets/_Project/Recompensas/Prefabs/Recompensa"+tipo+".prefab";var go=PrefabUtility.LoadPrefabContents(path);try{var frames=sprites.Where(s=>s.name.StartsWith(tipo=="Curacion"?"Vida":"Rapido")).OrderBy(s=>s.name).ToArray();var so=new SerializedObject(go.GetComponent<RecogibleCombate>());var a=so.FindProperty("cuadros");a.arraySize=frames.Length;for(int i=0;i<frames.Length;i++)a.GetArrayElementAtIndex(i).objectReferenceValue=frames[i];so.ApplyModifiedPropertiesWithoutUndo();go.GetComponent<SpriteRenderer>().sprite=frames[0];go.GetComponent<SpriteRenderer>().color=Color.white;
   var previo=go.transform.Find("Destellos de la capsula");if(previo!=null)UnityEngine.Object.DestroyImmediate(previo.gameObject);var particle=new GameObject("Destellos de la capsula");particle.transform.SetParent(go.transform,false);var ps=particle.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var m=ps.main;m.startColor=tipo=="Curacion"?new Color(1,.3f,.3f):new Color(1,.7f,.1f);m.startSize=.025f;m.startSpeed=.12f;m.startLifetime=.5f;m.maxParticles=8;m.simulationSpace=ParticleSystemSimulationSpace.World;var e=ps.emission;e.rateOverTime=4;var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Circle;sh.radius=.4f;var ren=ps.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=go.GetComponent<SpriteRenderer>().sharedMaterial;ren.sortingOrder=25;PrefabUtility.SaveAsPrefabAsset(go,path);
  }finally{PrefabUtility.UnloadPrefabContents(go);}}
  RepararReferencias();AssetDatabase.SaveAssets();Debug.Log("INTEGRACION_PREPARADA");EditorApplication.Exit(0);
 }
}
