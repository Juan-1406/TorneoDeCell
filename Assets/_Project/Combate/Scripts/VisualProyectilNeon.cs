using UnityEngine;
[DisallowMultipleComponent]
public sealed class VisualProyectilNeon : MonoBehaviour {
 private SpriteRenderer original, imagen; private Animator animator; private TrailRenderer trail;
 private RecursosNeon datos; private int tipo; private bool final; private ParticleSystem gotas;
 public bool Finalizado=>final;
 internal static bool AnimaDisparoMateo(string escena) => escena == "Level1_Renato" || escena == "Level2_PadrePasta" || escena == "Level3_Diddy";
 public static VisualProyectilNeon Instalar(Bullet bala,int categoria) {
  string escena = bala.gameObject.scene.name;
  if (categoria == 0 ? !AnimaDisparoMateo(escena) : escena != "Level1_Renato") return null;
  var recursos = RecursosNeon.Cargar();
  if (recursos == null || recursos.controladores == null || categoria < 0 || categoria >= recursos.controladores.Length ||
      recursos.controladores[categoria] == null) return null;
  var v=bala.GetComponent<VisualProyectilNeon>();if(v==null)v=bala.gameObject.AddComponent<VisualProyectilNeon>();
  v.Configurar(categoria, recursos);return v;
 }
 private void Configurar(int categoria, RecursosNeon recursos) {
  datos=recursos;tipo=categoria;
  if(imagen==null){original=GetComponent<SpriteRenderer>();var go=new GameObject("Proyectil por fotogramas");go.transform.SetParent(transform,false);
   imagen=go.AddComponent<SpriteRenderer>();imagen.sharedMaterial=original.sharedMaterial;imagen.sortingLayerID=original.sortingLayerID;imagen.sortingOrder=original.sortingOrder;
   animator=go.AddComponent<Animator>();animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
   trail=go.AddComponent<TrailRenderer>();trail.sharedMaterial=original.sharedMaterial;trail.time=.13f;trail.startWidth=.09f;trail.endWidth=0;trail.minVertexDistance=.06f;trail.sortingOrder=imagen.sortingOrder-1;
  }
  imagen.transform.localRotation=Quaternion.identity;
  original.forceRenderingOff=true;animator.runtimeAnimatorController=datos.controladores[tipo];animator.Play("Vuelo",0,0);animator.Update(0);
  // Las animaciones nunca alteran escala o collider de la bala.
  imagen.transform.localScale=Vector3.one*(tipo==2?1.35f:2f)/Mathf.Max(.01f,Mathf.Abs(transform.lossyScale.x));
  Color color=tipo==0?Color.cyan:tipo==1?new Color(.6f,1,.1f):new Color(.8f,.3f,1);trail.startColor=color*.6f;trail.endColor=Color.clear;
  if(gotas==null){gotas=imagen.gameObject.AddComponent<ParticleSystem>();gotas.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=gotas.main;main.maxParticles=12;main.startLifetime=.2f;main.startSize=.035f;main.startSpeed=.25f;main.simulationSpace=ParticleSystemSimulationSpace.World;var e=gotas.emission;e.rateOverTime=8;var r=gotas.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=original.sharedMaterial;r.sortingOrder=imagen.sortingOrder-1;}var m=gotas.main;m.startColor=color;gotas.Play();
 }
 public SpriteRenderer Imagen=>imagen;
 internal void AplicarIdentidadJugador(int indiceJugador)
 {
     if (tipo != 0 || indiceJugador != 1 || imagen == null) return;
     var aspecto = AspectoCooperativo.Cargar();
     if (aspecto == null || aspecto.proyectilRojo == null) return;
     imagen.sharedMaterial = aspecto.proyectilRojo;
     Color color = ConfiguracionCooperativo.ColorMateo2;
     trail.startColor = color * .6f;
     if (gotas != null) { var principal = gotas.main; principal.startColor = color; }
 }
 internal void DibujarBaba(Sprite cuadro, float ancho, bool horizontal)
 {
     animator.enabled = false;
     imagen.sprite = cuadro;
     imagen.transform.localScale = Vector3.one * (ancho / (cuadro.bounds.size.x * Mathf.Abs(transform.lossyScale.x)));
     if (horizontal) imagen.transform.rotation = Quaternion.identity;
     else imagen.transform.localRotation = Quaternion.identity;
 }
 public void FijarContacto(Vector2 punto){if(imagen!=null)imagen.transform.position=punto;}
 public void Reflejar()
 {
     if (imagen == null) return;
     if (!animator.enabled)
     {
         animator.enabled = true;
         imagen.transform.localRotation = Quaternion.identity;
         imagen.transform.localScale = Vector3.one * (2f / Mathf.Abs(transform.lossyScale.x));
         animator.Play("Vuelo", 0, 0f);
         animator.Update(0f);
     }
     imagen.color = new Color(.45f, 1, 1);
     trail.startColor = Color.cyan;
 }
 public void Terminar(bool impacto) {
  if(final)return;final=true;if(imagen==null)return;
  var go=imagen.gameObject;go.transform.SetParent(null,true);go.transform.rotation=Quaternion.identity;trail.emitting=false;
  if(!animator.enabled)go.transform.localScale=Vector3.one*2f;
  if(gotas!=null)gotas.Stop();
  animator.enabled=true;animator.Play(impacto?"Impacto":"Disipacion",0,0);animator.Update(0);Destroy(go,.42f);
 }
 public static void Destello(Vector3 p,int tipo,float escala=.3f,int indiceJugador=0){var d=RecursosNeon.Cargar();if(d==null)return;var g=new GameObject("Carga o salida de energia");g.transform.position=p;g.transform.localScale=Vector3.one*escala;var r=g.AddComponent<SpriteRenderer>();r.sortingOrder=30;if(tipo==0&&indiceJugador==1)r.sharedMaterial=AspectoCooperativo.Cargar()?.proyectilRojo;var a=g.AddComponent<Animator>();a.runtimeAnimatorController=d.controladores[tipo];a.Play("Impacto",0,0);Destroy(g,.32f);}
 private void OnDisable(){if(imagen!=null&&!final)Destroy(imagen.gameObject);}
}
