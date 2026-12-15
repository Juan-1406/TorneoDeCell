using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    [Header("Lluvia de misiles - patrones A / B / C")]
    [SerializeField,Range(6,9)] private int cantidadLluvia3=8;
    [SerializeField,Range(.75f,.8f)] private float coberturaLluvia3=.78f;
    [SerializeField] private Vector2 limitesLluvia3=new Vector2(-3.5f,14f);
    [SerializeField,Min(.1f)] private float avisoLluvia3=.8f;
    [SerializeField,Range(.15f,.25f)] private float intervaloLluvia3=.18f;
    [SerializeField,Min(10f)] private float ascensoLluvia3=24f,descensoLluvia3=32f;
    [SerializeField,Range(.04f,.12f)] private float salidaLluvia3=.055f;
    [SerializeField,Min(.2f)] private float recuperacionLluvia3=1.5f;
    [SerializeField,Range(.7f,1.5f)] private float anchoMisilLluvia3=1.15f;
    [SerializeField,Min(.2f)] private float radioExplosionLluvia3=.85f;
    [SerializeField,Min(1f)] private float anchoExplosionLluvia3=2.2f;
    [SerializeField,Tooltip("Referencia conservadora para alcanzar el refugio caminando. No modifica a Mateo."),Min(1f)]
    private float rapidezEsquivaLluvia3=6f;
    [SerializeField,Min(.4f)] private float margenRefugioLluvia3=.7f;
    [SerializeField,Range(0f,.08f)] private float impulsoLluvia3=.025f;
    private int siguienteLluvia3,zonaLluvia3;
    private readonly List<ProyectilRobotDiddy> proyectilesLluvia3=new List<ProyectilRobotDiddy>();
    private readonly List<SpriteRenderer> marcasLluvia3=new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> efectosLluvia3=new List<SpriteRenderer>();
    internal PatronLluviaDiddy PlanLluvia3 { get; private set; }
    public bool LluviaEnCurso3 { get; private set; }
    public int ImpactosLluvia3 { get; private set; }
    public float AvisoLluviaCalculado3 { get; private set; }
    private float siguienteImpulsoLluvia3;

    private IEnumerator EjecutarLluvia3(VarianteLluviaDiddy variante)
    {
        if(!ParteViva3(0))yield break;
        LimpiarLluvia3();LluviaEnCurso3=true;ImpactosLluvia3=0;
        var terreno=GameObject.Find("Ground").GetComponent<Collider2D>();
        float minimo=Mathf.Max(limitesLluvia3.x,terreno.bounds.min.x+.65f);
        float maximo=Mathf.Min(limitesLluvia3.y,terreno.bounds.max.x-.65f);
        if(Camera.main!=null&&Camera.main.orthographic)
            maximo=Mathf.Min(maximo,Camera.main.transform.position.x+Camera.main.orthographicSize*Camera.main.aspect-.45f);
        if(maximo-minimo<4f)
        {
            Debug.LogWarning("Lluvia de Diddy: revisa los limites del bombardeo en el Inspector.",this);
            LluviaEnCurso3=false;yield break;
        }
        PlanLluvia3=PatronLluviaDiddy.Crear(variante,minimo,maximo,coberturaLluvia3,cantidadLluvia3,zonaLluvia3);
        if(variante==VarianteLluviaDiddy.Zonas)zonaLluvia3++;
        string sentido=variante==VarianteLluviaDiddy.IzquierdaADerecha?"A: IZQUIERDA A DERECHA →":
            variante==VarianteLluviaDiddy.DerechaAIzquierda?"B: ← DERECHA A IZQUIERDA":"C: BOMBARDEO POR ZONAS";
        Mensaje("LLUVIA "+sentido+"\nRefugio verde: ¡muévete hacia él!");EstadoRobot3="Preparacion";
        // Show the refuge during deployment as well, so direction is readable early.
        float anchoSeguro=PlanLluvia3.SeguroMax-PlanLluvia3.SeguroMin;
        var refugio=MarcaLluvia3("Refugio seguro",new Vector2((PlanLluvia3.SeguroMin+PlanLluvia3.SeguroMax)*.5f,suelo+.1f),
            Mathf.Max(.7f,anchoSeguro-2*margenRefugioLluvia3),new Color(.2f,1f,.55f,.85f));
        yield return AbrirLanzador3();
        float techo=Camera.main!=null?Camera.main.transform.position.y+Camera.main.orthographicSize:7.5f;
        float entrada=techo+1.4f;
        EstadoRobot3="Ascenso de misiles";
        for(int i=0;i<PlanLluvia3.Impactos.Length&&ParteViva3(0);i++)
        {
            Vector2 salida=SalidaMisil3(i);
            CrearMisilLluvia3("MisilAscenso",salida,Vector2.up,ascensoLluvia3,90,true,terreno,null,techo+.9f);
            FxLluvia3("Propulsion",salida,.6f,18f);
            SonarAtaqueDiddy(BancoAudioTorneo.RobotMisil, .58f);
            yield return new WaitForSeconds(salidaLluvia3);
        }
        while(ParteViva3(0)&&proyectilesLluvia3.Exists(p=>p!=null&&p.gameObject.activeInHierarchy))yield return null;
        if(!ParteViva3(0)){LimpiarLluvia3();yield break;}
        EstadoRobot3="Advertencia de lluvia";
        var avisos=new List<SpriteRenderer>();
        foreach(float x in PlanLluvia3.Impactos)avisos.Add(MarcaLluvia3("Impacto anunciado",new Vector2(x,suelo+.1f),anchoExplosionLluvia3,new Color(1f,.12f,.18f,.95f)));
        DireccionLluvia3(refugio.transform,variante,minimo,maximo);
        AvisoLluviaCalculado3=avisoLluvia3;
        foreach(var h in participantesRobot3)
        {
            if(h==null||h.VidaActual<=0||!h.gameObject.activeInHierarchy)continue;
            var caja=h.GetComponent<Collider2D>();float cabeza=caja!=null?caja.bounds.max.y:h.transform.position.y+1f;
            float vuelo=Mathf.Max(0,(entrada-cabeza-.8f)/descensoLluvia3);
            AvisoLluviaCalculado3=Mathf.Max(AvisoLluviaCalculado3,PlanLluvia3.AdvertenciaNecesaria(h.transform.position.x,rapidezEsquivaLluvia3,vuelo,avisoLluvia3,margenRefugioLluvia3));
        }
        for(float t=0;t<AvisoLluviaCalculado3&&ParteViva3(0);t+=Time.deltaTime)
        {
            for(int i=0;i<avisos.Count;i++)if(avisos[i]!=null)
            {
                Color c=avisos[i].color;c.a=.65f+.3f*Mathf.PingPong(t*4f-i*.12f,1f);avisos[i].color=c;
            }
            yield return null;
        }
        if(!ParteViva3(0)){LimpiarLluvia3();yield break;}
        EstadoRobot3="Bombardeo";
        for(int i=0;i<PlanLluvia3.Impactos.Length&&ParteViva3(0);i++)
        {
            var misil=CrearMisilLluvia3("MisilCaida",new Vector2(PlanLluvia3.Impactos[i],entrada),Vector2.down,descensoLluvia3,-90,false,terreno,avisos[i],entrada+2f);
            if(misil==null)RetirarAvisoLluvia3(avisos[i]);
            yield return new WaitForSeconds(intervaloLluvia3);
        }
        while(ParteViva3(0)&&proyectilesLluvia3.Exists(p=>p!=null&&p.gameObject.activeInHierarchy))yield return null;
        if(!ParteViva3(0)){LimpiarLluvia3();yield break;}
        yield return CerrarLanzador3();
        RetirarAvisoLluvia3(refugio);LluviaEnCurso3=false;
        Pose3(IdleRobot3);EstadoRobot3="Recuperacion";
    }

    private ProyectilRobotDiddy CrearMisilLluvia3(string sprite,Vector2 punto,Vector2 rumbo,float rapidez,float orientacion,bool sube,Collider2D terreno,SpriteRenderer aviso,float techo)
    {
        var bala=EmitirRobot3(sprite,punto,rumbo,rapidez,4f,anchoMisilLluvia3,false,true,false,false,orientacion);
        if(bala==null)return null;
        var misil=bala.GetComponent<ProyectilRobotDiddy>();
        misil.ConfigurarLluvia(sube,terreno,aviso,techo);
        proyectilesLluvia3.Add(misil);return misil;
    }
    private SpriteRenderer MarcaLluvia3(string nombre,Vector2 punto,float ancho,Color color)
    {
        var r=AdvertenciaRobot3(nombre,punto,ancho);r.color=color;
        r.transform.localScale=new Vector3(r.transform.localScale.x,r.transform.localScale.y*.22f,1);
        marcasLluvia3.Add(r);return r;
    }
    private void DireccionLluvia3(Transform padre,VarianteLluviaDiddy variante,float minimo,float maximo)
    {
        if(variante==VarianteLluviaDiddy.Zonas)return;
        bool derecha=variante==VarianteLluviaDiddy.IzquierdaADerecha;
        float a=derecha?minimo+.4f:maximo-.4f,b=derecha?PlanLluvia3.SeguroMin-.2f:PlanLluvia3.SeguroMax+.2f,d=derecha?-.4f:.4f;
        var linea=new GameObject("Direccion del barrido").AddComponent<LineRenderer>();linea.transform.SetParent(padre,true);
        linea.sharedMaterial=marca.sharedMaterial;linea.useWorldSpace=true;linea.positionCount=5;linea.widthMultiplier=.055f;linea.sortingOrder=27;
        linea.startColor=linea.endColor=new Color(1,.2f,.25f,.9f);
        linea.SetPositions(new[]{new Vector3(a,suelo+.42f),new Vector3(b,suelo+.42f),new Vector3(b+d,suelo+.66f),new Vector3(b,suelo+.42f),new Vector3(b+d,suelo+.18f)});
    }
    internal void RetirarAvisoLluvia3(SpriteRenderer aviso)
    {
        marcasLluvia3.Remove(aviso);RetirarAvisoRobot3(aviso);
    }
    internal void HumoLluvia3(Vector2 punto)=>FxLluvia3("Humo",punto,.55f,18f);
    private void FxLluvia3(string recurso,Vector2 punto,float ancho,float fps)
    {
        var cuadros=DibujosFase3(recurso);var r=Visual3("Lluvia - "+recurso,punto,cuadros[0],ancho,25);
        r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,cuadros,fps,false);
        efectosLluvia3.Add(r);Destroy(r.gameObject,cuadros.Length/fps);
    }
    internal void ImpactoLluvia3(Vector2 punto)
    {
        if(!Fase3Activa||terminando||!ParteViva3(0)||SesionJuego.EnReaparicion)return;
        ImpactosLluvia3++;
        FxLluvia3("Explosion",punto,anchoExplosionLluvia3,12f);FxLluvia3("ExplosionHumo",punto,anchoExplosionLluvia3*1.1f,12f);
        StartCoroutine(DanioImpactoLluvia3(punto));
        if(Time.time>=siguienteImpulsoLluvia3){impulso?.GenerateImpulse(impulsoLluvia3);siguienteImpulsoLluvia3=Time.time+.15f;}
    }
    private IEnumerator DanioImpactoLluvia3(Vector2 punto)
    {
        yield return new WaitForSeconds(.28f);
        if(ParteViva3(0)&&!terminando&&!SesionJuego.EnReaparicion)DanioCirculo3(punto,Mathf.Min(radioExplosionLluvia3,anchoExplosionLluvia3*.45f));
    }
    private void LimpiarLluvia3()
    {
        foreach(var misil in proyectilesLluvia3)if(misil!=null)misil.CancelarLluvia();
        proyectilesLluvia3.Clear();
        foreach(var r in marcasLluvia3.ToArray())if(r!=null)RetirarAvisoRobot3(r);marcasLluvia3.Clear();
        foreach(var r in efectosLluvia3)if(r!=null){r.gameObject.SetActive(false);Destroy(r.gameObject);}efectosLluvia3.Clear();
        LluviaEnCurso3=false;
    }
}
