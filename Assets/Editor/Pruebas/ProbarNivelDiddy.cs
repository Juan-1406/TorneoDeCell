using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarNivelDiddy
{
    private const BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static Health jugador, vida;
    private static DiddyGonzalez jefe;
    private static MonoBehaviour host;
    private static int record, victoria;
    private static bool teniaRecord, teniaVictoria;
    public static void Run() => Iniciar("Logs/Diddy",Pruebas);
    public static void RunPresion() => Iniciar("Logs/Diddy-Presion",SoloPresion);
    private static void Iniciar(string carpeta,Func<IEnumerator> prueba)
    {
        teniaRecord = PlayerPrefs.HasKey("record_nivel_Level3_Diddy");
        record = PlayerPrefs.GetInt("record_nivel_Level3_Diddy");
        teniaVictoria = PlayerPrefs.HasKey("jefe_derrotado_2");
        victoria = PlayerPrefs.GetInt("jefe_derrotado_2");
        EditorApplication.quitting += Restaurar;
        Ejecutar(carpeta, prueba);
        typeof(ProbarMenuPausa).GetField("limite",BindingFlags.Static|BindingFlags.NonPublic)
            .SetValue(null,EditorApplication.timeSinceStartup+500d);
    }
    private static void Restaurar()
    {
        if (teniaRecord) PlayerPrefs.SetInt("record_nivel_Level3_Diddy",record); else PlayerPrefs.DeleteKey("record_nivel_Level3_Diddy");
        if (teniaVictoria) PlayerPrefs.SetInt("jefe_derrotado_2",victoria); else PlayerPrefs.DeleteKey("jefe_derrotado_2");
        PlayerPrefs.Save();
    }
    private static IEnumerator Esperar(Func<bool> condicion,string mensaje,float segundos=12f)
    {
        float fin=Time.realtimeSinceStartup+segundos;
        while(!condicion()&&Time.realtimeSinceStartup<fin) yield return null;
        Check(condicion(),mensaje);
    }
    private static IEnumerator Pruebas()
    {
        Check(ProgresoJuego.PuedeCargarEscena("Level3_Diddy"),"Diddy está disponible sin alterar los récords anteriores");
        SesionJuego.Reiniciar();
        SceneManager.LoadScene("Level3_Diddy");
        yield return null;yield return null;
        Camera.main.aspect=16f/9f;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        vida=jefe.GetComponent<Health>();
        host=jugador;
        jugador.Invulnerable=true;
        Check(vida.VidaActual==1800&&jugador.VidaActual==3,"Vida inicial de ambos personajes y escena propia");
        Check(Object.FindFirstObjectByType<DirectorOleadas>()==null&&Object.FindFirstObjectByType<BossController>()==null,
            "El nivel usa el combate propio de Diddy");
        Check(SceneManager.GetActiveScene().GetRootGameObjects().All(r=>r.GetComponentsInChildren<Component>(true).All(c=>c!=null)),
            "La escena no contiene componentes faltantes");
        var animator=jefe.GetComponentInChildren<Animator>();
        Check(animator.runtimeAnimatorController.animationClips.Length==13 &&
            animator.runtimeAnimatorController.animationClips.All(c=>AnimationUtility.GetObjectReferenceCurveBindings(c)
                .All(b=>AnimationUtility.GetObjectReferenceCurve(c,b).All(k=>k.value!=null))),
            "Trece clips resuelven sus dibujos reales de cámara y piscina");
        Check(GameObject.Find("Secreto en el Lago").GetComponent<SpriteRenderer>().sprite.texture.name=="SecretoEnElLago" &&
            GameObject.Find("Flaitiano · brindis en el muelle")?.GetComponent<SpriteRenderer>().sprite != null,
            "El lago incluye el brindis animado de Flaitiano");
        yield return new WaitForSeconds(2.3f);
        yield return Capturar("01-Combate",1280,720);
        int inicio=jefe.AtaquesCompletados;
        yield return Esperar(()=>jefe.AtaquesCompletados>inicio,"Diddy completa un ataque real con preparación y recuperación");
        jefe.StopAllCoroutines();
        foreach(var b in Bullet.Activas.ToArray())typeof(Bullet).GetMethod("Terminar",Privado).Invoke(b,new object[]{false});
        yield return null;
        foreach (var numero in new[] { DiddyGonzalez.Ataque.Catapulta, DiddyGonzalez.Ataque.Huevos,
            DiddyGonzalez.Ataque.Almohada, DiddyGonzalez.Ataque.Algoritmo, DiddyGonzalez.Ataque.Productor })
        {
            int antes = jefe.ProyectilesEmitidos;
            yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod("NumerosDelSet",Privado).Invoke(jefe,new object[]{numero});
            Check(jefe.ProyectilesEmitidos > antes, numero+" emite proyectiles en Play Mode");
            foreach (var proyectil in Bullet.Activas.ToArray()) typeof(Bullet).GetMethod("Terminar",Privado).Invoke(proyectil,new object[]{false});
            yield return null;
        }
        yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod("Eliminacion",Privado).Invoke(jefe,null);
        yield return null;
        Check(GameObject.Find("Puerta de eliminación")==null,"La puerta se retira al terminar el cierre");
        var rb=jugador.GetComponent<Rigidbody2D>();
        var movimiento=jugador.GetComponent<PlayerMovement>();
        movimiento.enabled=false;
        rb.gravityScale=0;rb.linearVelocity=Vector2.zero;
        float piso=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        rb.position=new Vector2(12f,piso+1.02f);
        rb.linearVelocity=Vector2.right*18f;
        yield return new WaitForSeconds(.2f);
        Check(jugador.GetComponent<Collider2D>().bounds.max.x<=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.x+.02f,
            "El límite del patio evita abandonar el escenario");
        rb.linearVelocity=Vector2.zero;
        rb.position=new Vector2(0,piso+1.02f);
        Physics2D.SyncTransforms();
        foreach(string patron in new[]{"Flashes","Encuadre","Corte"})
        {
            var metodo=typeof(DiddyGonzalez).GetMethod(patron,Privado);
            bool fin=false;
            IEnumerator Atacar()
            {
                yield return (IEnumerator)metodo.Invoke(jefe,patron=="Flashes"?new object[]{true}:null);
                fin=true;
            }
            host.StartCoroutine(Atacar());
            yield return new WaitForSeconds(.35f);
            yield return Capturar("02-"+patron,1280,720);
            yield return Esperar(()=>fin,patron+" termina y retira el peligro");
            foreach(var b in Bullet.Activas.ToArray())typeof(Bullet).GetMethod("Terminar",Privado).Invoke(b,new object[]{false});
        }
        jugador.RestaurarVida(3);
        jugador.Invulnerable=false;
        rb.position=new Vector2(0,piso+1.02f);Physics2D.SyncTransforms();
        bool termina=false;
        IEnumerator Corte(){yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod("Corte",Privado).Invoke(jefe,null);termina=true;}
        host.StartCoroutine(Corte());
        yield return new WaitForSeconds(.5f);
        Check(jugador.VidaActual==3,"La advertencia del corte no causa daño");
        yield return Esperar(()=>termina,"El corte ejecuta su impacto");
        Check(jugador.VidaActual==2,"El corte aplica exactamente un punto al permanecer en la franja");
        jugador.RestaurarVida(3);
        rb.position=new Vector2(0,piso+3f);Physics2D.SyncTransforms();
        termina=false;host.StartCoroutine(Corte());
        yield return Esperar(()=>termina,"El corte permite esquivarlo desde el aire");
        Check(jugador.VidaActual==3,"Estar encima de la franja evita daño sin invulnerabilidad");

        // El agua es un peligro móvil. Se prueba sobre el patio, sin inmunidad.
        rb.position=new Vector2(0,piso+1.02f);Physics2D.SyncTransforms();
        var dibujos=(Sprite[])typeof(DiddyGonzalez).GetField("ola",Privado).GetValue(jefe);
        var agua=new GameObject("Ola de comprobación").AddComponent<OlaPiscinaDiddy>();
        agua.Iniciar(jefe,jugador,dibujos,new Vector2(-4,piso),5.5f,1.1f,1);
        yield return Esperar(()=>agua==null,"La ola completa el contacto y se retira");
        Check(jugador.VidaActual==2,"La ola aplica un único impacto a Mateo sobre el patio");
        jugador.RestaurarVida(3);
        rb.position=new Vector2(0,piso+3.4f);Physics2D.SyncTransforms();
        agua=new GameObject("Ola de salto").AddComponent<OlaPiscinaDiddy>();
        agua.Iniciar(jefe,jugador,dibujos,new Vector2(-3,piso),5.5f,1.1f,1);
        yield return new WaitForSeconds(.7f);
        Check(jugador.VidaActual==3&&agua!=null,"Mateo supera la ola desde el aire");
        var pausa=Object.FindFirstObjectByType<PauseManager>();
        pausa.Pausar();yield return null;
        Vector3 ancla=agua.transform.position;
        yield return new WaitForSecondsRealtime(.2f);
        Check(Vector3.Distance(ancla,agua.transform.position)<.001f,"La pausa congela el recorrido de la ola");
        pausa.Reanudar();Object.Destroy(agua.gameObject);
        yield return null;
        bool aroTerminado=false;
        IEnumerator Aro(){yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod("Flotador",Privado).Invoke(jefe,null);aroTerminado=true;}
        host.StartCoroutine(Aro());
        yield return new WaitForSeconds(.8f);
        var aro=Bullet.Activas.Single(b=>b.EsReflejable);
        Check(aro.GetComponent<Rigidbody2D>().gravityScale>0f,"El flotador sale con arco y gravedad");
        yield return Capturar("05-Flotador",1280,720);
        int saludFlotador=vida.VidaActual;
        aro.Reflejar();
        yield return null;yield return null;
        Check(aro!=null&&aro.GetComponent<Rigidbody2D>().gravityScale==0f || vida.VidaActual==saludFlotador-35,
            "El flotador devuelto abandona el arco o ya impactó al jefe");
        yield return Esperar(()=>vida.VidaActual<saludFlotador,"El flotador devuelto golpea a Diddy");
        Check(vida.VidaActual==saludFlotador-35,"El retorno del flotador daña una vez");
        yield return Esperar(()=>aroTerminado,"El lanzamiento del flotador termina su recuperación");

        // Clic derecho real sobre un flash configurado por el mismo punto de entrada del jefe.
        rb.position=new Vector2(0,piso+1.02f);Physics2D.SyncTransforms();
        var cuerpo=jugador.GetComponent<Collider2D>();
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Diddy/Proyectiles/Prefabs/FlashDiddy.prefab");
        Check(prefab.GetComponent<SpriteRenderer>().sharedMaterial.shader.name=="TorneoCell/FlashDiddy",
            "Los flashes utilizan un material legible sin multiplicar azul por ámbar");
        Check(Mathf.Abs(prefab.GetComponent<CircleCollider2D>().radius*prefab.transform.localScale.x-.1625f)<.001f,
            "La mejora de lectura conserva el radio físico original del flash");
        bool bloqueo=false;
        jugador.GetComponent<PlayerParry>().BloqueoConfirmado+=(p,perfecto)=>bloqueo|=perfecto;
        InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(MouseButton.Right));
        yield return null;
        Check(jugador.GetComponent<VisualParryMateo>().Activo,"El clic derecho abre la ventana y muestra el intento");
        var flash=Object.Instantiate(prefab,cuerpo.bounds.center+Vector3.right*.7f,Quaternion.identity).GetComponent<Bullet>();
        typeof(Bullet).GetMethod("DispararNota",Privado).Invoke(flash,new object[]{RecursosNeon.Cargar().iniciales[0],Vector2.left,12f,1,5f});
        yield return Esperar(()=>bloqueo,"El clic derecho devuelve un flash mediante parry perfecto");
        Check(jugador.VidaActual==3&&!flash.EsReflejable,"El parry tiene prioridad sobre el daño");
        InputSystem.QueueStateEvent(Mouse.current,new MouseState());
        int saludAntes=vida.VidaActual;
        yield return Esperar(()=>vida.VidaActual<saludAntes,"El flash devuelto alcanza a Diddy");
        Check(vida.VidaActual==saludAntes-35,"Un flash devuelto aplica su daño una sola vez");
        yield return new WaitForSeconds(.2f);

        yield return Presion(rb,piso);

        // Reanuda el combate con daño procedente de disparos reales de Mateo.
        jugador.Invulnerable=true;
        movimiento.enabled=true;rb.gravityScale=3f;
        vida.RestaurarVida(1800);vida.Invulnerable=false;
        jefe.StartCoroutine((IEnumerator)typeof(DiddyGonzalez).GetMethod("Combate",Privado).Invoke(jefe,null));
        float limite=Time.realtimeSinceStartup+100f;
        while(vida.VidaActual>0&&Time.realtimeSinceStartup<limite)
        {
            var estado=new MouseState { position=Camera.main.WorldToScreenPoint(jefe.GetComponent<Collider2D>().bounds.center) }.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(Mouse.current,estado);
            yield return null;
        }
        Check(vida.VidaActual==0&&jefe.SegundaToma,"Mateo agota la vida con disparos y atraviesa la segunda toma");
        Check(jefe.ActoActual==3,"La partida alcanza el último clip y el cambio de acto");
        InputSystem.QueueStateEvent(Mouse.current,new MouseState());
        yield return new WaitForSeconds(2f);
        Check(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t=>t.text.Contains("Diddy González")),
            "Los resultados identifican correctamente al nuevo jefe");
        Check(ProgresoJuego.JefeDerrotado(2)&&PlayerPrefs.HasKey("record_nivel_Level3_Diddy"),
            "La victoria persiste y guarda un récord propio");
        yield return Capturar("03-Victoria",1280,720);
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Single(b=>b.GetComponentInChildren<TMP_Text>()?.text=="Revancha").onClick.Invoke();
        yield return null;yield return null;
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        Check(jefe!=null&&!jefe.SegundaToma&&jefe.AtaquesCompletados==0&&jefe.GetComponent<Health>().VidaActual==1800,
            "Revancha restaura la primera toma, la vida y el contador de patrones");
        Check(PlayerPrefs.HasKey("record_nivel_Level3_Diddy"),"Revancha conserva el récord");
        Check(!Bullet.Activas.Any(),"Revancha limpia los flashes del intento anterior");
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        SesionJuego.VidasExtra=1;
        jugador.RecibirDanio(999);
        yield return Esperar(()=>Time.timeScale==0f,"La derrota final muestra las opciones");
        yield return Capturar("04-Derrota",1280,720);
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .Single(b=>b.GetComponentInChildren<TMP_Text>()?.text=="Revancha").onClick.Invoke();
        yield return null;yield return null;
        Check(GameObject.FindGameObjectWithTag("Player").GetComponent<Health>().VidaActual==3&&Time.timeScale==1f,
            "Revancha desde derrota restaura vida y tiempo");
    }
    private static IEnumerator SoloPresion()
    {
        SesionJuego.Reiniciar();
        SceneManager.LoadScene("Level3_Diddy");
        yield return null;yield return null;
        Camera.main.aspect=16f/9f;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jefe=Object.FindFirstObjectByType<DiddyGonzalez>();
        vida=jefe.GetComponent<Health>();host=jugador;
        jugador.Invulnerable=true;
        yield return new WaitForSeconds(2.1f);
        jefe.StopAllCoroutines();
        jugador.GetComponent<PlayerMovement>().enabled=false;
        var rb=jugador.GetComponent<Rigidbody2D>();
        rb.gravityScale=0;rb.linearVelocity=Vector2.zero;
        float piso=GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        rb.position=new Vector2(0,piso+1.02f);Physics2D.SyncTransforms();
        yield return Presion(rb,piso);
    }
    private static void Limpiar()
    {
        foreach(var bala in Bullet.Activas.ToArray())
            typeof(Bullet).GetMethod("Terminar",Privado).Invoke(bala,new object[]{false});
    }
    private static IEnumerator Presion(Rigidbody2D rb,float piso)
    {
        Limpiar();
        jugador.Invulnerable=true;
        typeof(DiddyGonzalez).GetProperty("SegundaToma").SetValue(jefe,true);
        typeof(DiddyGonzalez).GetField("ultimoClip",Privado).SetValue(jefe,true);
        int pico=0;
        bool captura=false;
        foreach(string nombre in new[]{"Rueda","Flashes"})
        {
            Limpiar();
            bool fin=false;
            int antes=jefe.ProyectilesEmitidos;
            IEnumerator Patron()
            {
                yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod(nombre,Privado)
                    .Invoke(jefe,nombre=="Flashes" ? new object[]{true} : null);
                fin=true;
            }
            host.StartCoroutine(Patron());
            float limite=Time.realtimeSinceStartup+15f;
            while(!fin&&Time.realtimeSinceStartup<limite)
            {
                int presentes=Bullet.Activas.Count(b=>b.gameObject.layer==LayerMask.NameToLayer("EnemyBullet"));
                pico=Mathf.Max(pico,presentes);
                if(!captura&&presentes>=20){captura=true;yield return Capturar("06-Presion",1280,720);}
                yield return null;
            }
            Check(fin&&jefe.ProyectilesEmitidos-antes>=25,nombre+" dispara múltiples salvas reales en el último acto");
        }
        Check(pico>=18&&pico<=40,"La presión real alcanza al menos 18 proyectiles simultáneos sin superar el presupuesto (pico "+pico+")");
        Limpiar();
        jugador.RestaurarVida(3);jugador.Invulnerable=false;
        bool ruedaTerminada=false;
        IEnumerator Carrete()
        {
            yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod("Rueda",Privado).Invoke(jefe,null);
            ruedaTerminada=true;
        }
        host.StartCoroutine(Carrete());
        yield return Esperar(()=>ruedaTerminada,"El carrete completa sus salvas");
        yield return new WaitForSeconds(4.5f);
        Check(jugador.VidaActual==3,"El pasillo angular permite sobrevivir al carrete sin inmunidad");
        Limpiar();
        jugador.RestaurarVida(3);jugador.Invulnerable=false;
        rb.position=new Vector2(0,piso+1.02f);Physics2D.SyncTransforms();
        bool termina=false;
        IEnumerator Cortina()
        {
            yield return (IEnumerator)typeof(DiddyGonzalez).GetMethod("Cortina",Privado).Invoke(jefe,null);
            termina=true;
        }
        var anterior=(Bullet)typeof(DiddyGonzalez).GetMethod("EmitirDesde",Privado)
            .Invoke(jefe,new object[]{new Vector2(0,3),Vector2.down,1f,false});
        host.StartCoroutine(Cortina());
        yield return new WaitForSeconds(.1f);
        Check(anterior==null||!anterior.isActiveAndEnabled,"La cortina retira amenazas anteriores para conservar el corredor libre");
        Check(!Bullet.Activas.Any(),"La cortina anuncia el corredor antes de lanzar sus proyectiles");
        rb.position=new Vector2(jefe.CentroRefugio,piso+1.02f);Physics2D.SyncTransforms();
        yield return new WaitForSeconds(1.1f);
        Check(Bullet.Activas.Any()&&Bullet.Activas.All(b=>Mathf.Abs(b.transform.position.x-jefe.CentroRefugio)>2.2f),
            "Todas las columnas respetan el corredor verde anunciado");
        yield return new WaitForSeconds(.8f);
        yield return Capturar("07-Cortina",1280,720);
        yield return Esperar(()=>termina,"La cortina completa sus cinco filas y su recorrido");
        Check(jugador.VidaActual==3,"Mateo vulnerable sobrevive dentro del corredor durante toda la cortina");
        Limpiar();
        // Expuesto a una columna: el patrón sí produce daño y no es solo decoración.
        jugador.RestaurarVida(3);
        rb.position=new Vector2(0,piso+1.02f);
        jugador.transform.position=new Vector3(0,piso+1.02f,jugador.transform.position.z);
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();
        termina=false;host.StartCoroutine(Cortina());
        yield return new WaitForSeconds(.1f);
        Check(Mathf.Abs(rb.position.x-jefe.CentroRefugio)>2.5f,
            "La nueva lluvia obliga a abandonar la posición previa (Mateo "+rb.position.x+", refugio "+jefe.CentroRefugio+")");
        yield return Esperar(()=>jugador.VidaActual<3,"Quedarse inmóvil fuera del nuevo refugio causa daño real");
        jugador.Invulnerable=true;
        yield return Esperar(()=>termina,"La segunda cortina retira su advertencia");
        Limpiar();
        // Estresa el límite de producción con llamadas reales al punto de emisión.
        var emitir=typeof(DiddyGonzalez).GetMethod("EmitirDesde",Privado);
        for(int i=0;i<55;i++)emitir.Invoke(jefe,new object[]{new Vector2(-8,3),Vector2.right,8f,i%4==0});
        Check(Bullet.Activas.Count()==40,"El emisor limita a 40 amenazas aunque se soliciten 55");
        var ambar=Bullet.Activas.First(b=>!b.EsReflejable);
        int capa=ambar.gameObject.layer;
        ambar.Reflejar();
        Check(ambar.gameObject.layer==capa&&!ambar.EsReflejable,"Los flashes ámbar no aceptan devolución de parry");
        yield return null;
        Check(ambar.GetComponent<SpriteRenderer>().color.g<.8f,"Los disparos ámbar se distinguen de los reflejados cian");
        Limpiar();
        typeof(DiddyGonzalez).GetProperty("SegundaToma").SetValue(jefe,false);
        typeof(DiddyGonzalez).GetField("ultimoClip",Privado).SetValue(jefe,false);
        jugador.RestaurarVida(3);jugador.Invulnerable=true;
        rb.position=new Vector2(0,piso+1.02f);Physics2D.SyncTransforms();
    }

}
