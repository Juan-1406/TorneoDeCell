using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarFichasDiddy
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    public static void Run()=>Ejecutar("Logs/Diddy-Fichas",Pruebas);
    private static bool Ficha(ProyectilRobotDiddy p)=>(bool)typeof(ProyectilRobotDiddy).GetField("fichaPatron",Privado).GetValue(p);
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy");yield return null;yield return null;
        yield return Tecla(Key.L);yield return null;yield return null;yield return Tecla(Key.I);
        var jefe=Object.FindFirstObjectByType<DiddyGonzalez>();var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();int hp=jugador.VidaActual;
        int[] cantidades={3,15,29};
        for(int patron=0;patron<3;patron++)
        {
            yield return Tecla(Key.T);yield return null;
            Check(jefe.RafagaFichasEnCurso3&&(int)jefe.UltimoPatronFichas3==patron,"T selecciona "+(char)('A'+patron));
            var cuerpo=(SpriteRenderer)typeof(DiddyGonzalez).GetField("cuerpo",Privado).GetValue(jefe);
            Check(cuerpo.enabled&&jefe.GetComponentInChildren<VisualModularRobotDiddy>()==null,"Robot completo visible sin adaptador modular");
            var baseFija=cuerpo.transform;
            Vector3 anclaBase=baseFija.position,escalaBase=baseFija.lossyScale;
            yield return new WaitForSeconds(1.3f);
            Check(!Object.FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None).Any(Ficha),"Palma anuncia antes de emitir fichas");
            yield return new WaitForSeconds(.4f);
            Check(Vector3.Distance(baseFija.position,anclaBase)<.001f&&Vector3.Distance(baseFija.lossyScale,escalaBase)<.001f,"Base estable durante preparacion y disparo");
            var fichas=Object.FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None).Where(Ficha).ToArray();
            Check(fichas.Length>0,"Patron genera fichas con el proyectil existente");
            foreach(var ficha in fichas)
            {
                var caja=ficha.GetComponent<CircleCollider2D>();if(!caja.enabled)continue;
                foreach(var plataforma in Object.FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None))
                    Check(Physics2D.GetIgnoreCollision(caja,plataforma.GetComponent<Collider2D>()),"Ficha atraviesa las plataformas locales");
                Check(ficha.GetComponent<Rigidbody2D>().linearVelocity.magnitude>11f,"Velocidad de ficha armada");
            }
            if(patron==1)
            {
                yield return Tecla(Key.Escape);float antes=Time.time;
                yield return new WaitForSecondsRealtime(.25f);Check(SesionJuego.EnPausa&&Time.time==antes,"Pausa congela el ataque");
                yield return Tecla(Key.Escape);
            }
            float limite=Time.realtimeSinceStartup+15;
            while(jefe.RafagaFichasEnCurso3&&Time.realtimeSinceStartup<limite)yield return null;
            yield return null;
            Check(!jefe.RafagaFichasEnCurso3&&jefe.FichasPatronEmitidas3==cantidades[patron],"Patron termina completamente con cantidad prevista");
            Check(!Object.FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None).Any(Ficha),"Sin fichas residuales antes de otro ataque");
            Check(jugador.VidaActual==hp,"Invulnerabilidad existente conserva salud");
        }
        // These attacks were independent of all three destructible offensive parts.
        for(int i=0;i<3;i++)jefe.ComponentesRobot3[i].Salud.RecibirDanio(jefe.ComponentesRobot3[i].Salud.VidaActual);
        yield return Tecla(Key.T);yield return null;
        Check(jefe.RafagaFichasEnCurso3,"Fichas conservan independencia de lanzador, nucleo y tragamonedas");
        yield return Tecla(Key.O);yield return null;yield return null;
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        Check(!jefe.RafagaFichasEnCurso3&&!Object.FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None).Any(Ficha),"Reinicio limpia fichas y guias");
        yield return Tecla(Key.P);yield return null;Check(jefe.LluviaEnCurso3,"Se conserva P para lluvia");
        yield return Tecla(Key.T);yield return new WaitForSeconds(.95f);yield return Tecla(Key.I);
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();jugador.Invulnerable=false;jugador.RecibirDanio(jugador.VidaActual);
        yield return null;
        Check(!jefe.RafagaFichasEnCurso3&&!Object.FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None).Any(Ficha),"Muerte cancela fichas y preparacion");
    }
}
