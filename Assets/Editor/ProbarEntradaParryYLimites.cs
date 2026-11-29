using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarEntradaParryYLimites
{
    private static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    public static void Run() => Ejecutar("Logs/EntradaParryYLimites", Pruebas);
    private static bool Abierto(PlayerParry parry) => (bool)typeof(PlayerParry).GetProperty("EscudoActivo",Privado).GetValue(parry);
    private static void MouseDerecho(bool presionado)
    {
        var estado = new MouseState { position = new Vector2(500,350) };
        InputSystem.QueueStateEvent(Mouse.current, presionado ? estado.WithButton(MouseButton.Right) : estado);
    }
    private static Bullet Disparo(Health jugador, bool reflejable=true)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Proyectiles/Renato Puente/BalaEnemigoMenor.prefab");
        var bala=Object.Instantiate(prefab,jugador.GetComponent<BoxCollider2D>().bounds.center+Vector3.right*.65f,Quaternion.identity).GetComponent<Bullet>();
        typeof(Bullet).GetProperty("PermiteParry",Privado).SetValue(bala,reflejable);
        bala.Disparar(Vector2.left);
        return bala;
    }
    private static IEnumerator Pulsar(PlayerParry parry)
    {
        MouseDerecho(true);
        yield return null;
        yield return null;
        Check(Abierto(parry),"El clic derecho real del Input System abre la ventana de parry");
    }
    private static IEnumerator Pruebas()
    {
        foreach(string escena in new[]{"Level1_Renato","Level2_PadrePasta","SandBox"})
            yield return ParryFisico(escena);
        yield return LimitesVuelo();
    }
    private static IEnumerator ParryFisico(string escena)
    {
        SesionJuego.Reiniciar(); PermitirReintento(escena);
        SceneManager.LoadScene(escena);
        yield return null; yield return new WaitForSeconds(.3f);
        var director=Object.FindFirstObjectByType<DirectorOleadas>();
        if(director!=null) director.SendMessage("Detener");
        var padre=Object.FindFirstObjectByType<PadrePasta>();
        if(padre!=null) padre.enabled=false;
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jugador.GetComponent<PlayerMovement>().enabled=false;
        jugador.GetComponent<PlayerShooting>().enabled=false;
        jugador.GetComponent<Rigidbody2D>().gravityScale=0;
        jugador.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;
        var parry=jugador.GetComponent<PlayerParry>();
        var visual=jugador.GetComponent<VisualParryMateo>();
        int bloqueos=0, perfectos=0;
        System.Action<Vector2,bool> contar=(p,perfecto)=>{bloqueos++; if(perfecto)perfectos++;};
        parry.BloqueoConfirmado+=contar;
        Check(parry.isActiveAndEnabled && !Physics2D.GetIgnoreLayerCollision(LayerMask.NameToLayer("Player"),LayerMask.NameToLayer("EnemyBullet")),
            escena+" tiene el parry habilitado y las capas de contacto conectadas");
        yield return Pulsar(parry);
        Check(visual.Estado==VisualParryMateo.EstadoParry.Intento && visual.Imagen.enabled,
            escena+" reproduce el intento azul al pulsar sin proyectiles");
        yield return new WaitForSeconds(.22f);
        Check(bloqueos==0 && !visual.Activo,"El intento vacío termina sin registrar un bloqueo");
        MouseDerecho(false);
        yield return new WaitForSeconds(.65f);
        yield return Pulsar(parry);
        var bala=Disparo(jugador);
        yield return new WaitForSeconds(.055f);
        Check(bala!=null && !bala.EsReflejable && bloqueos==1 && perfectos==1 && visual.Activo && visual.Perfecto,
            escena+" refleja el proyectil por colisión física y confirma el parry perfecto");
        Object.Destroy(bala.gameObject);
        MouseDerecho(false);
        yield return new WaitForSeconds(.7f);
        yield return Pulsar(parry);
        yield return new WaitForSeconds(.11f);
        bala=Disparo(jugador);
        yield return new WaitForSeconds(.04f);
        Check(bala!=null && !bala.EsReflejable && bloqueos==2 && perfectos==1 && visual.Activo && !visual.Perfecto,
            "El contacto tardío dentro de la ventana produce un parry normal");
        Object.Destroy(bala.gameObject);
        MouseDerecho(false);
        yield return new WaitForSeconds(.7f);
        var pausa=Object.FindFirstObjectByType<PauseManager>();
        if(pausa!=null)
        {
            pausa.Pausar();
            MouseDerecho(true);
            yield return new WaitForSecondsRealtime(.05f);
            pausa.Reanudar();
            yield return null; yield return null;
            Check(!Abierto(parry),"Mantener el clic del menú no abre un parry al reanudar");
            MouseDerecho(false); yield return null; yield return null;
            yield return Pulsar(parry);
            Check((bool)typeof(SesionJuego).GetField("SoltarEntradaDeMenu",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null) &&
                !jugador.GetComponent<PlayerShooting>().enabled,
                "Parry vuelve a funcionar con el disparo deshabilitado y el bloqueo global del menú pendiente");
            MouseDerecho(false);
            yield return new WaitForSeconds(.7f);
        }
        yield return Pulsar(parry);
        jugador.RestaurarVida(jugador.VidaMaxima);
        bala=Disparo(jugador,false);
        yield return new WaitForSeconds(.06f);
        Check(bloqueos==2 && jugador.VidaActual<jugador.VidaMaxima,
            "Los proyectiles no reflejables conservan el daño y no generan un parry exitoso");
        MouseDerecho(false);
        parry.BloqueoConfirmado-=contar;
    }
    private static IEnumerator LimitesVuelo()
    {
        SesionJuego.Reiniciar(); PermitirReintento("Level1_Renato");
        SceneManager.LoadScene("Level1_Renato");
        yield return null; yield return new WaitForSeconds(.3f);
        var director=Object.FindFirstObjectByType<DirectorOleadas>();
        director.SendMessage("Detener");
        Rect arena=(Rect)typeof(DirectorOleadas).GetProperty("AreaVuelo",Privado).GetValue(director);
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        jugador.Invulnerable=true;
        jugador.GetComponent<PlayerMovement>().enabled=false;
        jugador.GetComponent<PlayerShooting>().enabled=false;
        var rbJugador=jugador.GetComponent<Rigidbody2D>();
        rbJugador.gravityScale=0; rbJugador.linearVelocity=Vector2.zero;
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Enemigos/CellVolador.prefab");
        var enemigo=Object.Instantiate(prefab,new Vector3(arena.center.x,arena.yMin+3,0),Quaternion.identity).GetComponent<EnemigoMenor>();
        enemigo.Configurar(jugador);
        var rb=enemigo.GetComponent<Rigidbody2D>();
        var col=enemigo.GetComponent<CircleCollider2D>();
        Check(rb.bodyType==RigidbodyType2D.Kinematic && rb.gravityScale==0 && rb.constraints==RigidbodyConstraints2D.FreezeRotation && col.isTrigger,
            "El movimiento propio del volador conserva gravedad cero y libertad vertical");
        yield return new WaitForSeconds(.45f);
        bool contenido=true;
        foreach(Vector2 destino in new[]{new Vector2(arena.xMin-100,arena.yMin-100),new Vector2(arena.xMax+100,arena.yMax+100),
            new Vector2(arena.center.x,arena.yMin-20),new Vector2(arena.center.x,arena.yMax+20)})
        {
            rbJugador.position=destino;
            rb.position=destino;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;
            contenido &= Dentro(col.bounds,arena);
            for(int i=0;i<30;i++)
            {
                yield return new WaitForFixedUpdate();
                contenido &= Dentro(col.bounds,arena);
            }
        }
        Check(contenido,"El collider se mantiene dentro de la arena con objetivos fuera por los cuatro límites");
        rbJugador.position=new Vector2(arena.center.x,arena.yMin+.8f);
        rb.position=new Vector2(arena.center.x-3,arena.yMin+3);
        Physics2D.SyncTransforms();
        typeof(EnemigoMenor).GetField("velocidadPicada",Privado).SetValue(enemigo,180f);
        enemigo.StopAllCoroutines();
        enemigo.StartCoroutine("Picada");
        bool recupero=false, seMantuvo=true;
        for(int i=0;i<140;i++)
        {
            yield return new WaitForFixedUpdate();
            seMantuvo &= Dentro(col.bounds,arena);
            recupero |= enemigo.EstadoActual==EnemigoMenor.EstadoEnemigo.Recuperacion;
        }
        Check(seMantuvo && recupero,"Una picada a 180 unidades por segundo respeta el piso y entra en recuperación");
<<<<<<< HEAD
        Check(enemigo.GetComponent<AnimacionVueloCellJunior>().UsaFotogramas &&
            enemigo.GetComponent<PresentacionEnemigoMenor>().Imagen.sprite.texture.name == "CellJunior_Vuelo2026",
            "Los límites conservan los fotogramas y el Animator de vuelo");
=======
        Check(enemigo.GetComponent<AnimacionVueloCellJunior>().enabled &&
            enemigo.GetComponent<PresentacionEnemigoMenor>().Imagen.sprite.vertices.Length>0,
            "Los límites conservan la animación de vuelo");
>>>>>>> 708642cf1bcf7661c7d7159c92a54bd3da63eeb1
        var pared=new GameObject("Obstáculo sólido de prueba");
        pared.layer=LayerMask.NameToLayer("Ground");
        pared.transform.position=new Vector3(arena.center.x,arena.yMin+2.1f,0);
        var caja=pared.AddComponent<BoxCollider2D>(); caja.size=new Vector2(.4f,3.5f);
        rb.position=new Vector2(arena.center.x-2,arena.yMin+2);
        rbJugador.position=new Vector2(arena.center.x+4,arena.yMin+.8f);
        Physics2D.SyncTransforms();
        enemigo.StopAllCoroutines();
        typeof(EnemigoMenor).GetProperty("EstadoActual").SetValue(enemigo,EnemigoMenor.EstadoEnemigo.Buscando);
        typeof(EnemigoMenor).GetField("siguienteAtaque",Privado).SetValue(enemigo,Time.time+1000);
        bool atraveso=false;
        float penetracion=0;
        Vector2 posicionPenetracion=Vector2.zero;
        for(int i=0;i<110;i++)
        {
            yield return new WaitForFixedUpdate();
            var distancia=col.Distance(caja);
            atraveso |= distancia.isOverlapped;
            if (distancia.distance < penetracion)
            {
                penetracion=distancia.distance;
                posicionPenetracion=rb.position;
            }
        }
        Check(!atraveso,$"El barrido circular impide atravesar un obstáculo sólido. Penetración {penetracion:F5}, posición {posicionPenetracion}, radio real {col.bounds.extents.x:F4}");
        Object.Destroy(pared);
        rbJugador.position += Vector2.left * 4f;
        Vector2 antes=rb.position;
        yield return new WaitForSeconds(.6f);
        Check(Vector2.Distance(antes,rb.position)>.1f,"El volador continúa desplazándose al recuperar una ruta libre");
        yield return Capturar("Vuelo-con-limites",1280,720);
        Object.FindFirstObjectByType<LevelManager>().ReintentarJuego();
        yield return null; yield return null;
        Check(GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerParry>().enabled,
            "Revancha mantiene habilitado el parry");
    }
    private static bool Dentro(Bounds bounds,Rect area) => bounds.min.x>=area.xMin-.01f && bounds.max.x<=area.xMax+.01f &&
        bounds.min.y>=area.yMin-.01f && bounds.max.y<=area.yMax+.01f;
}
