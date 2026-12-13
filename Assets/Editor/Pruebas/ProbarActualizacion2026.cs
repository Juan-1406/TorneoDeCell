using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using static ProbarMenuPausa;
using Object = UnityEngine.Object;

public static class ProbarActualizacion2026
{
    private static readonly BindingFlags Privado = BindingFlags.Instance | BindingFlags.NonPublic;
    private static SondaVisual2026 sonda;
    public static void Run() => Ejecutar("Logs/Animaciones2026", Recorrido);
    private static void Poner(object objeto, string nombre, object valor) => objeto.GetType().GetField(nombre, Privado).SetValue(objeto, valor);
    private static IEnumerator Esperar(Func<bool> condicion, string nombre)
    {
        float hasta = Time.realtimeSinceStartup + 16f;
        while (!condicion() && Time.realtimeSinceStartup < hasta) yield return null;
        Check(condicion(), nombre);
    }
    private static void Raton(bool pulsado)
    {
        var estado = new MouseState {position = new Vector2(1100f, 360f)};
        InputSystem.QueueStateEvent(Mouse.current, pulsado ? estado.WithButton(MouseButton.Right) : estado);
    }
    private static void Teclado(params Key[] teclas) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(teclas));
    private static IEnumerator Pulsar()
    {
        Raton(false); yield return null; yield return null;
        Raton(true); yield return null; yield return null;
    }
    private static Bullet CrearBala(Health jugador)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Jefes/Renato/Proyectiles/Prefabs/BalaEnemigoMenor.prefab");
        var bala=Object.Instantiate(prefab,jugador.GetComponent<Collider2D>().bounds.center+Vector3.right*.65f,Quaternion.identity).GetComponent<Bullet>();
        bala.Disparar(Vector2.left); return bala;
    }
    private static int PerfectosRegistrados()
    {
        object datos=typeof(LevelManager).GetField("estadisticas",Privado).GetValue(Object.FindFirstObjectByType<LevelManager>());
        return (int)datos.GetType().GetProperty("ParrysPerfectos",Privado).GetValue(datos);
    }
    private static IEnumerator Captura(string nombre)
    {
        bool lista=false;
        sonda.AlFinalDelFrame=()=> { sonda.AlFinalDelFrame=null; sonda.Capturar(nombre); lista=true; };
        yield return new WaitUntil(()=>lista);
    }
    public static IEnumerator Recorrido()
    {
        Directory.CreateDirectory("Logs/Animaciones2026");
        var recursos=RecursosAnimacionesCombate.Cargar();
        Check(recursos!=null && recursos.mateo!=null && recursos.parry!=null && recursos.cellRojo!=null && recursos.cellMorado!=null,
            "Los cuatro controladores nuevos están vinculados al recurso del juego");
        foreach(var controlador in new[]{recursos.mateo,recursos.parry,recursos.cellRojo,recursos.cellMorado})
        {
            Check(controlador.animationClips.All(c=>AnimationUtility.GetCurveBindings(c).Length==0),
                controlador.name+" anima sprites independientes y no curvas de escala ni hitboxes");
            Check(controlador.animationClips.All(c=>AnimationUtility.GetObjectReferenceCurve(c,
                EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite")).All(k=>k.value!=null)),
                controlador.name+" tiene todos sus fotogramas asignados");
        }
        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta");
        SceneManager.LoadScene("Level2_PadrePasta"); yield return null; yield return null;
        sonda=new GameObject("Sonda de render al terminar LateUpdate").AddComponent<SondaVisual2026>();
        Object.DontDestroyOnLoad(sonda.gameObject);
        var padre=Object.FindFirstObjectByType<PadrePasta>();
        padre.StopAllCoroutines(); typeof(PadrePasta).GetMethod("LimpiarAtaques",Privado).Invoke(padre,null);
        var jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        var rb=jugador.GetComponent<Rigidbody2D>(); var movimiento=jugador.GetComponent<PlayerMovement>();
        var parry=jugador.GetComponent<PlayerParry>(); var visual=jugador.GetComponent<VisualParryMateo>();
        var acciones=jugador.GetComponent<AnimacionAccionesMateo>();
        rb.position=new Vector2(2.5f,-3.14f); yield return new WaitForSeconds(.15f);
        int exitos=0, perfectos=0;
        Action<Vector2,bool> contar=(p,perfecto)=>{exitos++;if(perfecto)perfectos++;};
        parry.BloqueoConfirmado+=contar;
        Time.timeScale=.2f;
        yield return Pulsar();
        Check(visual.Estado==VisualParryMateo.EstadoParry.Intento && visual.Imagen.enabled && visual.Imagen.sprite!=null,
            "Clic derecho sin proyectiles muestra inmediatamente el arco azul importado");
        Check(acciones.EstadoActual=="ParryIntento" && acciones.Imagen.sprite.texture.name=="Mateo_Acciones2026",
            "Mateo usa la pose defensiva por fotogramas conservando la pistola");
        Check(exitos==0 && perfectos==0,"El intento vacío no confirma bloqueos ni parrys perfectos");
        Check(PerfectosRegistrados()==0,"El intento azul no añade perfectos a las estadísticas del nivel");
        yield return Captura("01-Parry-intento-azul");
        Time.timeScale=1f; Raton(false); yield return new WaitForSeconds(.7f);
        Check(!visual.Activo,"El intento termina junto con su ventana activa");
        yield return Pulsar(); yield return new WaitForSeconds(.115f);
        var bala=CrearBala(jugador); yield return new WaitForFixedUpdate(); yield return null;
        Check(visual.Estado==VisualParryMateo.EstadoParry.Normal && exitos==1 && perfectos==0,
            "Un bloqueo físico tardío produce el estado verde sin premio perfecto");
        Check(PerfectosRegistrados()==0,"El éxito verde tampoco añade perfectos a la puntuación");
        Time.timeScale=.2f; yield return new WaitForSeconds(.07f); yield return Captura("02-Parry-normal-verde");
        Time.timeScale=1f; if(bala!=null)Object.Destroy(bala.gameObject);
        Raton(false); yield return new WaitForSeconds(.7f);
        yield return Pulsar(); bala=CrearBala(jugador); yield return new WaitForFixedUpdate(); yield return null;
        Check(visual.Perfecto && exitos==2 && perfectos==1,"El bloqueo físico preciso activa el dorado y registra un solo perfecto");
        Check(PerfectosRegistrados()==1,"El éxito dorado registra exactamente un perfecto en el nivel");
        Time.timeScale=.2f; yield return new WaitForSeconds(.1f); yield return Captura("03-Parry-perfecto-dorado");
        Time.timeScale=1f; if(bala!=null)Object.Destroy(bala.gameObject);
        parry.BloqueoConfirmado-=contar; Raton(false); yield return new WaitForSeconds(.5f);

        Teclado(Key.S); yield return new WaitForSeconds(.2f);
        Check(acciones.EstadoActual=="AgachadoReposo","La transición de rodillas termina en reposo agachado");
        float x=rb.position.x;
        Teclado(Key.S,Key.D); yield return new WaitForSeconds(.2f);
        Sprite paso=acciones.Imagen.sprite; yield return new WaitForSeconds(.1f);
        Check(rb.position.x>x+.2f, $"S+D desplaza a Mateo agachado: {x} a {rb.position.x}, v={rb.linearVelocity}");
        Check(acciones.EstadoActual=="CaminarAgachado", "La marcha agachada mantiene su clip: "+acciones.EstadoActual);
        Check(paso!=acciones.Imagen.sprite, "El ciclo cambia de fotograma de piernas: "+paso.name+" a "+acciones.Imagen.sprite.name);
        Check(acciones.Imagen.transform.localScale==Vector3.one && acciones.Imagen.sprite.texture.name=="Mateo_Acciones2026",
            "La marcha usa dibujos con pistola sin estirar el personaje");
        yield return Captura("04-Marcha-agachado");
        x=rb.position.x; Teclado(Key.S,Key.A); yield return new WaitForSeconds(.2f);
        Check(rb.position.x<x-.2f,"S+A conserva el desplazamiento agachado hacia la izquierda");
        Teclado(); yield return new WaitForSeconds(.2f);
        movimiento.SendMessage("Saltar"); yield return new WaitForSeconds(.12f);
        Check(acciones.EstadoActual!="DobleSalto","El primer salto no activa el impulso exclusivo del segundo");
        var impulso = acciones.transform.Find("Impulso del segundo salto").GetComponent<ParticleSystem>();
        Check(impulso.particleCount == 0, "El primer salto no emite partículas del impulso aéreo");
        movimiento.SendMessage("Saltar"); yield return null; yield return null;
        Check(acciones.EstadoActual=="DobleSalto" && rb.linearVelocity.y>0f,"El segundo impulso ejecuta su clip corporal exclusivo");
        Check(impulso.particleCount > 0 && acciones.transform.Find("Estela del segundo salto").GetComponent<TrailRenderer>().emitting,
            "Solo el segundo salto emite fragmentos azules y una estela breve");
        Time.timeScale=.2f; yield return new WaitForSeconds(.14f); yield return Captura("05-Doble-salto"); Time.timeScale=1f;
        yield return new WaitForSeconds(.6f);

        var vidaPadre=padre.GetComponent<Health>(); vidaPadre.Invulnerable=false;
        Color basePadre=padre.GetComponent<SpriteRenderer>().color;
        bool oscuro=false; sonda.AlFinalDelFrame=()=>{oscuro=padre.GetComponent<SpriteRenderer>().color.r<basePadre.r*.8f;};
        vidaPadre.RecibirDanio(1); yield return null; yield return null;
        Check(oscuro,"Padre Pasta oscurece la silueta durante el daño");
        sonda.AlFinalDelFrame=null; Time.timeScale=.2f;
        vidaPadre.RecibirDanio(1); yield return Captura("06-Danio-silueta"); Time.timeScale=1f;
        yield return new WaitForSeconds(.2f);
        Check(padre.GetComponent<SpriteRenderer>().color==basePadre,"El color original vuelve después del destello breve");
        Check(!padre.transform.Find("Escudo") || !padre.transform.Find("Escudo").GetComponent<SpriteRenderer>().enabled,
            "El escudo de Padre Pasta no dibuja un círculo de daño");

        // Jefe Renato: únicamente se cambia el patrón externo.
        SesionJuego.Reiniciar(); PermitirReintento("Level1_Renato"); SesionJuego.GuardarProgresoOleadas("Level1_Renato",3);
        SceneManager.LoadScene("Level1_Renato"); yield return null; yield return null;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>(); jugador.Invulnerable=true;
        var jefe=Object.FindFirstObjectByType<BossController>();
        yield return Esperar(()=>jefe.enabled,"Renato conserva su entrada desde las oleadas");
        jefe.StopAllCoroutines();
        var vista=jefe.GetComponent<PresentacionRenato>(); var movilidad=jefe.GetComponent<SeguirCamaraX>();
        var ataque=jefe.GetComponentsInChildren<AtaqueExterno>(true).First();
        int emitidos=0; bool desdeNariz=true; float movido=0f; Vector3 ultima=jefe.transform.position;
        Action<Bullet> registrar=b=>{emitidos++;desdeNariz&=Vector2.Distance(b.transform.position,vista.OrigenDisparo)<.02f;};
        ataque.ProyectilEmitido+=registrar;
        bool terminado=false;
        jefe.StartCoroutine(Ejecutar());
        IEnumerator Ejecutar(){yield return ataque.Ejecutar(jugador.transform);terminado=true;}
        bool capturado=false, salidaCapturada=false;
        float limite=Time.realtimeSinceStartup+18f;
        while(!terminado && Time.realtimeSinceStartup<limite)
        {
            movido+=Vector3.Distance(ultima,jefe.transform.position); ultima=jefe.transform.position;
            bool ecoSeparado=jefe.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name=="Imagen residual de Renato" &&
                r.enabled && r.color.a>.08f && Vector2.Distance(r.bounds.center,vista.Cuerpo.bounds.center)>1.2f);
            if(movilidad.Trasladando && ecoSeparado && !capturado){yield return Captura("07-Renato-traslado");capturado=true;}
            if(emitidos>0 && !salidaCapturada)
            {
                yield return new WaitForSeconds(.04f);
                yield return Captura("10-Renato-salida-mocos");
                salidaCapturada=true;
            }
            yield return null;
        }
        Check(terminado && emitidos>=2 && movido>3f,"Renato se prepara y cambia de posición antes de repetir sus mocos");
        Check(desdeNariz,"Todos los mocos del patrón nacen en la nariz real de Renato");
        Check(capturado,"La captura de traslado observa a Renato mientras ya recorre el arco");
        Check(salidaCapturada,"La salida de mocos se captura durante el lanzamiento real");
        Check(jefe.GetComponent<VisualTrasladoRenato>()!=null,"El traslado tiene estela e imágenes residuales reutilizables");
        ataque.ProyectilEmitido-=registrar;
        bool renatoOscuro=false;
        Color colorRenato=vista.Cuerpo.color;
        var saludRenato=jefe.GetComponent<Health>(); saludRenato.Invulnerable=false;
        sonda.AlFinalDelFrame=()=>renatoOscuro|=vista.Cuerpo.color.r<colorRenato.r*.8f;
        saludRenato.RecibirDanio(1); yield return null; yield return null;
        Check(renatoOscuro,"Renato recibe el mismo oscurecimiento de silueta que Padre Pasta y los Cell");
        sonda.AlFinalDelFrame=null;

        var voladores=new List<EnemigoMenor>();
        foreach(string nombre in new[]{"CellVolador","CellVoladorMorado"})
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Enemigos/CellJunior/Prefabs/"+nombre+".prefab");
            var enemigo=Object.Instantiate(prefab,new Vector3(voladores.Count==0?-5f:5f,2f,0),Quaternion.identity).GetComponent<EnemigoMenor>();
            enemigo.Configurar(jugador,-10f,10f); Poner(enemigo,"siguienteAtaque",Time.time+99f); voladores.Add(enemigo);
        }
        yield return new WaitForSeconds(.6f);
        foreach(var enemigo in voladores)
        {
            var vuelo=enemigo.GetComponent<AnimacionVueloCellJunior>();
            Check(vuelo.UsaFotogramas && enemigo.GetComponent<PresentacionEnemigoMenor>().Imagen.sprite.texture.name=="CellJunior_Vuelo2026",
                enemigo.name+" usa fotogramas de vuelo específicos y conserva su variante");
        }
        yield return Captura("08-Cell-vuelo");
        voladores[0].StartCoroutine("Picada"); voladores[1].StartCoroutine("Rafaga");
        yield return new WaitForSeconds(.08f);
        Check(voladores[0].EstadoActual==EnemigoMenor.EstadoEnemigo.Amago && voladores[1].EstadoActual==EnemigoMenor.EstadoEnemigo.PreparandoRafaga,
            "La variante roja prepara la picada y la morada prepara el disparo aéreo");
        yield return new WaitForSeconds(.52f); yield return Captura("09-Cell-ataques-aereos");
        yield return new WaitForSeconds(1.8f);
        Check(voladores.All(e=>e.EstadoActual==EnemigoMenor.EstadoEnemigo.Buscando),"Ambos ataques regresan al vuelo después de recuperarse");
        foreach(var enemigo in voladores)
        {
            Poner(enemigo,"siguienteAtaque",Time.time+99f);
            enemigo.Vida.Invulnerable=false;
            bool gris=false; var imagen=enemigo.GetComponent<PresentacionEnemigoMenor>().Imagen;
            sonda.AlFinalDelFrame=()=>gris|=imagen.color.r<.8f;
            enemigo.Vida.RecibirDanio(1); yield return null; yield return null;
            Check(gris,enemigo.name+" oscurece su silueta sin reiniciar la animación de vuelo");
            sonda.AlFinalDelFrame=null;
        }
        bool dentro=true, horizontal=false; var cuadros=new HashSet<Sprite>();
        rb=jugador.GetComponent<Rigidbody2D>(); rb.gravityScale=0f; rb.linearVelocity=Vector2.zero;
        for(float t=0;t<5f;t+=Time.deltaTime)
        {
            rb.position=new Vector2(Mathf.Sin(t*4f)*20f,t%2f<1f?-12f:8f);
            foreach(var enemigo in voladores)
            {
                Rect arena=(Rect)typeof(EnemigoMenor).GetField("arenaVuelo",Privado).GetValue(enemigo);
                Bounds b=enemigo.GetComponent<PresentacionEnemigoMenor>().Imagen.bounds;
                dentro&=b.min.y>=arena.yMin-.03f && b.min.x>=arena.xMin-.03f && b.max.x<=arena.xMax+.03f && b.max.y<=arena.yMax+.03f;
                cuadros.Add(enemigo.GetComponent<PresentacionEnemigoMenor>().Imagen.sprite);
                horizontal|=enemigo.GetComponent<AnimacionVueloCellJunior>().EstadoActual=="Desplazar";
            }
            yield return null;
        }
        Check(dentro,"Ambas variantes mantienen toda su silueta dentro de la arena y sobre el suelo");
        Check(horizontal && cuadros.Count>=6,"El vuelo lateral usa varios fotogramas horizontales con aleteo: "+cuadros.Count);
        Check(voladores.All(e=>e.GetComponent<CircleCollider2D>().radius>0f && e.GetComponent<Rigidbody2D>().gravityScale==0f),
            "Las animaciones conservan las hitboxes y la configuración de vuelo");

        SesionJuego.Reiniciar(); PermitirReintento("Level2_PadrePasta"); SceneManager.LoadScene("Level2_PadrePasta");
        yield return null; yield return null;
        SesionJuego.VidasExtra=1;
        jugador=GameObject.FindGameObjectWithTag("Player").GetComponent<Health>(); jugador.RecibirDanio(999);
        yield return Esperar(()=>Time.timeScale==0f,"La derrota sigue abriendo la pantalla de revancha");
        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.GetComponentInChildren<TMP_Text>()?.text=="Revancha").onClick.Invoke();
        yield return null; yield return null;
        Check(Object.FindObjectsByType<VisualParryMateo>(FindObjectsSortMode.None).Length==1 &&
            !Object.FindFirstObjectByType<VisualParryMateo>().Activo && Object.FindObjectsByType<AnimacionAccionesMateo>(FindObjectsSortMode.None).Length==1,
            "Revancha reinicia los estados y evita duplicar reproductores o efectos");
        Check(SceneManager.GetActiveScene().GetRootGameObjects().All(r=>r.GetComponentsInChildren<Component>(true).All(c=>c!=null)),
            "La escena reiniciada no contiene scripts ni componentes faltantes");
    }
}

[DefaultExecutionOrder(1000)]
public sealed class SondaVisual2026 : MonoBehaviour
{
    public Action AlFinalDelFrame;
    private void LateUpdate()=>AlFinalDelFrame?.Invoke();
    public void Capturar(string nombre)
    {
        var camara=Camera.main;
        var destino=RenderTexture.GetTemporary(1280,720,24);
        var previo=camara.targetTexture; var activo=RenderTexture.active; float aspecto=camara.aspect;
        try
        {
            camara.targetTexture=destino; camara.aspect=16f/9f;
            RenderPipeline.SubmitRenderRequest(camara,new UniversalRenderPipeline.SingleCameraRequest{destination=destino});
            RenderTexture.active=destino;
            var textura=new Texture2D(1280,720,TextureFormat.RGB24,false);
            textura.ReadPixels(new Rect(0,0,1280,720),0,0); textura.Apply();
            File.WriteAllBytes("Logs/Animaciones2026/"+nombre+".png",textura.EncodeToPNG());
            Object.Destroy(textura);
        }
        finally {camara.targetTexture=previo;camara.aspect=aspecto;RenderTexture.active=activo;RenderTexture.ReleaseTemporary(destino);}
    }
}
