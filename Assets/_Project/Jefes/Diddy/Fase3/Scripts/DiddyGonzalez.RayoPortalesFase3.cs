using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    [Header("Rayo normal - portales A / B / C (no modifica Jackpot)")]
    [SerializeField,Min(.6f)] private float cargaPortales3=1.5f;
    [SerializeField,Min(.2f)] private float aperturaPortales3=.5f;
    [SerializeField,Min(.6f)] private float advertenciaPortales3=1f;
    [SerializeField,Min(.5f)] private float activoPortales3=2f;
    [SerializeField,Min(.2f)] private float cierrePortales3=.5f;
    [SerializeField,Min(.5f)] private float recuperacionPortales3=1.5f;
    [SerializeField,Range(.5f,1.1f)] private float grosorPortales3=.9f;
    [SerializeField,Range(.5f,.9f)] private float alturaRayoInferior3=.65f;
    [SerializeField] private Vector2 limitesRayoPortales3=new Vector2(-3.5f,13f);
    [SerializeField,Min(1)] private float velocidadReferenciaPortales3=6f;
    [SerializeField,Min(.5f)] private float intervaloDanioPortales3=1f;
    [SerializeField,Range(0,.08f)] private float impulsoPortales3=.035f;

    private int siguienteRayoPortales3,versionRayoPortales3;
    private GameObject efectosRayoPortales3;
    private SpriteRenderer entradaPortal3,salidaPortal3,energiaPortal3,conexionPortal3,avisoPortal3,brilloPortal3,particulasNucleoPortal3;
    private readonly List<SpriteRenderer> detallesPortales3=new List<SpriteRenderer>();
    private readonly List<Health> participantesRayoPortales3=new List<Health>();
    private readonly Dictionary<Health,float> danioPortalesHasta3=new Dictionary<Health,float>();
    public bool RayoPortalesEnCurso3 { get; private set; }
    public bool RayoPortalesDaniando3 { get; private set; }
    public VarianteRayoDiddy UltimoPatronRayo3 { get; private set; }
    public PlanRayoPortalesDiddy PlanRayo3 { get; private set; }
    public float AdvertenciaRayoCalculada3 { get; private set; }

    private IEnumerator RayoNormalPortales3()
    { yield return EjecutarRayoPortales3((VarianteRayoDiddy)(siguienteRayoPortales3++%3)); }

    private bool RayoPortalesVigente3(int version)=>version==versionRayoPortales3&&efectosRayoPortales3!=null&&
        Fase3Activa&&isActiveAndEnabled&&!terminando&&!SesionJuego.EnReaparicion&&jugador.VidaActual>0&&ParteViva3(2);

    private IEnumerator EjecutarRayoPortales3(VarianteRayoDiddy variante)
    {
        if(!ParteViva3(2))yield break;
        LimpiarRayoPortales3();int version=versionRayoPortales3;
        var terreno=GameObject.Find("Ground").GetComponent<Collider2D>();
        float min=Mathf.Max(limitesRayoPortales3.x,terreno.bounds.min.x+.3f);
        float max=Mathf.Min(limitesRayoPortales3.y,terreno.bounds.max.x-.3f);
        float techo=suelo+11f;
        if(Camera.main!=null&&Camera.main.orthographic)
        {
            var cam=Camera.main;float semiancho=cam.orthographicSize*cam.aspect;
            min=Mathf.Max(min,cam.transform.position.x-semiancho+.65f);
            max=Mathf.Min(max,cam.transform.position.x+semiancho-.65f);
            techo=cam.transform.position.y+cam.orthographicSize-.7f;
        }
        if(max-min<5f||techo-suelo<4f)
        {Debug.LogWarning("Diddy rayo: revisa los limites de arena/camara.",this);yield break;}
        var plataformas=FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None);
        Collider2D baja=null,elegida=null;float distancia=float.PositiveInfinity;
        float altoJugador=Mathf.Max(2f,colisionJugador.bounds.size.y);
        foreach(var plataforma in plataformas)
        {
            if(plataforma.gameObject.scene!=gameObject.scene)continue;
            var caja=plataforma.GetComponent<Collider2D>();
            if(baja==null||caja.bounds.max.y<baja.bounds.max.y)baja=caja;
            float d=Mathf.Abs(caja.bounds.max.y+altoJugador*.5f-ObjetivoFase3.y);
            if(d<distancia){distancia=d;elegida=caja;}
        }
        if(baja==null){Debug.LogWarning("Diddy rayo: falta la plataforma de refugio.",this);yield break;}
        PlanRayo3=PlanRayoPortalesDiddy.Crear(variante,min,max,suelo,techo,alturaRayoInferior3,
            elegida.bounds.max.y,altoJugador,ObjetivoFase3.x,grosorPortales3*.72f);
        AdvertenciaRayoCalculada3=advertenciaPortales3;
        if(variante==VarianteRayoDiddy.Inferior)
            foreach(var h in participantesRobot3)if(h!=null&&h.VidaActual>0)
                AdvertenciaRayoCalculada3=Mathf.Max(AdvertenciaRayoCalculada3,
                    PlanRayoPortalesDiddy.AdvertenciaInferior(advertenciaPortales3,cargaPortales3,aperturaPortales3,
                        h.transform.position.x,baja.bounds.min.x,baja.bounds.max.x,velocidadReferenciaPortales3));
        UltimoPatronRayo3=variante;RayoPortalesEnCurso3=true;
        efectosRayoPortales3=new GameObject("Energia redirigida - rayo normal");
        efectosRayoPortales3.transform.SetParent(azotea3,true);
        // Also cancel if the other cooperative participant dies while the boss
        // switches targets and keeps its normal combat coroutine running.
        foreach(var h in participantesRobot3)if(h!=null)
        {h.OnMuerte+=LimpiarRayoPortales3;participantesRayoPortales3.Add(h);}
        Vector2 inicio=new Vector2(PlanRayo3.InicioX,PlanRayo3.InicioY),fin=new Vector2(PlanRayo3.FinX,PlanRayo3.FinY);
        string refugio=variante==VarianteRayoDiddy.Inferior?"Sube a una plataforma: el suelo sera peligroso.":
            variante==VarianteRayoDiddy.Superior?"Baja al suelo: el rayo cubrira la plataforma.":"Muevete hacia un costado: la columna queda fija.";
        Mensaje("RAYO "+(char)('A'+(int)variante)+" - "+variante.ToString().ToUpperInvariant()+"\n"+refugio);
        EstadoRobot3="Carga de portales";Pose3("Cargar",cargaPortales3);
        brilloPortal3=VisualPortal3("Carga morada del nucleo","Carga",LenteRobot3,1f,25);
        particulasNucleoPortal3=VisualPortal3("Particulas del nucleo","Residuos",LenteRobot3,1.4f,26);
        // The same narrow line and translucent band warn the exact damaging segment.
        avisoPortal3=VisualPortal3("Advertencia del rayo sin danio","Rayo",inicio,1f,23);
        AjustarTramoPortal3(avisoPortal3,inicio,fin,PlanRayo3.Grosor);avisoPortal3.color=new Color(.7f,.3f,1f,.18f);
        var linea=VisualPortal3("Centro de trayectoria sin danio","Rayo",inicio,1f,24);
        AjustarTramoPortal3(linea,inicio,fin,.045f);linea.color=new Color(1,.65f,1f,.8f);
        try
        {
            for(float t=0;t<cargaPortales3&&RayoPortalesVigente3(version);t+=Time.deltaTime)
            {
                float p=t/cargaPortales3;ActualizarEntradaPortal3();
                brilloPortal3.transform.localScale=Vector3.one*((.5f+p*.9f)/brilloPortal3.sprite.bounds.size.x);
                brilloPortal3.color=new Color(1,1,1,.35f+.65f*p);
                particulasNucleoPortal3.color=new Color(.8f,.55f,1f,.2f+.5f*p);
                yield return null;
            }
            if(!RayoPortalesVigente3(version))yield break;
            entradaPortal3=VisualPortal3("Portal entrada del nucleo","AnilloNucleo",LenteRobot3+Vector2.right*1.2f,1f,27);
            salidaPortal3=VisualPortal3("Portal salida del rayo","AnilloNucleo",inicio,1f,27);
            for(float t=0;t<aperturaPortales3&&RayoPortalesVigente3(version);t+=Time.deltaTime)
            {ActualizarEntradaPortal3();EscalaPortales3(Mathf.SmoothStep(0,1,t/aperturaPortales3));yield return null;}
            if(!RayoPortalesVigente3(version))yield break;
            EscalaPortales3(1);EstadoRobot3="Advertencia de rayo";
            for(float t=0;t<AdvertenciaRayoCalculada3&&RayoPortalesVigente3(version);t+=Time.deltaTime)
            {ActualizarEntradaPortal3();avisoPortal3.color=new Color(.8f,.35f,1f,.18f+.08f*Mathf.Sin(t*12));yield return null;}
            if(!RayoPortalesVigente3(version))yield break;
            avisoPortal3.enabled=false;linea.enabled=false;EstadoRobot3="Rayo "+(char)('A'+(int)variante);
            Pose3("Disparar",activoPortales3);impulso?.GenerateImpulse(impulsoPortales3);
            SonarAtaqueDiddy(BancoAudioTorneo.RobotRayo, .8f);
            energiaPortal3=VisualPortal3("Rayo de salida activo","Rayo",inicio,1f,24);
            conexionPortal3=VisualPortal3("Energia cintura a portal - sin danio","Rayo",LenteRobot3,1f,24);
            var destello=VisualPortal3("Destello de apertura del rayo","Carga",inicio,1.5f,28);
            for(int i=1;i<=3;i++)
                VisualPortal3("Electricidad del rayo","Residuos",Vector2.Lerp(inicio,fin,i/4f),.9f,25);
            RayoPortalesDaniando3=true;
            for(float t=0;t<activoPortales3&&RayoPortalesVigente3(version);t+=Time.deltaTime)
            {
                ActualizarEntradaPortal3();AjustarTramoPortal3(energiaPortal3,inicio,fin,grosorPortales3);
                AjustarTramoPortal3(conexionPortal3,LenteRobot3,entradaPortal3.transform.position,grosorPortales3*.65f);
                destello.color=new Color(1,1,1,Mathf.Clamp01(1-t/.18f));
                AplicarDanioRayoPortales3();yield return null;
            }
            RayoPortalesDaniando3=false;
            if(!RayoPortalesVigente3(version))yield break;
            destello.enabled=false;
            EstadoRobot3="Cierre de portales";
            for(float t=0;t<cierrePortales3&&RayoPortalesVigente3(version);t+=Time.deltaTime)
            {
                float p=1-t/cierrePortales3;ActualizarEntradaPortal3();EscalaPortales3(p);
                AjustarTramoPortal3(conexionPortal3,LenteRobot3,entradaPortal3.transform.position,grosorPortales3*.65f);
                foreach(var r in detallesPortales3)if(r!=null)r.color=new Color(r.color.r,r.color.g,r.color.b,p);
                yield return null;
            }
        }
        finally {if(version==versionRayoPortales3)LimpiarRayoPortales3();}
        if(!terminando&&jugador.VidaActual>0)
        {
            EstadoRobot3="Recuperacion";Pose3("Recuperar",recuperacionPortales3);
            yield return new WaitForSeconds(recuperacionPortales3);
        }
    }

    private SpriteRenderer VisualPortal3(string nombre,string recurso,Vector2 punto,float ancho,int orden)
    {
        var r=Visual3(nombre,punto,DibujosFase3(recurso)[0],ancho,orden);
        r.transform.SetParent(efectosRayoPortales3.transform,true);
        r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,DibujosFase3(recurso),12f);
        detallesPortales3.Add(r);return r;
    }
    private static void AjustarTramoPortal3(SpriteRenderer r,Vector2 inicio,Vector2 fin,float ancho)
    {
        Vector2 delta=fin-inicio;r.transform.position=(inicio+fin)*.5f;
        r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
        r.transform.localScale=new Vector3(delta.magnitude/r.sprite.bounds.size.x,ancho/r.sprite.bounds.size.y,1);
    }
    private void ActualizarEntradaPortal3()
    {
        brilloPortal3.transform.position=LenteRobot3;
        particulasNucleoPortal3.transform.position=LenteRobot3;
        if(entradaPortal3!=null)entradaPortal3.transform.position=LenteRobot3+Vector2.right*1.2f;
    }
    private void EscalaPortales3(float apertura)
    {
        foreach(var r in new[]{entradaPortal3,salidaPortal3})
        {
            r.transform.localScale=new Vector3(.72f/r.sprite.bounds.size.x,1.7f/r.sprite.bounds.size.y,1)*Mathf.Max(.001f,apertura);
            r.transform.rotation=Quaternion.Euler(0,0,r==salidaPortal3?PlanRayo3.Angulo:0);
        }
    }
    private void AplicarDanioRayoPortales3()
    {
        if(!RayoPortalesDaniando3||SesionJuego.EnPausa||Time.timeScale<=0||SesionJuego.EnReaparicion||terminando||!ParteViva3(2))return;
        var plan=PlanRayo3;Vector2 centro=new Vector2((plan.InicioX+plan.FinX)*.5f,(plan.InicioY+plan.FinY)*.5f);
        int n=Physics2D.OverlapBox(centro,new Vector2(plan.Largo,plan.Grosor),plan.Angulo,filtroJugadoresRobot3,contactosRobot3);
        for(int i=0;i<n;i++)
        {
            if(!contactosRobot3[i].TryGetComponent(out Health h)||h.VidaActual<=0||h.EsInvulnerable)continue;
            if(danioPortalesHasta3.TryGetValue(h,out float hasta)&&Time.time<hasta)continue;
            if(h.TryGetComponent(out PlayerParry escudo)&&escudo.EscudoActivo)continue;
            if(h.RecibirDanio(danioRobot3))danioPortalesHasta3[h]=Time.time+intervaloDanioPortales3;
            // Death events may synchronously clear the entire attack and overlap buffer.
            if(!RayoPortalesDaniando3||SesionJuego.EnReaparicion)break;
        }
    }
    private void LimpiarRayoPortales3()
    {
        versionRayoPortales3++;RayoPortalesDaniando3=false;RayoPortalesEnCurso3=false;
        foreach(var h in participantesRayoPortales3)if(h!=null)h.OnMuerte-=LimpiarRayoPortales3;
        participantesRayoPortales3.Clear();
        if(efectosRayoPortales3!=null){efectosRayoPortales3.SetActive(false);Destroy(efectosRayoPortales3);}
        efectosRayoPortales3=null;entradaPortal3=salidaPortal3=energiaPortal3=conexionPortal3=avisoPortal3=brilloPortal3=particulasNucleoPortal3=null;
        detallesPortales3.Clear();danioPortalesHasta3.Clear();
    }
}
