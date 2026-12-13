using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;
public static class ProbarIntegracionFinal {
 const BindingFlags P=BindingFlags.Static|BindingFlags.NonPublic;
 static string[] claves={"jefe_derrotado_0","jefe_derrotado_1","jefe_derrotado_2","jefe_derrotado_3","padre_pasta_fase_1_superada","record_nivel_Level1_Renato","record_nivel_Level2_PadrePasta"};
 [Serializable]class Copia{public bool[] existe;public int[] valor;}
 public static void Run()=>Iniciar(Todo);
 public static void Extras()=>Iniciar(Extra);
 static IEnumerator Extra(){yield return Invocar(typeof(ProbarPadrePastaPrimeraFase),"Partida");yield return Invocar(typeof(ProbarMandoEsquivas),"RecorridoMenus");}
 static void Iniciar(Func<IEnumerator> recorrido){Directory.CreateDirectory("Logs/MandoEsquivas");Directory.CreateDirectory("Logs/IntegracionFinal");string path="Logs/IntegracionFinal/Preferencias.json";if(File.Exists(path))throw new Exception("Preferencias pendientes de restaurar");File.WriteAllText(path,JsonUtility.ToJson(new Copia{existe=claves.Select(PlayerPrefs.HasKey).ToArray(),valor=claves.Select(k=>PlayerPrefs.GetInt(k)).ToArray()}));EditorApplication.quitting+=Restaurar;Ejecutar(recorrido==Todo?"Logs/IntegracionFinal":"Logs/IntegracionExtras",recorrido);typeof(ProbarMenuPausa).GetField("limite",P).SetValue(null,EditorApplication.timeSinceStartup+650d);}
 static void Restaurar(){string path="Logs/IntegracionFinal/Preferencias.json";if(!File.Exists(path))return;var c=JsonUtility.FromJson<Copia>(File.ReadAllText(path));for(int i=0;i<claves.Length;i++)if(c.existe[i])PlayerPrefs.SetInt(claves[i],c.valor[i]);else PlayerPrefs.DeleteKey(claves[i]);PlayerPrefs.Save();File.Delete(path);}
 static IEnumerator Invocar(Type t,string metodo,params object[] a)=>(IEnumerator)t.GetMethod(metodo,P).Invoke(null,a.Length==0?null:a);
 static IEnumerator Todo(){
  yield return VisualesYContacto();
  yield return Invocar(typeof(ProbarMandoEsquivas),"Teclado");
  yield return Invocar(typeof(ProbarMejorasRenato),"PuntosDeControl");
  yield return Invocar(typeof(ProbarMejorasRenato),"FinDePartida");
  yield return Invocar(typeof(ProbarRenatoFinal),"RecorridoControles");
  PlayerPrefs.DeleteKey("jefe_derrotado_0");PlayerPrefs.DeleteKey("record_nivel_Level1_Renato");PlayerPrefs.Save();
  yield return Invocar(typeof(ProbarRenatoFinal),"RecorridoFlujo");
 }
 static IEnumerator VisualesYContacto(){
  yield return Invocar(typeof(ProbarRenatoFinal),"Cargar",true);
  var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();var mover=jugador.GetComponent<PlayerMovement>();var rb=jugador.GetComponent<Rigidbody2D>();float piso=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
  var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Jugador/Mateo/Animaciones/CaminarAtras.anim");var binding=AnimationUtility.GetObjectReferenceCurveBindings(clip).Single();var frames=AnimationUtility.GetObjectReferenceCurve(clip,binding).Select(k=>(Sprite)k.value).Distinct().ToArray();var reposo=AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Jugador/Mateo/Sprites/Mateo_Reposo.png").OfType<Sprite>().First();
  Check(frames.Length==6&&frames.All(s=>Mathf.Abs(s.bounds.min.y-reposo.bounds.min.y)<.03f),"Los seis dibujos de retroceso conservan pies alineados al reposo");
  Check(AnimationUtility.GetCurveBindings(clip).Length==0,"El clip no desplaza ni deforma el Transform");
  rb.position=new Vector2(0,piso+1.01f);rb.gravityScale=3;mover.enabled=true;
  InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=Camera.main.WorldToScreenPoint(new Vector3(7,piso+1,0))});InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.A));yield return new WaitForSeconds(.3f);
  Check(jugador.GetComponent<AnimacionAccionesMateo>().EstadoActual=="CaminarAtras"&&Mathf.Abs(rb.position.y-(piso+1))<.04f,"Retroceder cambia el dibujo conservando la altura fisica");
  yield return Capturar("Retroceso-alineado",1280,720);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());mover.enabled=false;rb.gravityScale=0;rb.linearVelocity=Vector2.zero;
  // Aísla la columna de impacto del retroceso anterior. La bala enemiga podría
  // golpear a Mateo antes de alcanzar el suelo si permanece bajo esa columna.
  rb.position=new Vector2(0,piso+1.01f);Physics2D.SyncTransforms();
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jugador/Mateo/Proyectiles/Prefabs/Bala.prefab");
  foreach(int tipo in new[]{0,1,2}){
   var b=Object.Instantiate(prefab,new Vector3(-6,piso+3,0),Quaternion.identity).GetComponent<Bullet>();if(tipo==2)b.gameObject.layer=LayerMask.NameToLayer("EnemyBullet");b.Disparar(Vector2.down);if(tipo==1)typeof(Bullet).GetMethod("VisualMoco",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(b,null);var r=b.GetComponent<VisualProyectilNeon>().Imagen;
   float fin=Time.realtimeSinceStartup+2;while(b!=null&&Time.realtimeSinceStartup<fin)yield return null;
   Check(b==null&&r!=null&&Mathf.Abs(r.transform.position.y-piso)<.015f,
    "Proyectil "+tipo+": contacto real en el suelo y efecto situado sobre la superficie. Bala retirada="+(b==null)+
    ", efecto visible="+(r!=null)+", altura="+(r!=null?r.transform.position.y.ToString():"sin efecto")+", suelo="+piso);
   yield return new WaitForSeconds(.5f);
  }
  var objetos=new System.Collections.Generic.List<RecogibleCombate>();
  foreach(string nombre in new[]{"Curacion","Cadencia"}){var pr=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Recompensas/Prefabs/Recompensa"+nombre+".prefab");var o=Object.Instantiate(pr,new Vector3(nombre=="Curacion"?-3:3,piso+.5f,0),Quaternion.identity).GetComponent<RecogibleCombate>();o.Configurar(jugador,null);objetos.Add(o);var r=o.GetComponent<SpriteRenderer>();Sprite inicial=r.sprite;bool cambio=false;float observar=Time.time+.65f;while(Time.time<observar){cambio|=r.sprite!=inicial;yield return null;}Check(cambio&&o.GetComponentsInChildren<ParticleSystem>().Length==1,nombre+": capsula animada y un solo sistema de destellos");}
  yield return Capturar("Capsulas",1280,720);yield return new WaitForSeconds(.4f);jugador.RestaurarVida(2);Check(objetos[0].IntentarRecoger()&&jugador.VidaActual==3,"La capsula roja conserva la curacion");float antes=jugador.GetComponent<PlayerShooting>().CadenciaActual;jugador.GetComponent<PlayerShooting>().enabled=true;Check(objetos[1].IntentarRecoger()&&jugador.GetComponent<PlayerShooting>().CadenciaActual<antes,"La capsula amarilla conserva el disparo rapido");
  jugador.GetComponent<PlayerShooting>().enabled=false;yield return Invocar(typeof(ProbarRenatoFinal),"Dorado");
  var fase=Object.FindFirstObjectByType<SegundaFaseRenato>();var bp=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Renato/Proyectiles/Prefabs/BalaEnemigaAbanico.prefab");var gigante=Object.Instantiate(bp,new Vector3(jugador.transform.position.x>0?-10:10,piso+4,0),Quaternion.identity).GetComponent<Bullet>();typeof(Bullet).GetMethod("DispararEnergia",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(gigante,new object[]{fase,Vector2.down,7f,75,12,0f});typeof(ProyectilRenato).GetMethod("ConfigurarGigante",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(gigante.GetComponent<ProyectilRenato>(),null);
  float limite=Time.realtimeSinceStartup+3;while(gigante!=null&&Time.realtimeSinceStartup<limite)yield return null;var residuo=GameObject.Find("Residuo sin daño");Check(gigante==null&&residuo!=null&&Mathf.Abs(residuo.transform.position.y-piso)<.015f,"El gigante impacta y salpica sobre el suelo, sin explotar antes de llegar");yield return Capturar("Impacto-gigante-suelo",1280,720);
  Check(ProgresoJuego.PuedeJugarNivel(1),"Padre Pasta sigue disponible sin derrotar a Renato");
 }
}
