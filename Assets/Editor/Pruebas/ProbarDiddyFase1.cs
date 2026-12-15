using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarDiddyFase1
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static object Invocar(string metodo, params object[] args) => typeof(DiddyGonzalez).GetMethod(metodo,Privado).Invoke(jefe,args);
    private static IEnumerator Ataque(string metodo, params object[] args) => (IEnumerator)Invocar(metodo,args);
    public static void Run() => Ejecutar("Logs/Diddy-Fase1",Pruebas);
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();
        SceneManager.LoadScene("Level3_Diddy");
        yield return null;
        yield return null;
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jugador.Invulnerable=true;
        var salud=jefe.GetComponent<Health>();
        var animator=jefe.GetComponentInChildren<Animator>();
        var cuerpo=animator.GetComponent<SpriteRenderer>();
        var escala=cuerpo.transform.localScale;
        var posicion=jefe.transform.position;
        var collider=jefe.GetComponent<BoxCollider2D>();
        Vector2 hitbox=collider.size;
        var clips=animator.runtimeAnimatorController.animationClips.Where(c=>c.name.StartsWith("Fase1")).ToArray();
        Check(clips.Length==8,"Ocho clips nuevos en el controlador existente");
        foreach(var clip in clips)
        {
            var bindings=AnimationUtility.GetObjectReferenceCurveBindings(clip);
            var keys=AnimationUtility.GetObjectReferenceCurve(clip,bindings.Single());
            Check(keys.All(k=>k.value!=null) && keys.Select(k=>k.value).Distinct().Count()==
                (clip.name=="Fase1Idle"||clip.name=="Fase1Risa"?6:clip.name=="Fase1Danio"?4:8),clip.name+" sin frames perdidos");
            Check(AnimationUtility.GetCurveBindings(clip).Length==0,"Sin curvas de movimiento o escala: "+clip.name);
            Check(AnimationUtility.GetAnimationClipSettings(clip).loopTime==(clip.name=="Fase1Idle"),"Bucle solo en idle: "+clip.name);
        }
        yield return new WaitForSeconds(3f);
        jefe.StopAllCoroutines();
        typeof(DiddyGonzalez).GetField("accionFase1EnCurso",Privado).SetValue(jefe,false);
        Invocar("LimpiarFlashes");
        Invocar("IniciarVisualFase1","Idle",1f,0f);
        yield return null;
        Check(posicion.x<0&&!cuerpo.flipX,"Diddy a la izquierda mirando a la derecha");
        Check(cuerpo.sprite.name.StartsWith("Idle_"),"Idle sustituye a las poses antiguas");
        yield return Capturar("01-Idle",1280,720);

        // A damage reaction is allowed in idle, but repeated damage cannot restart it.
        Invocar("Reaccionar");
        yield return new WaitForSeconds(.12f);
        float progreso=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        Invocar("Reaccionar");
        yield return null;
        Check(jefe.AnimacionFase1=="Danio"&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=progreso,
            "Daño no reinicia la reacción en curso");
        yield return new WaitForSeconds(.4f);
        Check(jefe.AnimacionFase1=="Idle","Daño regresa al idle");

        int antes=jefe.ProyectilesEmitidos;
        jefe.StartCoroutine(Ataque("Flotador"));
        yield return new WaitForSeconds(.25f);
        Invocar("Reaccionar");
        Check(jefe.AnimacionFase1=="Flotador"&&jefe.ProyectilesEmitidos==antes,"Daño no interrumpe el lanzamiento ni emite antes de soltar");
        yield return new WaitForSeconds(.22f);
        Check(jefe.ProyectilesEmitidos==antes+1,"Flotador emitido en el sexto frame");
        var flotador=Bullet.Activas.FirstOrDefault(b=>b.GetComponent<SpriteRenderer>().sprite.name.StartsWith("FlotadorFX_"));
        Check(flotador!=null,"Proyectil usa la hoja independiente del flotador");
        yield return Capturar("02-Flotador",1280,720);
        yield return new WaitForSeconds(1f);
        jefe.StopAllCoroutines(); Invocar("LimpiarFlashes");
        Invocar("IniciarVisualFase1","Idle",1f,0f);

        jefe.StartCoroutine(Ataque("Piscinazo"));
        yield return new WaitForSeconds(.9f);
        Check(jefe.AnimacionFase1=="InvocarOla"&&Object.FindFirstObjectByType<OlaPiscinaDiddy>()==null,
            "Invocación anuncia la ola antes de emitirla");
        yield return new WaitForSeconds(.23f);
        Check(Object.FindFirstObjectByType<OlaPiscinaDiddy>()!=null,"Ola se emite al extender los brazos");
        yield return Capturar("03-Ola",1280,720);
        yield return new WaitForSeconds(1.3f);
        jefe.StopAllCoroutines(); Invocar("LimpiarFlashes");
        Invocar("IniciarVisualFase1","Idle",1f,0f);

        jefe.StartCoroutine(Ataque("Flashes",false));
        yield return new WaitForSeconds(.95f);
        var reticula=GameObject.Find("Reticula fotografica fase 1").GetComponent<SpriteRenderer>();
        Check(reticula.enabled&&jefe.AnimacionFase1=="Fotografia","Retícula advierte antes de fotografiar");
        yield return Capturar("04-Reticula",1280,720);
        yield return new WaitForSeconds(.35f);
        Check(!reticula.enabled&&Bullet.Activas.Any(b=>b.GetComponent<SpriteRenderer>().sprite.name.StartsWith("FlashFX_")),
            "Destello y proyectil salen al tomar la fotografía");
        yield return new WaitForSeconds(2.3f);
        jefe.StopAllCoroutines(); Invocar("LimpiarFlashes");
        Invocar("IniciarVisualFase1","Idle",1f,0f);

        // Existing ballistic attack keeps its count, trajectory and collider while using water drawings.
        antes=jefe.ProyectilesEmitidos;
        jefe.StartCoroutine(Ataque("NumerosDelSet",DiddyGonzalez.Ataque.Huevos));
        yield return new WaitForSeconds(.9f);
        Check(Bullet.Activas.Any(b=>b.GetComponent<SpriteRenderer>().sprite.name.StartsWith("AguaFX_")),"Balde usa proyectil de agua adjunto");
        yield return Capturar("05-Agua",1280,720);
        yield return new WaitForSeconds(1.5f);
        Check(jefe.ProyectilesEmitidos==antes+2,"Se conserva la cantidad del patrón balístico");
        jefe.StopAllCoroutines(); Invocar("LimpiarFlashes");
        Invocar("IniciarVisualFase1","Risa",1f,0f);
        yield return new WaitForSeconds(.8f);
        Check(jefe.AnimacionFase1=="Idle","Risa completa regresa al idle");
        Invocar("IniciarVisualFase1","Enfado",1f,0f);
        yield return new WaitForSeconds(.85f);
        Check(jefe.AnimacionFase1=="Idle","Enfado completo regresa al idle");
        Check(jefe.transform.position==posicion&&cuerpo.transform.localScale==escala&&!cuerpo.flipX,"Sin saltos de posición, escala ni orientación");
        Check(collider.size==hitbox&&salud.VidaMaxima==1800,"Hitbox y vida del jefe conservadas");
    }
}
