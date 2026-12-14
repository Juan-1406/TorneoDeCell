using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    [Serializable] private sealed class RecursoRobot
    {
        public string nombre;
        public Sprite[] cuadros;
        public Vector2[] lentes, manos, lanzadores, rodillos, cabinas;
    }
    [Header("Ultima apuesta - recursos")]
    [SerializeField] private RecursoRobot[] recursosFase3;
    [Header("Robot - componentes y escala")]
    [SerializeField,Min(1)] private int vidaLanzador3=500,vidaRodillos3=650,vidaNucleo3=900,vidaCabina3=600;
    [SerializeField,Range(1.8f,3f)] private float escalaRobot3=2.5f;
    [SerializeField,Range(-9f,-6f)] private float posicionRobotX3=-7.8f;
    [Header("Robot - balance")]
    [SerializeField,Min(.6f)] private float cargaRayo3=1.5f;
    [SerializeField,Min(.3f)] private float duracionRayo3=1.2f,preparacionPunio3=.7f;
    [SerializeField,Min(.6f)] private float advertenciaExplosion3=1f;
    [SerializeField,Min(.6f)] private float recuperacionRobot3=1.6f,recuperacionJackpot3=2.8f;
    [SerializeField,Range(2,3)] private int maximoDronesRobot3=2;
    [SerializeField,Range(24,64)] private int maximoBalasRobot3=48;
    [SerializeField,Min(1)] private int danioRobot3=1,vidaDronRobot3=65;
    [SerializeField,Min(1f)] private float rapidezFichas3=5.8f,rapidezMisil3=4.4f;
    [SerializeField,Range(25,85)] private float giroMisil3=55f;
    public bool Fase3Activa { get; private set; }
    public bool Fase3Preparada => recursosFase3!=null&&recursosFase3.Length>=45;
    public int EtapaRobot3 { get; private set; }=1;
    public int AtaqueRobot3Actual { get; private set; }=-1;
    public string EstadoRobot3 { get; private set; }="Apagado";
    public bool JackpotEnCurso3 { get; private set; }
    public float AvisoExplosion3=>advertenciaExplosion3;
    public Vector2 ObjetivoFase3=>colisionJugador!=null?(Vector2)colisionJugador.bounds.center:(Vector2)jugador.transform.position;
    internal Health JugadorFase3Actual=>jugador;
    public IReadOnlyList<PuntoDebilRobotDiddy> ComponentesRobot3=>partesRobot3;
    private readonly List<PuntoDebilRobotDiddy> partesRobot3=new List<PuntoDebilRobotDiddy>();
    private readonly List<SpriteRenderer> avisosRobot3=new List<SpriteRenderer>();
    private readonly List<CamaraRoboticaDiddy> dronesRobot3=new List<CamaraRoboticaDiddy>();
    private readonly List<DadoRobotDiddy> dadosRobot3=new List<DadoRobotDiddy>();
    private readonly List<int> bolsaRobot3=new List<int>();
    private readonly List<SpriteRenderer> humoPartes3=new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> piezasRotas3=new List<SpriteRenderer>();
    private readonly Collider2D[] contactosRobot3=new Collider2D[8];
    private ContactFilter2D filtroJugadoresRobot3;
    private Health[] participantesRobot3;
    private Collider2D[] cuerposRobot3;
    private Transform azotea3, puntoSeguro3;
    private SpriteRenderer lanzadorRobot3,cargaRobot3,rayoRobot3;
    private SpriteRenderer humoGlobalRobot3;
    private readonly SpriteRenderer[] simbolosRobot3=new SpriteRenderer[3];
    private bool transicionRobot3,enAtaqueRobot3;
    private bool jackpotPresentado3;
    private string poseRobot3="Idle";
    private float inicioPoseRobot3,velocidadPoseRobot3=1f;
    private float finReaccionRobot3,proximaReaccionRobot3;
    private int ultimoAtaqueRobot3=-1;
    private float anguloRayoRobot3,largoRayoRobot3,grosorRayoRobot3;
    private sealed class ControlRobot3
    {
        public Health salud; public PlayerMovement movimiento;public PlayerShooting disparo;public PlayerParry parry;public Rigidbody2D rb;
        public bool mover,bloquear,defender,simular,invulnerable;
    }
    private readonly List<ControlRobot3> controlesRobot3=new List<ControlRobot3>();
    private Dictionary<string,RecursoRobot> mapaRecursosRobot3;
    private RecursoRobot Recurso3(string nombre)
    {
        if(mapaRecursosRobot3==null)
        {
            mapaRecursosRobot3=new Dictionary<string,RecursoRobot>(StringComparer.Ordinal);
            foreach(var r in recursosFase3)mapaRecursosRobot3.Add(r.nombre,r);
        }
        return mapaRecursosRobot3[nombre];
    }
    internal Sprite[] DibujosFase3(string nombre)=>nombre=="DronDestruccion"?DibujosFase2(nombre):Recurso3(nombre).cuadros;
    private void Pose3(string nombre,float duracion=0)
    {
        if(nombre!="Danio")finReaccionRobot3=0;
        poseRobot3=nombre;inicioPoseRobot3=Time.time;poseDelSet=null;
        cuerpo.transform.localScale=Vector3.one*escalaRobot3;cuerpo.flipX=false;
        cuerpo.enabled=true;animador.enabled=true;
        // Never expose the renderer's previous-phase sprite while changing states.
        cuerpo.sprite=DibujosFase3(nombre)[0];
        velocidadPoseRobot3=duracion>0?DibujosFase3(nombre).Length/(12f*duracion):1f;
        animador.speed=velocidadPoseRobot3;animador.Play("Fase3"+nombre,0,0);
        animador.Update(0f);
    }
    private Vector2 AnclaRobot3(int tipo)
    {
        var r=Recurso3(poseRobot3);var estado=animador.GetCurrentAnimatorStateInfo(0);
        float progreso=estado.IsName("Fase3"+poseRobot3)?estado.normalizedTime:(Time.time-inicioPoseRobot3)*12f*velocidadPoseRobot3/r.cuadros.Length;
        if(poseRobot3=="Idle"||poseRobot3=="Averiado"||poseRobot3=="Critico")progreso=Mathf.Repeat(progreso,1f);
        int frame=Mathf.Clamp(Mathf.FloorToInt(progreso*r.cuadros.Length),0,r.cuadros.Length-1);
        var puntos=tipo==1?r.manos:tipo==2?r.lanzadores:tipo==3?r.rodillos:tipo==4?r.cabinas:r.lentes;
        return cuerpo.transform.TransformPoint(puntos[frame]);
    }
    private Vector2 LenteRobot3=>AnclaRobot3(0);
    private Vector2 ManoRobot3=>AnclaRobot3(1);
    private Vector2 LanzadorRobot3=>AnclaRobot3(2);
    private bool ParteViva3(int i)=>i<partesRobot3.Count&&!partesRobot3[i].Destruido;
    private string IdleRobot3=>EtapaRobot3==1?"Idle":EtapaRobot3==2?"Averiado":"Critico";
    private void ActualizarObjetivoRobot3()
    {
        if(jugador.VidaActual>0||jugador.MuerteTemporal)return;
        Health activo=ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
        if(activo==null||activo==jugador)return;
        jugador.OnMuerte-=Detener;jugador=activo;jugador.OnMuerte+=Detener;
        colisionJugador=jugador.GetComponent<Collider2D>();impulso=jugador.GetComponent<Unity.Cinemachine.CinemachineImpulseSource>();
    }
    private void ComenzarFase3()
    {
        StopAllCoroutines();LimpiarFase2();LimpiarFlashes();OcultarReticula();marca.enabled=false;
        foreach(Transform panel in marca.transform) Destroy(panel.gameObject);
        Fase3Activa=true;Fase2Activa=false;ListaTerceraFase=true;SegundaFaseCompletada?.Invoke();
        vida.IniciarEtapa(vidaLanzador3+vidaRodillos3+vidaNucleo3+vidaCabina3);vida.Invulnerable=true;hurtbox.enabled=false;
        StartCoroutine(EntrarRobot3());
    }
    private IEnumerator EntrarRobot3()
    {
        transicionRobot3=true;EstadoRobot3="Transicion";
        while(SesionJuego.EnReaparicion||jugador.MuerteTemporal&&jugador.VidaActual==0) yield return null;
        BloquearControles3();
        var velo=new GameObject("Fundido hacia la azotea",typeof(Canvas));
        var canvas=velo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=180;
        fundidoFase2=new GameObject("Negro",typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<UnityEngine.UI.Image>();
        fundidoFase2.transform.SetParent(velo.transform,false);fundidoFase2.rectTransform.anchorMin=Vector2.zero;fundidoFase2.rectTransform.anchorMax=Vector2.one;
        fundidoFase2.rectTransform.offsetMin=fundidoFase2.rectTransform.offsetMax=Vector2.zero;fundidoFase2.raycastTarget=false;
        yield return Fundir2(0,1);
        PrepararAzotea3();Pose3("Encendido",2.1f);animador.speed=0;
        yield return Fundir2(1,0);
        if(fundidoFase2!=null) Destroy(fundidoFase2.transform.parent.gameObject);
        fundidoFase2=null;
        EstadoRobot3="Encendido";Mensaje("LA ÚLTIMA APUESTA\n¡La casa siempre gana, Mateo!");
        animador.speed=velocidadPoseRobot3;inicioPoseRobot3=Time.time;
        impulso?.GenerateImpulse(.065f);
        yield return new WaitForSeconds(2.1f);
        vida.Invulnerable=false;
        for(int i=0;i<partesRobot3.Count;i++) partesRobot3[i].Salud.Invulnerable=i==3;
        LiberarControles3();foreach(var h in participantesRobot3) h.DarInvulnerabilidad(1.6f);
        transicionRobot3=false;StartCoroutine(CombateRobot3());
    }
    private void BloquearControles3()
    {
        controlesRobot3.Clear();
        foreach(var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if(!h.CompareTag("Player")||h.gameObject.scene!=gameObject.scene) continue;
            var c=new ControlRobot3 { salud=h,movimiento=h.GetComponent<PlayerMovement>(),disparo=h.GetComponent<PlayerShooting>(),parry=h.GetComponent<PlayerParry>(),rb=h.GetComponent<Rigidbody2D>() };
            c.mover=c.movimiento!=null&&c.movimiento.enabled;c.bloquear=c.disparo!=null&&c.disparo.BloqueadoPorDialogo;c.defender=c.parry!=null&&c.parry.enabled;
            c.invulnerable=h.Invulnerable&&!(c.movimiento!=null&&c.movimiento.HaciendoDash);
            c.simular=c.rb!=null&&c.rb.simulated;
            if(c.movimiento!=null)c.movimiento.enabled=false;if(c.disparo!=null)c.disparo.BloqueadoPorDialogo=true;if(c.parry!=null)c.parry.enabled=false;
            if(c.rb!=null){c.rb.linearVelocity=Vector2.zero;c.rb.simulated=false;} h.Invulnerable=true;controlesRobot3.Add(c);
        }
    }
    private void LiberarControles3()
    {
        foreach(var c in controlesRobot3)
        {
            if(c.salud==null)continue;
            if(c.movimiento!=null)c.movimiento.enabled=c.mover;if(c.disparo!=null)c.disparo.BloqueadoPorDialogo=c.bloquear;if(c.parry!=null)c.parry.enabled=c.defender;
            if(c.rb!=null)c.rb.simulated=c.simular;c.salud.Invulnerable=c.invulnerable;
        }
        controlesRobot3.Clear();
    }
    private void PrepararAzotea3()
    {
        if(centroApuestas!=null)centroApuestas.gameObject.SetActive(false);
        var ambienteViejo=GetComponent<AmbientacionEscenario>();if(ambienteViejo!=null)ambienteViejo.enabled=false;
        azotea3=new GameObject("Azotea - ultima apuesta").transform;
        Sprite fondo=DibujosFase3("Azotea")[0];
        var r=Visual3("Azotea original",new Vector2(0,0),fondo,27f,-95);r.transform.SetParent(azotea3,true);
        var ground=GameObject.Find("Ground").GetComponent<Collider2D>();
        float centroCam=Camera.main!=null?Camera.main.transform.position.y:0f;
        float altura=fondo.bounds.size.y*27f/fondo.bounds.size.x;
        suelo=centroCam-altura*.33f;ground.transform.position+=Vector3.up*(suelo-ground.bounds.max.y);
        r.transform.position=new Vector3(0,centroCam,0);
        transform.position=new Vector3(posicionRobotX3,suelo,0);
        cuerpo.transform.localPosition=Vector3.zero;cuerpo.flipX=false;cuerpo.transform.localScale=Vector3.one*escalaRobot3;
        PrepararVisualCompletoRobot3();
        var jugadores=new List<Health>();var cajas=new List<Collider2D>();
        foreach(var h in FindObjectsByType<Health>(FindObjectsSortMode.None)) if(h.CompareTag("Player")&&h.gameObject.scene==gameObject.scene){jugadores.Add(h);cajas.Add(h.GetComponent<Collider2D>());}
        participantesRobot3=jugadores.ToArray();cuerposRobot3=cajas.ToArray();
        filtroJugadoresRobot3.SetLayerMask(LayerMask.GetMask("Player"));filtroJugadoresRobot3.useTriggers=false;
        puntoSeguro3=new GameObject("Spawn seguro de azotea").transform;puntoSeguro3.SetParent(azotea3,false);puntoSeguro3.position=new Vector3(10.5f,suelo+1f,0);
        Physics2D.SyncTransforms();
        foreach(var h in participantesRobot3)
        {
            var reap=h.GetComponent<ReaparicionMateo>();if(reap!=null){reap.ConfigurarPuntoSeguro(puntoSeguro3,ground);reap.ValidarAparicionInicial();}
        }
        Plataforma3(4.8f,2.2f,3.2f);Plataforma3(.8f,4.6f,3f);
        var baseRobot=new GameObject("Base mecanica solida");baseRobot.layer=LayerMask.NameToLayer("Ground");baseRobot.transform.SetParent(transform,false);
        baseRobot.transform.localPosition=Vector3.up*.275f;var apoyo=baseRobot.AddComponent<BoxCollider2D>();apoyo.size=new Vector2(6.6f,.55f);
        // The new body sheet already contains the launcher. Only its destroyed
        // overlay is separate; never draw the old independent launcher on top.
        lanzadorRobot3=Visual3("Lanzador integrado averiado",LanzadorRobot3,DibujosFase3("LanzadorIntegradoRoto")[0],1.65f,cuerpo.sortingOrder+4);
        lanzadorRobot3.enabled=false;
        lanzadorRobot3.transform.SetParent(azotea3,true);
        int[] vidas={vidaLanzador3,vidaRodillos3,vidaNucleo3,vidaCabina3};
        string[] nombres={"Lanzamisiles","Tragamonedas","Nucleo fotografico","Cabina protegida"};
        for(int i=0;i<4;i++)
        {
            var go=new GameObject(nombres[i]);go.layer=LayerMask.NameToLayer("Enemy");go.transform.SetParent(transform,false);
            go.AddComponent<Health>();var caja=go.AddComponent<BoxCollider2D>();caja.isTrigger=true;
            caja.size=i==0?new Vector2(1.65f,1.5f):i==1?new Vector2(2.25f,1.1f):i==2?new Vector2(1.45f,1.45f):new Vector2(1.9f,1.9f);
            var marcaParte=Visual3("Componente identificable",Vector2.zero,DibujosFase3("AnilloNucleo")[0],i==0?1.8f:1.55f,cuerpo.sortingOrder+2);
            marcaParte.transform.SetParent(go.transform,false);marcaParte.transform.localPosition=Vector3.zero;
            marcaParte.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(marcaParte,DibujosFase3("AnilloNucleo"),6f);
            var parte=go.AddComponent<PuntoDebilRobotDiddy>();parte.Configurar(this,i,vidas[i],marcaParte);partesRobot3.Add(parte);
        }
        for(int i=0;i<3;i++)
        {
            simbolosRobot3[i]=Visual3("Rodillo anunciado "+i,Vector2.zero,DibujosFase3("Cereza")[0],.43f,cuerpo.sortingOrder+3);
            simbolosRobot3[i].transform.SetParent(transform,true);simbolosRobot3[i].enabled=false;
        }
        var deco=azotea3.gameObject.AddComponent<AmbienteAzoteaDiddy>();deco.Configurar(this,r,suelo);
        humoGlobalRobot3=Visual3("Humo del robot averiado",(Vector2)transform.position+new Vector2(-1.7f,5.2f),DibujosFase3("Humo")[0],1.8f,cuerpo.sortingOrder+1);
        humoGlobalRobot3.transform.SetParent(transform,true);humoGlobalRobot3.color=new Color(.6f,.55f,.65f,.3f);humoGlobalRobot3.enabled=false;
        humoGlobalRobot3.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(humoGlobalRobot3,DibujosFase3("Humo"),6f);
        ActualizarPuntosRobot3();Physics2D.SyncTransforms();
    }
    private void Plataforma3(float x,float h,float ancho)
    {
        var go=new GameObject("Plataforma industrial "+h);go.layer=LayerMask.NameToLayer("Ground");go.transform.SetParent(azotea3,false);
        Sprite s=DibujosFase3("Plataforma")[0];float factor=ancho/s.bounds.size.x;float alto=s.bounds.size.y*factor;
        go.transform.position=new Vector3(x,suelo+h-alto*.5f,0);
        var r=go.AddComponent<SpriteRenderer>();r.sprite=s;r.sortingOrder=7;
        // Scale only the picture; collider dimensions remain in world units.
        var visual=new GameObject("Dibujo industrial").AddComponent<SpriteRenderer>();visual.transform.SetParent(go.transform,false);
        visual.sprite=s;visual.sortingOrder=7;visual.transform.localScale=Vector3.one*factor;Destroy(r);
        var col=go.AddComponent<BoxCollider2D>();col.size=new Vector2(ancho,.2f);col.offset=new Vector2(0,alto*.5f-.1f);col.usedByEffector=true;
        var ef=go.AddComponent<PlatformEffector2D>();ef.useOneWay=true;ef.useOneWayGrouping=true;ef.surfaceArc=165f;
        go.AddComponent<PlataformaRobotDiddy>().Configurar(col);
    }
    private void ActualizarPuntosRobot3()
    {
        if(!Fase3Activa||partesRobot3.Count<4) return;
        if(finReaccionRobot3>0&&Time.time>=finReaccionRobot3&&!enAtaqueRobot3&&!terminando)Pose3(IdleRobot3);
        if(humoGlobalRobot3!=null)humoGlobalRobot3.enabled=EtapaRobot3>1&&!terminando;
        Vector2 lente=LenteRobot3;
        partesRobot3[0].transform.position=LanzadorRobot3;
        lanzadorRobot3.transform.position=LanzadorRobot3;
        partesRobot3[1].transform.position=AnclaRobot3(3);
        partesRobot3[2].transform.position=lente;
        partesRobot3[3].transform.position=AnclaRobot3(4);
        if(cargaRobot3!=null)cargaRobot3.transform.position=lente;
        if(rayoRobot3!=null) FijarRayo3(lente);
        for(int i=0;i<3;i++) if(simbolosRobot3[i]!=null) simbolosRobot3[i].transform.position=(Vector2)partesRobot3[1].transform.position+Vector2.right*((i-1)*.52f);
    }
    internal void SumarDanioRobot3(int cantidad)
    {
        if(!Fase3Activa||terminando)return;
        vida.RecibirDanio(cantidad);
        float porcentaje=(float)vida.VidaActual/vida.VidaMaxima;
        EtapaRobot3=Mathf.Max(EtapaRobot3,porcentaje<=.3f?3:porcentaje<=.7f?2:1);
        if(!enAtaqueRobot3&&!transicionRobot3&&EstadoRobot3=="Idle"&&Time.time>=proximaReaccionRobot3&&vida.VidaActual>0)
        {
            Pose3("Danio",.45f);finReaccionRobot3=Time.time+.45f;proximaReaccionRobot3=Time.time+1.2f;
        }
    }
    internal void ComponenteDestruido3(int indice,Vector2 punto)
    {
        Fx3("ExplosionHumo",punto,2.5f);Fx3("Restos",punto,2f);impulso?.GenerateImpulse(.035f);
        if(indice==0&&lanzadorRobot3!=null)
        {
            lanzadorRobot3.enabled=true;lanzadorRobot3.color=new Color(.4f,.36f,.4f);
            foreach(var misil in FindObjectsByType<ProyectilRobotDiddy>(FindObjectsSortMode.None))misil.CancelarLanzador(this);
            LimpiarLluvia3();
        }
        if(indice==1)foreach(var s in simbolosRobot3)if(s!=null)s.enabled=false;
        if(indice==2)
        {
            if(cargaRobot3!=null)cargaRobot3.enabled=false;
            if(rayoRobot3!=null)rayoRobot3.enabled=false;
        }
        if(indice==1||indice==2)
        {
            var roto=Visual3("Pieza destruida permanente",punto,DibujosFase3(indice==1?"RodillosRotos":"NucleoRoto")[0],indice==1?2.2f:1.8f,cuerpo.sortingOrder+4);
            roto.transform.SetParent(partesRobot3[indice].transform,true);piezasRotas3.Add(roto);
        }
        if(indice<3)
        {
            var humo=Visual3("Averia persistente",punto,DibujosFase3("Humo")[0],1.5f,cuerpo.sortingOrder+1);
            humo.transform.SetParent(partesRobot3[indice].transform,true);humo.color=new Color(.6f,.55f,.65f,.36f);
            humo.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(humo,DibujosFase3("Humo"),6f);humoPartes3.Add(humo);
            if(!ParteViva3(0)&&!ParteViva3(1)&&!ParteViva3(2))
            {
                partesRobot3[3].Salud.Invulnerable=false;partesRobot3[3].name="Cabina vulnerable";
                Mensaje("¡LA CABINA ESTÁ EXPUESTA!\nSube a las plataformas y termina la apuesta.");
            }
        }
    }
    private void ReanudarRobot3()
    {
        if(transicionRobot3||terminando)return;
        StopAllCoroutines();LimpiarPeligrosRobot3();enAtaqueRobot3=false;Pose3(IdleRobot3);EstadoRobot3="Reaparicion";
        StartCoroutine(EsperarRobot3());
    }
    private IEnumerator EsperarRobot3()
    {
        while(jugador.VidaActual<=0||SesionJuego.EnReaparicion)yield return null;
        yield return new WaitForSeconds(1f);yield return CombateRobot3();
    }
    private void DestruirRobot3()
    {
        if(terminando)return;
        terminando=true;EstadoRobot3="Destruccion";StopAllCoroutines();LimpiarPeligrosRobot3();BloquearControles3();
        foreach(var r in piezasRotas3)if(r!=null)r.enabled=false;
        foreach(var p in partesRobot3)p.GetComponent<Collider2D>().enabled=false;
        StartCoroutine(DerrotaRobot3());
    }
    private IEnumerator DerrotaRobot3()
    {
        Pose3("Destruccion",3f);
        for(int i=0;i<6;i++)
        {
            Vector2 punto=(Vector2)transform.position+new Vector2((i%2==0?-.8f:1.5f),2f+i*.85f);
            Fx3("ExplosionHumo",punto,2.4f);Fx3("Restos",punto,2.5f);Sonido2(.85f);impulso?.GenerateImpulse(.055f);
            yield return new WaitForSeconds(.5f);
        }
        animador.speed=0f;cuerpo.color=new Color(.55f,.52f,.58f);if(lanzadorRobot3!=null)lanzadorRobot3.enabled=false;
        Mensaje("LA CASA PERDIÓ\n¡La última apuesta es de Mateo!");
        LiberarControles3();vida.ConfirmarMuerte();enabled=false;
    }
    private void LimpiarPeligrosRobot3()
    {
        LimpiarPatronFichas3();
        LimpiarLluvia3();
        JackpotEnCurso3=false;
        LimpiarFlashes();
        foreach(var d in dronesRobot3)if(d!=null){d.gameObject.SetActive(false);Destroy(d.gameObject);}dronesRobot3.Clear();
        foreach(var d in dadosRobot3)if(d!=null){d.gameObject.SetActive(false);Destroy(d.gameObject);}dadosRobot3.Clear();
        foreach(var a in avisosRobot3)if(a!=null){a.enabled=false;Destroy(a.gameObject);}avisosRobot3.Clear();
        if(cargaRobot3!=null)Destroy(cargaRobot3.gameObject);if(rayoRobot3!=null)Destroy(rayoRobot3.gameObject);
        cargaRobot3=rayoRobot3=null;
        if(lanzadorRobot3!=null)lanzadorRobot3.enabled=!ParteViva3(0)&&!terminando;
        foreach(var s in simbolosRobot3)if(s!=null)s.enabled=false;
    }
    private void CancelarRobot3()
    {
        if(!Fase3Activa)return;
        LimpiarPeligrosRobot3();LiberarControles3();if(animador!=null)animador.speed=0f;
        foreach(var p in partesRobot3)if(p!=null)p.GetComponent<Collider2D>().enabled=false;
    }
    private SpriteRenderer Visual3(string nombre,Vector2 posicion,Sprite sprite,float ancho,int orden)
    {
        var r=new GameObject(nombre).AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=orden;r.transform.position=posicion;
        r.transform.localScale=Vector3.one*(ancho/sprite.bounds.size.x);return r;
    }
    private void Fx3(string nombre,Vector2 posicion,float ancho)=>ImpactoSpriteDiddy.Crear(posicion,DibujosFase3(nombre),24,12f,0,ancho);
    internal void ExplosionMisil3(Vector2 punto)
    {
        if(!isActiveAndEnabled||terminando||SesionJuego.EnReaparicion)return;
        Fx3("Explosion",punto,2f);StartCoroutine(DanioExplosionMisil3(punto));
    }
    private IEnumerator DanioExplosionMisil3(Vector2 punto)
    {
        yield return new WaitForSeconds(.28f);DanioCirculo3(punto,.8f);
    }
    private void DanioCirculo3(Vector2 punto,float radio)
    {
        if(SesionJuego.EnReaparicion||terminando)return;
        for(int i=0;i<participantesRobot3.Length;i++) if(participantesRobot3[i]!=null&&participantesRobot3[i].VidaActual>0&&cuerposRobot3[i]!=null)
            if(((Vector2)cuerposRobot3[i].ClosestPoint(punto)-punto).sqrMagnitude<=radio*radio)participantesRobot3[i].RecibirDanio(danioRobot3);
    }
    private void DanioCaja3(Vector2 centro,Vector2 size,float angulo=0)
    {
        if(SesionJuego.EnReaparicion||terminando)return;
        int n=Physics2D.OverlapBox(centro,size,angulo,filtroJugadoresRobot3,contactosRobot3);
        for(int i=0;i<n;i++)if(contactosRobot3[i].TryGetComponent(out Health h))h.RecibirDanio(danioRobot3);
    }
}
