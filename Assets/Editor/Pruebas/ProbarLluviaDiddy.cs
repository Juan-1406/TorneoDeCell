using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarLluviaDiddy
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    public static void Run()=>Ejecutar("Logs/Diddy-Lluvia",Pruebas);
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy");yield return null;yield return null;
        yield return Tecla(Key.L);yield return null;yield return null;
        var jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        yield return Tecla(Key.I);
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();int hp=jugador.VidaActual;
        for(int i=0;i<3;i++)
        {
            yield return Tecla(Key.P);yield return null;
            var plan=(PatronLluviaDiddy)typeof(DiddyGonzalez).GetProperty("PlanLluvia3",Privado).GetValue(jefe);
            Check(jefe.LluviaEnCurso3&&(int)plan.Variante==i,"P ejecuta variante "+(char)('A'+i));
            Check(plan.Impactos.Length==8,"Ocho misiles por lluvia");
            if(i==0)
            {
                yield return Tecla(Key.Escape);yield return new WaitForSecondsRealtime(.3f);
                Check(SesionJuego.EnPausa&&jefe.LluviaEnCurso3,"Pausa conserva el ataque sin avanzar");
                yield return Tecla(Key.Escape);
            }
            yield return new WaitForSeconds(.75f);
            foreach(var misil in Object.FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None))
            {
                if(!(bool)typeof(ProyectilRobotDiddy).GetField("lluvia",Privado).GetValue(misil))continue;
                var prop=misil.transform.Find("Propulsion del misil");
                Check(prop!=null&&Vector2.Dot(prop.position-misil.transform.position,misil.GetComponent<Rigidbody2D>().linearVelocity)<0,"Propulsion detras del misil");
                Check(!misil.GetComponent<AnimadorSpriteDiddy>().enabled&&prop.GetComponent<AnimadorSpriteDiddy>().enabled,"Cuerpo estable y llama animada");
            }
            float limite=Time.realtimeSinceStartup+14f;
            while(jefe.LluviaEnCurso3&&Time.realtimeSinceStartup<limite)yield return null;
            yield return null;
            Check(!jefe.LluviaEnCurso3&&jefe.ImpactosLluvia3==8,"Ocho impactos ordenados y cierre completo en variante "+i);
            Check(jugador.VidaActual==hp,"Invulnerabilidad existente protege contra impactos y explosiones");
            Check(!Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r=>r.name=="Impacto anunciado"),"Avisos retirados al impactar");
        }
        yield return Tecla(Key.P);yield return new WaitForSeconds(.9f);
        var lanzador=jefe.ComponentesRobot3[0];lanzador.Salud.RecibirDanio(lanzador.Salud.VidaActual);
        yield return null;
        Check(!jefe.LluviaEnCurso3,"Romper lanzador cancela lluvia y avisos");
        yield return Tecla(Key.P);yield return null;
        Check(!jefe.LluviaEnCurso3,"P no reactiva un lanzador destruido");
        yield return Tecla(Key.O);yield return null;yield return null;
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        yield return Tecla(Key.P);yield return new WaitForSeconds(1f);
        // Release editor protection, then exercise the existing death/respawn system.
        yield return Tecla(Key.I);jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jugador.Invulnerable=false;jugador.RecibirDanio(jugador.VidaActual);
        yield return null;
        Check(!jefe.LluviaEnCurso3,"Perder vida cancela la lluvia");
        Check(!Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(r=>r.name=="Impacto anunciado"),"Reaparicion sin avisos heredados");
    }
}
