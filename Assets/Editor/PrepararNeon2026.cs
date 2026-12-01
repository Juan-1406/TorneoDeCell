using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
public static class PrepararNeon2026 {
 const string Dir="Assets/_Project/Art/Animations/Neon2026";
 static void Valor(UnityEngine.Object o,string n,float v){var s=new SerializedObject(o);var p=s.FindProperty(n);if(p.propertyType==SerializedPropertyType.Integer)p.intValue=(int)v;else p.floatValue=v;s.ApplyModifiedPropertiesWithoutUndo();}
 public static void Run(){
  Directory.CreateDirectory(Dir);AssetDatabase.Refresh();
  string ruta="Assets/_Project/Art/Sprites/Proyectiles/Neon2026/NeonFuente.png";
  var ti=(TextureImporter)AssetImporter.GetAtPath(ruta);ti.textureType=TextureImporterType.Sprite;ti.spriteImportMode=SpriteImportMode.Multiple;ti.isReadable=true;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.filterMode=FilterMode.Point;ti.mipmapEnabled=false;ti.npotScale=TextureImporterNPOTScale.None;ti.spritePixelsPerUnit=200;ti.maxTextureSize=4096;
  var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);int h=tex.height;
  var cortes=new System.Collections.Generic.List<SpriteMetaData>();
  void Fila(string nombre,int arriba,int abajo,int[] xs){for(int i=0;i<xs.Length-1;i++)cortes.Add(new SpriteMetaData{name=nombre+i,rect=new Rect(xs[i]+3,h-abajo,xs[i+1]-xs[i]-6,abajo-arriba),pivot=new Vector2(.5f,.5f),alignment=9});}
  int[] ocho={225,360,505,680,875,1090,1305,1530,1774};
  Fila("Azul",8,100,ocho);Fila("ImpactoAzul",122,222,ocho);Fila("Moco",246,321,ocho);Fila("ImpactoMoco",345,432,ocho);
  Fila("Gigante",449,573,new[]{225,530,835,1140,1450,1774});Fila("ImpactoGigante",595,715,new[]{225,410,630,880,1120,1350,1560,1774});
  Fila("Morado",756,854,new[]{225,300,390,490,590,710,868});Fila("ImpactoMorado",751,854,new[]{1100,1180,1280,1400,1510,1630,1774});
#pragma warning disable 618
  ti.spritesheet=cortes.ToArray();
#pragma warning restore 618
  ti.SaveAndReimport();
  var sprites=AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Sprite>().ToArray();Sprite[] Serie(string nombre)=>sprites.Where(s=>s.name.StartsWith(nombre)&&char.IsDigit(s.name[nombre.Length])).OrderBy(s=>s.name).ToArray();
  var datos=AssetDatabase.LoadAssetAtPath<RecursosNeon>("Assets/_Project/Resources/Neon2026.asset");if(datos==null){datos=ScriptableObject.CreateInstance<RecursosNeon>();AssetDatabase.CreateAsset(datos,"Assets/_Project/Resources/Neon2026.asset");}
  datos.controladores=new RuntimeAnimatorController[4];datos.iniciales=new Sprite[4];datos.gigantes=Serie("Gigante");datos.impactoGigante=Serie("ImpactoGigante");
  string[] nombres={"Azul","Moco","Morado","Gigante"};
  for(int i=0;i<4;i++){
   string cp=Dir+"/"+nombres[i]+".controller";var c=AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);if(c==null)c=AnimatorController.CreateAnimatorControllerAtPath(cp);
   var sm=c.layers[0].stateMachine;var vuelos=Serie(nombres[i]);var golpes=Serie("Impacto"+nombres[i]);
   Conectar(c,Clip(Dir+"/"+nombres[i]+"Vuelo.anim","Vuelo",vuelos,.55f,true,""));
   Conectar(c,Clip(Dir+"/"+nombres[i]+"Impacto.anim","Impacto",golpes,.32f,false,""));
   Conectar(c,Clip(Dir+"/"+nombres[i]+"Disipacion.anim","Disipacion",golpes.Skip(golpes.Length/2).ToArray(),.32f,false,"",true));
   datos.controladores[i]=c;datos.iniciales[i]=vuelos[0];
  }
  EditorUtility.SetDirty(datos);
  // Recupera dibujos anteriores desde Git, conservando únicamente curvas de sprite y las duraciones actuales.
  var prefab=PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/Bosses/BossRenato.prefab");
  try{
   var vista=prefab.GetComponent<PresentacionRenato>();var controller=(AnimatorController)vista.Animador.runtimeAnimatorController;
   foreach(var clip in controller.animationClips.Distinct()){
    string path=AssetDatabase.GetAssetPath(clip);
    var proceso=new System.Diagnostics.Process{StartInfo=new System.Diagnostics.ProcessStartInfo("git","show HEAD:"+path){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true}};proceso.Start();string yaml=proceso.StandardOutput.ReadToEnd();proceso.WaitForExit();if(proceso.ExitCode!=0)continue;
    var frames=System.Text.RegularExpressions.Regex.Matches(yaml,@"value: \{fileID: (-?\d+), guid: ([a-f0-9]+)").Cast<System.Text.RegularExpressions.Match>().Select(m=>AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(m.Groups[2].Value)).OfType<Sprite>().FirstOrDefault(s=>{AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s,out string g,out long id);return id.ToString()==m.Groups[1].Value;})).Where(s=>s!=null).ToArray();
    if(frames.Length==0)continue;string bind=AnimationUtility.GetObjectReferenceCurveBindings(clip).First().path;
    AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve(bind,typeof(SpriteRenderer),"m_Sprite"),frames.Select((s,i)=>new ObjectReferenceKeyframe{time=i*clip.length/Mathf.Max(1,frames.Length-1),value=s}).ToArray());EditorUtility.SetDirty(clip);
   }
   var originales=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/Bosses/RenatoExpresivo/Renato_Busto.png").OfType<Sprite>().ToArray();
   vista.Cuerpo.sprite=originales.First(s=>s.name.Contains("00_Reposo"));
   foreach(string n in new[]{"PrepararGigante","LanzarGigante"}){var clip=controller.animationClips.First(c=>c.name==n);string bind=AnimationUtility.GetObjectReferenceCurveBindings(clip).First().path;var fr=originales.Where(s=>s.name.Contains(n=="PrepararGigante"?"Inhalacion":"Estornudo")).ToArray();AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve(bind,typeof(SpriteRenderer),"m_Sprite"),new[]{new ObjectReferenceKeyframe{time=0,value=fr[0]}});EditorUtility.SetDirty(clip);}
   var fase=prefab.GetComponent<SegundaFaseRenato>();Valor(fase,"maximoRefuerzos",2);Valor(fase,"intervaloRefuerzos",10);Valor(fase,"intervaloGigantes",1.8f);
   PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/_Project/Prefabs/Bosses/BossRenato.prefab");
  }finally{PrefabUtility.UnloadPrefabContents(prefab);}
  // Recortes propios del ciclo de retroceso: conserva cada dibujo y la línea de pies.
  string retro="Assets/_Project/Art/Sprites/Player/Mateo_Retroceso2026.png";
  var rt=(TextureImporter)AssetImporter.GetAtPath(retro);rt.textureType=TextureImporterType.Sprite;rt.spriteImportMode=SpriteImportMode.Multiple;rt.isReadable=true;rt.textureCompression=TextureImporterCompression.Uncompressed;rt.filterMode=FilterMode.Point;rt.mipmapEnabled=false;rt.maxTextureSize=4096;rt.SaveAndReimport();
  var t=AssetDatabase.LoadAssetAtPath<Texture2D>(retro);var pixels=t.GetPixels32();var rects=new SpriteMetaData[6];float altura=0;
  for(int i=0;i<6;i++){int x0=i*t.width/6,x1=(i+1)*t.width/6,minY=t.height,maxY=0;for(int y=0;y<t.height;y++)for(int x=x0;x<x1;x++)if(pixels[y*t.width+x].a>100){minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}altura=Mathf.Max(altura,maxY-minY);rects[i]=new SpriteMetaData{name="Retroceso"+i,rect=new Rect(x0,minY,x1-x0,maxY-minY+1),pivot=new Vector2(.5f,0),alignment=9};}
  var baseSprite=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Art/Sprites/Player/Mateo_Reposo.png").OfType<Sprite>().First();rt.spritePixelsPerUnit=altura/baseSprite.bounds.size.y;
