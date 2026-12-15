using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object=UnityEngine.Object;

public static class ProbarDiddyFase3
{
    private const BindingFlags Privado=BindingFlags.Instance|BindingFlags.NonPublic;
    private static DiddyGonzalez jefe;
    private static object Invocar(string nombre,params object[] args)=>typeof(DiddyGonzalez).GetMethod(nombre,Privado).Invoke(jefe,args);
    public static void Run()=>Ejecutar("Logs/Diddy-Fase3",Pruebas);
    [MenuItem("Torneo de Cell/Diddy/Validar recursos de tercera fase")]
    public static void Validar()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Diddy/Prefabs/DiddyGonzalez.prefab");
        var so=new SerializedObject(prefab.GetComponent<DiddyGonzalez>());var recursos=so.FindProperty("recursosFase3");
        if(recursos.arraySize!=58)throw new System.InvalidOperationException("Se esperan 58 recursos de fase 3.");
        for(int i=0;i<recursos.arraySize;i++)
        {
            var r=recursos.GetArrayElementAtIndex(i);var frames=r.FindPropertyRelative("cuadros");
            if(frames.arraySize==0)throw new System.InvalidOperationException("Recurso vacio");
            for(int j=0;j<frames.arraySize;j++)if(frames.GetArrayElementAtIndex(j).objectReferenceValue==null)throw new System.InvalidOperationException("Sprite perdido: "+r.FindPropertyRelative("nombre").stringValue);
        }
        var clips=prefab.GetComponentInChildren<Animator>().runtimeAnimatorController.animationClips.Where(c=>c.name.StartsWith("Fase3")).ToArray();
        if(clips.Length!=19)throw new System.InvalidOperationException("Se esperan 19 clips de robot.");
        foreach(var c in clips)
        {
            if(AnimationUtility.GetCurveBindings(c).Length!=0)throw new System.InvalidOperationException("Curvas de movimiento inesperadas: "+c.name);
        }
        Debug.Log("DIDDY_FASE3_RECURSOS_VALIDOS");
    }
    private static IEnumerator Pruebas()
    {
        Validar();SesionJuego.Reiniciar();ProgresoJuego.EstablecerDesbloqueoPruebas(true);
        SceneManager.LoadScene("Level3_Diddy");yield return null;yield return new WaitForSeconds(3f);
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();jugador.Invulnerable=true;
        var salud=jefe.GetComponent<Health>();int hpJugador=jugador.VidaActual,vidas=SesionJuego.VidasExtra,muertes=0;
        salud.OnMuerte+=()=>muertes++;
        Check(!jefe.Fase2Activa&&!jefe.Fase3Activa,"Inicio en piscina");
        salud.RecibirDanio(salud.VidaActual);yield return new WaitForSeconds(1.3f);
        Check(jefe.Fase2Activa&&muertes==0,"Primera barra cambia a centro de apuestas");
        salud.RecibirDanio(salud.VidaActual);yield return new WaitForSeconds(.15f);
        yield return Tecla(UnityEngine.InputSystem.Key.Escape);yield return null;
        var velo=(Image)typeof(DiddyGonzalez).GetField("fundidoFase2",Privado).GetValue(jefe);
        Check(SesionJuego.EnPausa&&velo!=null&&!velo.canvas.enabled,"Pausa visible por encima del fundido de fase 3");
        yield return Tecla(UnityEngine.InputSystem.Key.Escape);
        yield return new WaitForSeconds(4f);
        Check(jefe.Fase3Activa&&!jefe.Fase2Activa&&muertes==0,"Segunda barra entra a robot sin victoria anticipada");
        Check(jugador.VidaActual==hpJugador&&SesionJuego.VidasExtra==vidas,"Transiciones conservan salud y vidas");
        Check(jefe.ComponentesRobot3.Count==4,"Cuatro componentes independientes");
        Check(jefe.ComponentesRobot3.Sum(p=>p.Salud.VidaActual)==salud.VidaActual,"Barra principal igual a suma de componentes");
        var cabina=jefe.ComponentesRobot3[3];int hpCabina=cabina.Salud.VidaActual;
        Check(!cabina.Salud.RecibirDanio(50)&&cabina.Salud.VidaActual==hpCabina,"Cabina protegida hasta destruir componentes");
        Check(Object.FindObjectsByType<PlatformEffector2D>(FindObjectsSortMode.None).Count(p=>p.name.StartsWith("Plataforma industrial"))==2,"Dos plataformas industriales de un sentido");
        yield return Capturar("01-Robot",1280,720);
        jefe.StopAllCoroutines();Invocar("LimpiarPeligrosRobot3");
        // Both player and enemy bullets must pass through the local platforms,
        // while their existing Ground layer/one-way support remains in place.
        var plataformas=Object.FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None);
        var pruebaBala=Object.Instantiate((Bullet)typeof(DiddyGonzalez).GetField("flashPrefab",Privado).GetValue(jefe),new Vector3(11f,6f),Quaternion.identity);
        pruebaBala.Disparar(Vector2.right);
        yield return new WaitForFixedUpdate();yield return null;
        Check(plataformas.All(p=>Physics2D.GetIgnoreCollision(p.GetComponent<Collider2D>(),pruebaBala.GetComponent<CircleCollider2D>())),"Plataformas ignoran proyectiles enemigos sin cambiar la matriz global");
        Object.Destroy(pruebaBala.gameObject);
        int antes=salud.VidaActual;
        jefe.ComponentesRobot3[2].Salud.RecibirDanio(17);
        Check(antes-salud.VidaActual==17,"Danio de componente transferido una sola vez al total");
        var disparoJugador=new SerializedObject(jugador.GetComponent<PlayerShooting>());
        var prefabBala=(GameObject)disparoJugador.FindProperty("balaPrefab").objectReferenceValue;
        var pasoJugador=Object.Instantiate(prefabBala,new Vector3(11f,6f),Quaternion.identity).GetComponent<Bullet>();
        pasoJugador.Disparar(Vector2.right);yield return new WaitForFixedUpdate();yield return null;
        Check(plataformas.All(p=>Physics2D.GetIgnoreCollision(p.GetComponent<Collider2D>(),pasoJugador.GetComponent<Collider2D>())),"Plataformas permiten disparos reales de Mateo");
        Object.Destroy(pasoJugador.gameObject);
        int antesBala=salud.VidaActual,antesParte=jefe.ComponentesRobot3[2].Salud.VidaActual;
        var bala=Object.Instantiate(prefabBala,jefe.ComponentesRobot3[2].transform.position+Vector3.right*2f,Quaternion.identity).GetComponent<Bullet>();
        bala.Disparar(Vector2.left);yield return new WaitForSeconds(.5f);
        int recibido=antesParte-jefe.ComponentesRobot3[2].Salud.VidaActual;
        Check(recibido>0&&antesBala-salud.VidaActual==recibido,"Proyectil real impacta una pieza sin duplicar el danio total");
        // Exercise every attack at a forced difficulty stage; this is not a balance assertion.
        typeof(DiddyGonzalez).GetProperty("EtapaRobot3").SetValue(jefe,3);
        float[] duraciones={5.5f,4f,4f,2.5f,2.1f,1.4f,8f,6f,3f,20f};
        for(int i=0;i<=9;i++)
        {
            jefe.StartCoroutine((IEnumerator)Invocar("EjecutarAtaqueRobot3",(DiddyGonzalez.AtaqueRobot)i));
            yield return new WaitForSeconds(i==2?2f:.8f);
            yield return Capturar("Ataque-"+i,1280,720);
            yield return new WaitForSeconds(duraciones[i]);
            Check(jefe.isActiveAndEnabled,"Ataque "+i+" ejecutado sin deshabilitar jefe");
            jefe.StopAllCoroutines();Invocar("LimpiarPeligrosRobot3");
        }
        var misilActivo=(Bullet)Invocar("EmitirRobot3","MisilDirigido",(Vector2)jefe.transform.position+Vector2.up*7,Vector2.right,4f,6f,1.3f,false,true,true,false,0f);
        var misil=jefe.ComponentesRobot3[0];misil.Salud.RecibirDanio(misil.Salud.VidaActual);
        Check(misilActivo==null||!misilActivo.gameObject.activeInHierarchy,"Destruir lanzador cancela sus misiles activos");
        Check(!(bool)Invocar("DisponibleRobot3",0)&&!(bool)Invocar("DisponibleRobot3",1),"Destruir lanzador desactiva ambos ataques de misiles");
        int totalAntes=salud.VidaActual;int etapaAntes=jefe.EtapaRobot3;
        jefe.StartCoroutine((IEnumerator)Invocar("CombateRobot3"));
        jugador.Invulnerable=false;jugador.RecibirDanio(jugador.VidaActual);
        yield return new WaitForSecondsRealtime(7f);
        Check(jugador.VidaActual>0&&!SesionJuego.EnReaparicion,"Reaparicion concluye");
        Check(jefe.Fase3Activa&&salud.VidaActual==totalAntes&&misil.Destruido&&jefe.EtapaRobot3==etapaAntes,"Reaparicion preserva componentes, salud y etapa");
        Check(jugador.transform.position.x>8f,"Spawn permanece en derecha de azotea");
        Check(jefe.EstadoRobot3!="Encendido"&&jefe.EstadoRobot3!="Transicion","No repite encendido ni transicion");
        jugador.Invulnerable=true;jefe.StopAllCoroutines();Invocar("LimpiarPeligrosRobot3");
        jefe.ComponentesRobot3[1].Salud.RecibirDanio(jefe.ComponentesRobot3[1].Salud.VidaActual);
        Check(!(bool)Invocar("DisponibleRobot3",6),"Tragamonedas destruida no vuelve a seleccionarse");
        jefe.StartCoroutine((IEnumerator)Invocar("JackpotRobot3"));yield return new WaitForSeconds(20f);
        Check(jefe.ComponentesRobot3[1].Destruido,"Jackpot de emergencia no restaura tragamonedas");
        jefe.StopAllCoroutines();Invocar("LimpiarPeligrosRobot3");
        jefe.ComponentesRobot3[2].Salud.RecibirDanio(jefe.ComponentesRobot3[2].Salud.VidaActual);
        Check(!cabina.Salud.Invulnerable&&!(bool)Invocar("DisponibleRobot3",2),"Nucleo destruido cancela rayo y abre cabina al completar tres piezas");
        Check(cabina.Salud.VidaActual==salud.VidaActual,"Solo resta vida de cabina");
        cabina.Salud.RecibirDanio(cabina.Salud.VidaActual);
        Check(muertes==0&&jefe.EstadoRobot3=="Destruccion","Victoria espera animacion de destruccion");
        yield return new WaitForSeconds(3.4f);
        Check(muertes==1&&!jefe.enabled,"Victoria definitiva notificada una vez");
        Check(Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.name=="Menú principal"),"Victoria ofrece retorno al menu principal");
        yield return Capturar("12-Victoria-final",1280,720);
    }
}
