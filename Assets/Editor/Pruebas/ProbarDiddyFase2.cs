using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarDiddyFase2
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static object Invocar(string nombre,params object[] args)=>typeof(DiddyGonzalez).GetMethod(nombre,Privado).Invoke(jefe,args);
    public static void Run()=>Ejecutar("Logs/Diddy-Fase2",Pruebas);
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar(); SceneManager.LoadScene("Level3_Diddy"); yield return null; yield return null;
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jugador.Invulnerable=true;
        var salud=jefe.GetComponent<Health>();
        yield return new WaitForSeconds(3f);
        Check(!jefe.Fase2Activa,"La piscina inicia en la fase original");
        salud.RecibirDanio(salud.VidaMaxima*3/4);
        yield return new WaitForSeconds(.2f);
        Check(!jefe.SegundaToma&&!jefe.Fase2Activa,"No hay transición anticipada a 65% o 25%");
        int muertesJefe=0; salud.OnMuerte+=()=>muertesJefe++;
        int vidas=SesionJuego.VidasExtra, hp=jugador.VidaActual;
        salud.RecibirDanio(salud.VidaActual);
        yield return new WaitForSeconds(1.2f);
        Check(jefe.Fase2Activa&&salud.VidaActual==salud.VidaMaxima&&muertesJefe==0,"Nueva barra sin victoria anticipada");
        Check(SesionJuego.VidasExtra==vidas&&jugador.VidaActual==hp,"La transición conserva vidas y salud de Mateo");
        Check(GameObject.Find("Arena original")!=null,"Escenario original integrado");
        Check(GameObject.Find("Punto seguro del centro")!=null,"Punto de reaparición de segunda fase");
        var ground=GameObject.Find("Ground").GetComponent<Collider2D>();
        Check(Mathf.Abs(jefe.transform.position.y-ground.bounds.max.y)<.05f,"Pies de Diddy sobre el suelo físico");
        yield return Capturar("01-Arena",1280,720);
        jefe.StopAllCoroutines(); Invocar("LimpiarFase2"); Invocar("LimpiarFlashes");
        string[] ataques={"InvocarCamaras2","Focos2","Rayo2","Embestida2","Fotografia2"};
        foreach(string ataque in ataques)
        {
            var rutina=(IEnumerator)Invocar(ataque);
            jefe.StartCoroutine(rutina);
            yield return new WaitForSeconds(ataque=="Rayo2"?2.4f:ataque=="Focos2"?2f:.8f);
            yield return Capturar(ataque,1280,720);
            yield return new WaitForSeconds(3f);
            if(ataque=="InvocarCamaras2")
            {
                var drones=Object.FindObjectsByType<CamaraRoboticaDiddy>(FindObjectsSortMode.None);
                Check(drones.Length==1,"Al 100% hay como máximo una cámara");
                var dron=drones.Single();
                var vidaDron=dron.GetComponent<Health>(); int hpJefe=salud.VidaActual;
                vidaDron.RecibirDanio(vidaDron.VidaMaxima);
                Check(!dron.GetComponent<Collider2D>().enabled&&hpJefe==salud.VidaActual,"El dron tiene vida y destrucción independientes");
                yield return new WaitForSeconds(1f);
                Check(dron==null,"El dron desaparece al terminar la destrucción");
            }
            Check(GameObject.Find("Rayo horizontal activo")==null,"Rayo sin daño residual: "+ataque);
            jefe.StopAllCoroutines(); Invocar("LimpiarFase2"); Invocar("LimpiarFlashes");
        }
        // Yellow is tested while vulnerable and inside the first advertised cone.
        jugador.Invulnerable=false; jugador.RestaurarVida(jugador.VidaMaxima);
        jugador.transform.position=new Vector3(-3f,ground.bounds.max.y+1f,0); Physics2D.SyncTransforms();
        int saludAntes=jugador.VidaActual;
        jefe.StartCoroutine((IEnumerator)Invocar("Focos2"));
        yield return new WaitForSeconds(1.3f);
        Check(jugador.VidaActual==saludAntes,"El aviso amarillo nunca causa daño");
        jefe.StopAllCoroutines(); Invocar("LimpiarFase2");
        jefe.StartCoroutine((IEnumerator)Invocar("CombateFase2"));
        int progreso=salud.VidaActual;
        jugador.RecibirDanio(jugador.VidaMaxima);
        yield return new WaitForSecondsRealtime(7f);
        Check(jugador.VidaActual>0&&!SesionJuego.EnReaparicion,"Reaparición concluye sin bucle de muerte");
        Check(jefe.Fase2Activa&&salud.VidaActual==progreso,"La reaparición conserva fase y progreso del jefe");
        Check(jugador.GetComponent<Collider2D>().bounds.min.y>=ground.bounds.max.y-.1f,"Mateo reaparece sobre suelo seguro");
        yield return Capturar("07-Reaparicion",1280,720);
        jugador.Invulnerable=true;
        salud.RecibirDanio(salud.VidaActual);
        Check(jefe.ListaTerceraFase,"Punto de integración de tercera fase disponible");
        yield return new WaitForSeconds(1.8f);
        Check(jefe.Fase3Activa&&muertesJefe==0&&Object.FindObjectsByType<CamaraRoboticaDiddy>(FindObjectsSortMode.None).Length==0,"Segunda fase limpia peligros y entra al robot sin victoria anticipada");
    }
}
