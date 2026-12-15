using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarRayoPortalesDiddy
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    public static void Run()=>Ejecutar("Logs/Diddy-RayoPortales",Pruebas);
    private static DiddyGonzalez Jefe=>Object.FindFirstObjectByType<DiddyGonzalez>();
    private static IEnumerator EsperarDisparo(DiddyGonzalez jefe)
    {
        float limite=Time.realtimeSinceStartup+12f;
        while(!jefe.RayoPortalesDaniando3&&Time.realtimeSinceStartup<limite)yield return null;
        Check(jefe.RayoPortalesDaniando3,"El rayo comienza despues de su advertencia");
    }
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy");yield return null;yield return null;
        yield return Tecla(Key.L);yield return null;yield return null;yield return Tecla(Key.I);
        for(int patron=0;patron<3;patron++)
        {
            yield return Tecla(Key.Y);yield return null;
            var jefe=Jefe;var plan=jefe.PlanRayo3;
            Check(jefe.RayoPortalesEnCurso3&&(int)jefe.UltimoPatronRayo3==patron,"Y selecciona "+(char)('A'+patron));
            var raiz=GameObject.Find("Energia redirigida - rayo normal");
            Check(raiz.GetComponentsInChildren<Collider2D>().Length==0,"Portales y avisos sin colisiones fisicas");
            Check(!jefe.RayoPortalesDaniando3,"Preparacion no activa el dano");
            var cuerpo=(SpriteRenderer)typeof(DiddyGonzalez).GetField("cuerpo",Privado).GetValue(jefe);
            Vector3 baseRobot=jefe.transform.position;
            yield return EsperarDisparo(jefe);
            Check(jefe.transform.position==baseRobot&&cuerpo.enabled,"Robot completo conserva base fija");
            var salida=raiz.transform.Find("Portal salida del rayo");
            Check(Vector2.Distance(salida.position,new Vector2(plan.InicioX,plan.InicioY))<.001f,"Portal de salida coincide con advertencia");
            var rayo=raiz.transform.Find("Rayo de salida activo").GetComponent<SpriteRenderer>();
            Check(AssetDatabase.GetAssetPath(rayo.sprite).EndsWith("Fase3/Efectos/Sprites/Rayo.png")&&rayo.sharedMaterial.shader.name=="Sprites/Default","Rayo usa su arte animado original sin material de blanqueo");
            Check(raiz.GetComponentsInChildren<SpriteRenderer>().Count(r=>r.name.StartsWith("Portal "))==2,"Un par de portales para un unico rayo");
            var h=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
            var rb=h.GetComponent<Rigidbody2D>();Vector2 anterior=rb.position;
            rb.position+=Vector2.left*1.5f;Physics2D.SyncTransforms();yield return null;
            Check(jefe.PlanRayo3==plan&&Vector2.Distance(salida.position,new Vector2(plan.InicioX,plan.InicioY))<.001f,"Salida no persigue a Mateo despues de seleccionar posicion");
            rb.position=anterior;
            if(patron==2)
            {
                yield return Tecla(Key.I);
                h.RestaurarVida(h.VidaMaxima);
                rb.position=new Vector2(plan.InicioX,(plan.InicioY+plan.FinY)*.5f);Physics2D.SyncTransforms();
                var aplicar=typeof(DiddyGonzalez).GetMethod("AplicarDanioRayoPortales3",Privado);
                int salud=h.VidaActual;aplicar.Invoke(jefe,null);int trasContacto=h.VidaActual;
                Check(trasContacto<salud,"Segmento activo realmente aplica dano");
                aplicar.Invoke(jefe,null);Check(h.VidaActual==trasContacto,"Contacto repetido no vacia salud instantaneamente");
                var plazos=(System.Collections.IDictionary)typeof(DiddyGonzalez).GetField("danioPortalesHasta3",Privado).GetValue(jefe);
                plazos.Clear();h.RestaurarVida(h.VidaMaxima);h.Invulnerable=true;
                aplicar.Invoke(jefe,null);Check(h.VidaActual==h.VidaMaxima,"Invulnerabilidad bloquea rayo");h.Invulnerable=false;
                var parry=h.GetComponent<PlayerParry>();var activo=typeof(PlayerParry).GetField("parryActivo",Privado);
                activo.SetValue(parry,true);aplicar.Invoke(jefe,null);
                Check(h.VidaActual==h.VidaMaxima,"Ventana de escudo bloquea sin reflejar el rayo");activo.SetValue(parry,false);
                rb.position=anterior;Physics2D.SyncTransforms();yield return Tecla(Key.I);
            }
            if(patron==0)
            {
                yield return Tecla(Key.Escape);float antes=Time.time;var punto=salida.position;
                yield return new WaitForSecondsRealtime(.2f);
                Check(SesionJuego.EnPausa&&Time.time==antes&&salida.position==punto,"Pausa congela reloj y portales");
                yield return Tecla(Key.Escape);
            }
            yield return Capturar("RayoPortal"+(char)('A'+patron),1280,720);
            float limite=Time.realtimeSinceStartup+10f;
            while(jefe.RayoPortalesEnCurso3&&Time.realtimeSinceStartup<limite)yield return null;
            Check(!jefe.RayoPortalesDaniando3&&GameObject.Find("Energia redirigida - rayo normal")==null,"Cierre limpia energia y toda advertencia");
            yield return new WaitForSeconds(1.6f);
        }
        yield return Tecla(Key.Y);yield return null;
        Jefe.ComponentesRobot3[2].Salud.RecibirDanio(Jefe.ComponentesRobot3[2].Salud.VidaActual);
        Check(!Jefe.RayoPortalesEnCurso3&&!Jefe.RayoPortalesDaniando3,"Nucleo destruido cancela preparacion inmediatamente");
        yield return null;yield return Tecla(Key.Y);yield return null;
        Check(!Jefe.RayoPortalesEnCurso3,"Y respeta nucleo destruido");
        yield return Tecla(Key.O);yield return null;yield return null;
        yield return Tecla(Key.Y);yield return EsperarDisparo(Jefe);
        Jefe.ComponentesRobot3[2].Salud.RecibirDanio(Jefe.ComponentesRobot3[2].Salud.VidaActual);
        Check(!Jefe.RayoPortalesDaniando3&&GameObject.Find("Energia redirigida - rayo normal")==null,"Nucleo destruido cancela disparo en el mismo fotograma");
        yield return Tecla(Key.O);yield return null;yield return null;
        yield return Tecla(Key.Y);yield return EsperarDisparo(Jefe);
        yield return Tecla(Key.I);
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();jugador.Invulnerable=false;
        jugador.RecibirDanio(jugador.VidaActual);yield return null;
        Check(!Jefe.RayoPortalesDaniando3&&GameObject.Find("Energia redirigida - rayo normal")==null,"Muerte elimina rayos antes de reaparecer");
        yield return Tecla(Key.O);yield return null;yield return null;
        yield return Tecla(Key.Y);yield return null;yield return Tecla(Key.K);yield return null;yield return null;
        Check(!Jefe.Fase3Activa&&GameObject.Find("Energia redirigida - rayo normal")==null,"Cambio de fase limpia portales");
        yield return Tecla(Key.L);yield return null;yield return null;
        Check(Jefe.ComponentesRobot3.All(p=>!p.Destruido),"Reentrada restaura componentes");
        yield return Tecla(Key.P);yield return null;Check(Jefe.LluviaEnCurso3,"P conserva lluvia");
        yield return Tecla(Key.T);yield return null;Check(Jefe.RafagaFichasEnCurso3&&!Jefe.RayoPortalesEnCurso3,"T conserva fichas sin solapar el rayo");
        SceneManager.LoadScene("LevelSelect");yield return null;yield return null;
        Check(GameObject.Find("Energia redirigida - rayo normal")==null,"Salida del nivel limpia efectos");
    }
}