#pragma warning disable 618
  rt.spritesheet=rects;
#pragma warning restore 618
  rt.SaveAndReimport();var retroFrames=AssetDatabase.LoadAllAssetsAtPath(retro).OfType<Sprite>().OrderBy(s=>s.name).ToArray();var mc=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Art/Animations/Actualizacion2026/Mateo.controller");Conectar(mc,Clip(Dir+"/CaminarAtras.anim","CaminarAtras",retroFrames,.65f,true,""));
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Level1_Renato.unity");var jugador=GameObject.FindGameObjectWithTag("Player");Valor(jugador.GetComponent<PlayerMovement>(),"recargaDash",.5f);Valor(jugador.GetComponent<PlayerParry>(),"recargaParry",.65f);EditorSceneManager.SaveScene(jugador.scene);
  AssetDatabase.SaveAssets();Debug.Log("NEON_PREPARADO");EditorApplication.Exit(0);
 }
 public static void AjustarPivotes(){
  string ruta="Assets/_Project/Art/Sprites/Proyectiles/Neon2026/NeonFuente.png";var ti=(TextureImporter)AssetImporter.GetAtPath(ruta);
#pragma warning disable 618
  var sprites=ti.spritesheet;for(int i=0;i<sprites.Length;i++){string n=sprites[i].name;bool impacto=n.StartsWith("Impacto");sprites[i].pivot=new Vector2(impacto?.5f:n.StartsWith("Azul")||n.StartsWith("Morado")?.78f:.25f,.5f);sprites[i].alignment=9;}ti.spritesheet=sprites;
#pragma warning restore 618
  ti.SaveAndReimport();
  foreach(string nombre in new[]{"Manotazo","RenatoDoradoDisparo"}){var c=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Art/Animations/Renato/"+nombre+".anim");var p=new System.Diagnostics.Process{StartInfo=new System.Diagnostics.ProcessStartInfo("git","show HEAD:"+AssetDatabase.GetAssetPath(c)){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true}};p.Start();string yaml=p.StandardOutput.ReadToEnd();p.WaitForExit();var times=System.Text.RegularExpressions.Regex.Matches(yaml,@"- time: ([0-9.Ee+-]+)\s+value: ").Cast<System.Text.RegularExpressions.Match>().Select(m=>float.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)).ToArray();var b=AnimationUtility.GetObjectReferenceCurveBindings(c).First();var keys=AnimationUtility.GetObjectReferenceCurve(c,b);if(keys.Length==times.Length){for(int i=0;i<keys.Length;i++)keys[i].time=times[i];AnimationUtility.SetObjectReferenceCurve(c,b,keys);}EditorUtility.SetDirty(c);}
  AssetDatabase.SaveAssets();EditorApplication.Exit(0);
 }
 public static void AjustarFinales(){foreach(var ruta in AssetDatabase.FindAssets("t:AnimationClip",new[]{Dir}).Select(AssetDatabase.GUIDToAssetPath)){var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);if(c.name=="Impacto")AnimationUtility.SetEditorCurve(c,EditorCurveBinding.FloatCurve("",typeof(SpriteRenderer),"m_Color.a"),new AnimationCurve(new Keyframe(0,1),new Keyframe(.18f,1),new Keyframe(.32f,0)));}AssetDatabase.SaveAssets();EditorApplication.Exit(0);}
 static AnimationClip Clip(string ruta,string nombre,Sprite[] frames,float duracion,bool loop,string path,bool fade=false){var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);if(c==null){c=new AnimationClip();AssetDatabase.CreateAsset(c,ruta);}c.name=nombre;c.frameRate=16;AnimationUtility.SetObjectReferenceCurve(c,EditorCurveBinding.PPtrCurve(path,typeof(SpriteRenderer),"m_Sprite"),frames.Select((s,i)=>new ObjectReferenceKeyframe{time=i*duracion/Mathf.Max(1,frames.Length-1),value=s}).ToArray());var settings=AnimationUtility.GetAnimationClipSettings(c);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(c,settings);if(fade)AnimationUtility.SetEditorCurve(c,EditorCurveBinding.FloatCurve(path,typeof(SpriteRenderer),"m_Color.a"),AnimationCurve.Linear(0,1,duracion,0));EditorUtility.SetDirty(c);return c;}
 static void Conectar(AnimatorController c,AnimationClip clip){var sm=c.layers[0].stateMachine;var s=sm.states.FirstOrDefault(x=>x.state.name==clip.name).state;if(s==null)s=sm.AddState(clip.name);s.motion=clip;s.writeDefaultValues=true;EditorUtility.SetDirty(c);}
}
