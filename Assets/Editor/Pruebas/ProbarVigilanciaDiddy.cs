using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarVigilanciaDiddy
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    private static DiddyGonzalez Jefe=>Object.FindFirstObjectByType<DiddyGonzalez>();
    private static CamaraRoboticaDiddy[] Drones=>Object.FindObjectsByType<CamaraRoboticaDiddy>(FindObjectsSortMode.None).Where(d=>d.DisponibleVigilancia3).ToArray();
    public static void Run()=>Ejecutar("Logs/Diddy-Vigilancia",Pruebas);
    private static IEnumerator Derribar(CamaraRoboticaDiddy dron)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jugador/Mateo/Proyectiles/Prefabs/Bala.prefab");
        for(int i=0;i<4;i++)
        {
            // A stationary contact probe isolates the original bullet's damage/collision
            // pipeline from prediction of a moving camera; no projectile stats change.
            Object.Instantiate(prefab,dron.transform.position,Quaternion.identity).GetComponent<Bullet>().Disparar(Vector2.zero);
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
        }
        Check(dron.GetComponent<Health>().VidaActual==0&&!dron.DisponibleVigilancia3,"Cuatro balas normales destruyen dron y cancelan disparo");
    }
    private static IEnumerator Pruebas()
    {
        SesionJuego.Reiniciar();ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy");yield return null;yield return null;
        yield return Tecla(Key.L);yield return null;yield return null;yield return Tecla(Key.I);
        for(int patron=0;patron<3;patron++)
        {
            yield return Tecla(Key.H);yield return null;
            var jefe=Jefe;float inicio=Time.time;
            Check(jefe.VigilanciaEnCurso3&&(int)jefe.UltimoPatronVigilancia3==patron,"H selecciona "+(char)('A'+patron));
            yield return new WaitForSeconds(.7f);Check(Drones.Length==0,"Anticipacion antes del despliegue");
            yield return new WaitForSeconds(1f);
            Check(Drones.Length==(patron==0?3:2),"Cantidad propia del patron");
            var camaras=Drones;
            foreach(var d in camaras)
            {
                Check(d.GetComponent<Collider2D>().isTrigger&&d.GetComponent<Health>().VidaActual==40,"Hitbox no solida y salud individual");
                Check(d.GetComponentsInChildren<SpriteRenderer>().Any(r=>AssetDatabase.GetAssetPath(r.sprite).EndsWith("Fase3/Drones/Sprites/DronIdle.png")),"Sprite original de vigilancia");
            }
            if(patron==0)
            {
                yield return Tecla(Key.Escape);float tiempo=Time.time;Vector3 p=camaras[0].transform.position;
                yield return new WaitForSecondsRealtime(.2f);Check(Time.time==tiempo&&camaras[0].transform.position==p,"Pausa congela despliegue");
                yield return Tecla(Key.Escape);
                float limite=Time.realtimeSinceStartup+9;
                while(jefe.EstadoRobot3=="Despliegue de drones"&&Time.realtimeSinceStartup<limite)yield return null;
                yield return Capturar("VigilanciaA-Formacion",1280,720);
                foreach(var d in camaras)yield return Derribar(d);
                Check(jefe.EstadoRobot3=="Recuperacion","Destruir todas las camaras inicia recuperacion");
            }
            if(patron==2)
            {
                float limite=Time.realtimeSinceStartup+9;
                while(jefe.DisparosVigilancia3==0&&Time.realtimeSinceStartup<limite)yield return null;
                yield return Capturar("VigilanciaC-Coordinada",1280,720);
            }
            if(patron==1)
            {
                float limite=Time.realtimeSinceStartup+9;
                while(!jefe.FotoVigilanciaFijada3&&Time.realtimeSinceStartup<limite)yield return null;
                Check(jefe.FotoVigilanciaFijada3,"Foto pasa de seguimiento a fijacion");Bounds zona=jefe.ZonaFotoVigilancia3;
                var rb=GameObject.FindGameObjectWithTag("Player").GetComponent<Rigidbody2D>();Vector2 antes=rb.position;rb.position+=Vector2.left*2;
                yield return new WaitForSeconds(.15f);Check(jefe.ZonaFotoVigilancia3.center==zona.center,"Foto fijada deja de seguir al jugador");rb.position=antes;
                yield return Capturar("VigilanciaB-Fijada",1280,720);
            }
            float fin=Time.realtimeSinceStartup+14;
            while(jefe.VigilanciaEnCurso3&&Time.realtimeSinceStartup<fin)yield return null;
            Check(!jefe.VigilanciaEnCurso3&&Drones.Length==0&&GameObject.Find("Vigilancia coordinada de la azotea")==null,"Final elimina camaras, efectos y avisos");
            if(patron>0)Check(jefe.DisparosVigilancia3>=(patron==1?2:6),"Secuencia completa con configuracion inicial");
            if(patron>0)Check(Time.time-inicio<11f,"Duracion acotada con recuperacion");
        }
        yield return Tecla(Key.H);yield return new WaitForSeconds(1.8f);yield return Tecla(Key.O);yield return null;yield return null;
        Check(Drones.Length==0&&!Jefe.VigilanciaEnCurso3,"Reinicio limpia despliegue");
        yield return Tecla(Key.H);yield return new WaitForSeconds(1.8f);yield return Tecla(Key.I);
        var salud=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();salud.Invulnerable=false;salud.RecibirDanio(salud.VidaActual);yield return null;
        Check(Drones.Length==0&&!Jefe.VigilanciaEnCurso3,"Muerte cancela camaras inmediatamente");
        yield return Tecla(Key.O);yield return null;yield return null;yield return Tecla(Key.H);yield return new WaitForSeconds(1.8f);
        yield return Tecla(Key.K);yield return null;yield return null;Check(Drones.Length==0&&!Jefe.Fase3Activa,"Cambio de fase elimina vigilancia");
        yield return Tecla(Key.L);yield return null;yield return null;
        yield return Tecla(Key.P);yield return null;Check(Jefe.LluviaEnCurso3,"P conserva lluvia");
        yield return Tecla(Key.T);yield return null;Check(Jefe.RafagaFichasEnCurso3,"T conserva fichas");
        yield return Tecla(Key.Y);yield return null;Check(Jefe.RayoPortalesEnCurso3,"Y conserva portales");
        SceneManager.LoadScene("LevelSelect");yield return null;yield return null;
        Check(GameObject.Find("Vigilancia coordinada de la azotea")==null,"Salida del nivel sin efectos residuales");
    }
}
