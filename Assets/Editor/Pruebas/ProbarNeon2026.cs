using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;
public static class ProbarNeon2026 {
 const BindingFlags P=BindingFlags.Static|BindingFlags.NonPublic;
 public static void Run()=>Ejecutar("Logs/Neon2026",Pruebas);
 public static void Refuerzos()=>Ejecutar("Logs/NeonRefuerzos",ComprobarRefuerzos);
 static IEnumerator ComprobarRefuerzos(){
  yield return (IEnumerator)typeof(ProbarRenatoFinal).GetMethod("Cargar",P).Invoke(null,new object[]{true});
  var jefe=Object.FindFirstObjectByType<SegundaFaseRenato>();var vida=jefe.GetComponent<Health>();var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();jugador.Invulnerable=true;vida.Invulnerable=false;vida.RecibirDanio(vida.VidaMaxima);
  yield return new WaitForSeconds(4.8f);float fin=Time.time+23;int maximo=0;bool dentro=true;var piso=GameObject.Find("Ground").GetComponent<Collider2D>().bounds;
  while(Time.time<fin){var enemigos=Object.FindObjectsByType<EnemigoMenor>(FindObjectsSortMode.None).Where(e=>e.Vida.VidaActual>0).ToArray();maximo=Mathf.Max(maximo,enemigos.Length);foreach(var e in enemigos){if(e.Entrando)continue;var b=e.GetComponent<Collider2D>().bounds;dentro &= b.min.y>=piso.max.y-.2f&&b.min.x>=piso.min.x-.2f&&b.max.x<=piso.max.x+.2f;}yield return null;}
  Check(maximo>=2,"Durante una segunda fase prolongada aparecen refuerzos progresivos");Check(maximo<=2,"El limite simultaneo de Cell Juniors se respeta");Check(dentro,"Los refuerzos activos permanecen sobre la cancha y dentro de sus limites");
  yield return ProbarMenuPausa.Capturar("Refuerzos",1280,720);
 }
 static IEnumerator Pruebas(){
  yield return (IEnumerator)typeof(ProbarRenatoFinal).GetMethod("Cargar",P).Invoke(null,new object[]{true});
  var d=RecursosNeon.Cargar();Check(d!=null&&d.controladores.Length==4,"Cuatro familias de proyectiles conectadas");
  foreach(var c in d.controladores){Check(c.animationClips.Any(a=>a.name=="Disipacion")&&c.animationClips.All(a=>AnimationUtility.GetObjectReferenceCurveBindings(a).Length>0),"Vuelo/impacto/disipacion con fotogramas reales: "+c.name);}
  var jefe=Object.FindFirstObjectByType<BossController>();var vista=jefe.GetComponent<PresentacionRenato>();
  Check(vista.Cuerpo.sprite.texture.name!="Renato_Final2026","Renato utiliza sus recursos originales");
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jugador/Mateo/Proyectiles/Prefabs/Bala.prefab");
  var b=Object.Instantiate(prefab,new Vector3(-5,1,0),Quaternion.identity).GetComponent<Bullet>();b.Disparar(Vector2.right);yield return null;
  Check(b.transform.parent==null&&b.GetComponent<VisualProyectilNeon>()!=null,"Disparo independiente con visual instalado");
  var r=b.GetComponentsInChildren<SpriteRenderer>().First(x=>x.gameObject!=b.gameObject);var primero=r.sprite;yield return new WaitForSeconds(.16f);
  Check(r.sprite!=primero,"El vuelo azul cambia de dibujo durante gameplay");
  typeof(Bullet).GetMethod("Terminar",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(b,new object[]{true});yield return null;Check(b==null&&r!=null,"Impacto retira la logica y deja terminar el efecto sin collider");
  Check(r.GetComponent<Collider2D>()==null,"El residuo no genera colisiones ni daño");yield return new WaitForSeconds(.5f);Check(r==null,"El residuo termina de forma acotada");
  foreach(int tipo in new[]{1,2}){var p=Object.Instantiate(prefab,new Vector3(-6,3,0),Quaternion.identity).GetComponent<Bullet>();p.gameObject.layer=LayerMask.NameToLayer("EnemyBullet");p.Disparar(Vector2.right);if(tipo==1)typeof(Bullet).GetMethod("VisualMoco",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(p,null);p.GetComponent<Rigidbody2D>().linearVelocity=Vector2.right;
   var v=p.GetComponentsInChildren<SpriteRenderer>().First(a=>a.gameObject!=p.gameObject);Sprite primeroTipo=v.sprite;yield return new WaitForSeconds(.15f);Check(v.sprite!=primeroTipo,"Ciclo propio en vuelo: "+tipo);yield return new WaitForSeconds(3.05f);Check(p!=null,"El proyectil sigue dentro del nivel tras superar el antiguo lifetime: "+tipo);typeof(Bullet).GetField("expira",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(p,Time.time+.03f);yield return new WaitForSeconds(.08f);Check(p==null&&v!=null,"Expiracion deja disipacion sin logica: "+tipo);yield return new WaitForSeconds(.5f);Check(v==null,"Disipacion termina: "+tipo);}
  yield return (IEnumerator)typeof(ProbarRenatoFinal).GetMethod("Dorado",P).Invoke(null,null);
  var fase=jefe.GetComponent<SegundaFaseRenato>();var salud=jefe.GetComponent<Health>();int antes=salud.VidaActual;
  Check(!jefe.RecibirDisparoRenato(100)&&salud.VidaActual==antes,"La segunda barra rechaza daño directo");
  fase.StartCoroutine((IEnumerator)typeof(SegundaFaseRenato).GetMethod("CombatirTransformado",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(fase,null));
  var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();jugador.Invulnerable=true;
  float x=jefe.transform.position.x,fin=Time.time+5;int observados=0;bool todosGigantes=true;Bullet devuelta=null;
  while(Time.time<fin){foreach(var a in Bullet.Activas.Where(a=>a!=null&&a.GetComponent<ProyectilRenato>()!=null).ToArray()){observados++;todosGigantes &= a.transform.localScale.x>1.7f;if(devuelta==null)devuelta=a;}if(devuelta!=null)break;yield return null;}
  Check(observados>0&&todosGigantes,"La emision observada de fase dos es gigante");
  yield return ProbarMenuPausa.Capturar("GiganteEnVuelo",1280,720);
  typeof(Bullet).GetMethod("Reflejar",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(devuelta,new object[]{(Vector2)salud.GetComponent<Collider2D>().bounds.center-(Vector2)devuelta.transform.position});
  Check(!devuelta.EsReflejable&&devuelta!=null,"Devolver un gigante conserva la bala y cambia su propiedad");
  fin=Time.time+5;while(salud.VidaActual==antes&&Time.time<fin)yield return null;
  Check(salud.VidaActual<antes,"El gigante devuelto reduce realmente la segunda barra");
  fin=Time.time+5;while(Time.time<fin){foreach(var a in Bullet.Activas.Where(a=>a!=null&&a.GetComponent<ProyectilRenato>()!=null)){observados++;todosGigantes &= a.transform.localScale.x>1.7f;}yield return null;}
  Check(fase.PatronesCompletados>=2,"Renato repite el ciclo de traslados");
  Check(todosGigantes&&observados>2,"Observacion continua: ningun moco pequeño durante fase dos");
  yield return ProbarMenuPausa.Capturar("Gigantes",1280,720);
  fase.StopAllCoroutines();foreach(var a in Bullet.Activas.ToArray())if(a!=null)Object.Destroy(a.gameObject);
  jugador.RestaurarVida(3);var mover=jugador.GetComponent<PlayerMovement>();var rb=jugador.GetComponent<Rigidbody2D>();rb.simulated=true;rb.gravityScale=3;rb.position=new Vector2(0,GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y+1.02f);mover.enabled=true;jugador.GetComponent<PlayerShooting>().enabled=true;
  var mouse=new UnityEngine.InputSystem.LowLevel.MouseState{position=Camera.main.WorldToScreenPoint(new Vector3(6,rb.position.y,0))};UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current,mouse);
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.A));yield return new WaitForSeconds(.3f);
  Check(jugador.GetComponent<AnimacionAccionesMateo>().EstadoActual=="CaminarAtras","Apuntar a derecha y moverse a izquierda elige retroceso real");
  bool disparoAtras=false;Action<Bullet,Vector3> registrar=(a,p)=>disparoAtras|=a.transform.parent==null;
  var evento=typeof(PlayerShooting).GetEvent("DisparoCreado",BindingFlags.Instance|BindingFlags.NonPublic);evento.GetAddMethod(true).Invoke(jugador.GetComponent<PlayerShooting>(),new object[]{registrar});
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current,mouse.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left));yield return new WaitForSeconds(.3f);
  Check(disparoAtras,"Mateo dispara proyectiles independientes mientras retrocede");yield return ProbarMenuPausa.Capturar("Retroceso",1280,720);

 }
}
