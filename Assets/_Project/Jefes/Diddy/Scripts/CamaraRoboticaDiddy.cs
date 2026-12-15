using System.Collections;
using UnityEngine;

// A support enemy uses the same Health and Bullet pipeline as the other enemies.
[DisallowMultipleComponent]
public sealed class CamaraRoboticaDiddy : MonoBehaviour
{
    private DiddyGonzalez jefe;
    private Health vida, jugador;
    private SpriteRenderer imagen;
    private Vector2 destino;
    private float inicio, reaccionHasta;
    private int indice;
    private bool destruida;
    private bool fase3;
    private bool coordinada,anunciando,retirando;
    private float rapidezVigilancia,anguloVigilancia,disparoHasta,retiradaDesde;
    private SpriteRenderer luzVigilancia,propulsionVigilancia;
    public bool DisponibleVigilancia3=>coordinada&&!destruida&&!retirando&&vida!=null&&vida.VidaActual>0&&isActiveAndEnabled;
    internal bool EnPosicionVigilancia3=>Vector2.Distance(transform.position,destino)<.25f;
    internal Vector2 LenteVigilancia3=>(Vector2)transform.position+RumboVigilancia3*.55f;
    private Vector2 RumboVigilancia3=>new Vector2(Mathf.Cos(anguloVigilancia*Mathf.Deg2Rad),Mathf.Sin(anguloVigilancia*Mathf.Deg2Rad));
    internal void IniciarVigilancia3(DiddyGonzalez jefe,Health salud,Health objetivo,Vector2 posicion,int numero,float rapidez)
    {
        coordinada=true;rapidezVigilancia=rapidez;
        IniciarFase3(jefe,salud,objetivo,posicion,numero);
        luzVigilancia=CrearDetalleVigilancia3("Luz de vigilancia","Carga",.45f);
        propulsionVigilancia=CrearDetalleVigilancia3("Propulsion de camara","Propulsion",.25f);
    }
    private SpriteRenderer CrearDetalleVigilancia3(string nombre,string recurso,float ancho)
    {
        var r=new GameObject(nombre).AddComponent<SpriteRenderer>();r.transform.SetParent(transform,false);
        var cuadros=Cuadros(recurso);r.sprite=cuadros[0];r.sortingOrder=17;
        r.transform.localScale=Vector3.one*(ancho/r.sprite.bounds.size.x);
        r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,cuadros,12);return r;
    }
    internal void MoverVigilancia3(Vector2 punto)=>destino=punto;
    internal void ApuntarVigilancia3(Vector2 rumbo,bool aviso)
    {if(rumbo.sqrMagnitude>.001f)anguloVigilancia=Mathf.Atan2(rumbo.y,rumbo.x)*Mathf.Rad2Deg;anunciando=aviso;}
    internal void DisparoVigilancia3(){anunciando=false;disparoHasta=Time.time+.18f;}
    internal void RetirarVigilancia3()
    {
        if(!DisponibleVigilancia3)return;retirando=true;retiradaDesde=Time.time;anunciando=false;
        destino=(Vector2)transform.position+Vector2.up*.7f;GetComponent<Collider2D>().enabled=false;
    }
    private Sprite[] Cuadros(string hoja)=>fase3?jefe.DibujosFase3(hoja):jefe.DibujosFase2(hoja);
    public void IniciarFase3(DiddyGonzalez jefe,Health vida,Health jugador,Vector2 destino,int indice)
    {
        fase3=true;Iniciar(jefe,vida,jugador,destino,indice);
    }
    public void Iniciar(DiddyGonzalez jefe,Health vida,Health jugador,Vector2 destino,int indice)
    {
        this.jefe=jefe; this.vida=vida; this.jugador=jugador; this.destino=destino; this.indice=indice;
        inicio=Time.time;
        imagen=gameObject.AddComponent<SpriteRenderer>(); imagen.sortingOrder=16;
        imagen.sprite=Cuadros("DronIdle")[0];
        // Size the drawing, leaving the root and its independent damage collider in world units.
        var visual=new GameObject("Dibujo").AddComponent<SpriteRenderer>();
        visual.transform.SetParent(transform,false); visual.sortingOrder=16;
        visual.sprite=imagen.sprite;
        if(coordinada)imagen.enabled=false;
        Destroy(imagen); imagen=visual;
        imagen.transform.localScale=Vector3.one*(1.9f/imagen.sprite.bounds.size.x);
        vida.OnMuerte+=Morir; vida.OnDanioRecibido+=Reaccion;
        if(!coordinada)StartCoroutine(Rutina());
    }
    private void Reaccion()
    {
        reaccionHasta=Time.time+.12f;
        if(coordinada&&jefe!=null)jefe.EfectoVigilancia3("Residuos",transform.position,.55f);
    }
    private void Update()
    {
        if(coordinada){ActualizarVigilancia3();return;}
        if(imagen!=null) imagen.color=Time.time<reaccionHasta?new Color(1f,.5f,.5f):Color.white;
        if(destruida || jefe==null) return;
        if(fase3&&jefe.JugadorFase3Actual!=null)jugador=jefe.JugadorFase3Actual;
        else if (!fase3 && jefe.JugadorFase2Actual != null) jugador = jefe.JugadorFase2Actual;
        Vector2 blanco=destino+new Vector2(Mathf.Sin((Time.time-inicio)*.7f+indice)*1.4f,Mathf.Sin((Time.time-inicio)*2f)*.3f);
        transform.position=Vector2.MoveTowards(transform.position,blanco,Time.deltaTime*2.7f);
        imagen.flipX=jugador.transform.position.x<transform.position.x;
    }
    private void ActualizarVigilancia3()
    {
        if(destruida||jefe==null||SesionJuego.EnPausa||Time.timeScale==0)return;
        transform.position=Vector2.MoveTowards(transform.position,destino,rapidezVigilancia*Time.deltaTime);
        transform.rotation=Quaternion.Euler(0,0,anguloVigilancia);
        imagen.flipX=false;imagen.transform.localRotation=Quaternion.identity;
        var cuadros=Cuadros(anunciando||Time.time<disparoHasta?"DronDisparo":"DronIdle");
        imagen.sprite=cuadros[Mathf.FloorToInt((Time.time-inicio)*12)%cuadros.Length];
        float alpha=retirando?Mathf.Clamp01(1-(Time.time-retiradaDesde)/.8f):1f;
        imagen.color=Time.time<reaccionHasta?new Color(1,.55f,.55f,alpha):new Color(1,1,1,alpha);
        luzVigilancia.transform.position=LenteVigilancia3;
        luzVigilancia.color=new Color(1,.2f,.65f,anunciando?(.5f+.25f*Mathf.Sin(Time.time*16))*alpha:Time.time<disparoHasta?alpha:0);
        propulsionVigilancia.transform.localPosition=Vector2.left*.75f;
        propulsionVigilancia.transform.localRotation=Quaternion.Euler(0,0,-90);
        propulsionVigilancia.color=new Color(1,1,1,alpha*.6f);
    }
    private IEnumerator Animar(string hoja,float duracion,bool bucle)
    {
        var cuadros=Cuadros(hoja);
        for(float t=0;t<duracion;t+=Time.deltaTime)
        { imagen.sprite=cuadros[bucle?Mathf.FloorToInt(t*10)%cuadros.Length:Mathf.Min(cuadros.Length-1,Mathf.FloorToInt(t/duracion*cuadros.Length))]; yield return null; }
    }
    private IEnumerator Rutina()
    {
        yield return Animar("DronIdle",1.7f+indice*.5f,true);
        while(!destruida && jefe!=null && jefe.isActiveAndEnabled)
        {
            yield return Animar("DronDisparo",.65f,false);
            if(jugador != null && jugador.VidaActual>0 && (fase3 || !jefe.DronesEnEspera2))
            {
                Vector2 blanco=jugador.GetComponent<Collider2D>().bounds.center;
                if(fase3)jefe.DispararDron3(transform.position,blanco);else jefe.DispararDron2(transform.position,blanco);
            }
            yield return Animar("DronIdle",2.8f,true);
        }
    }
    private void Morir()
    {
        if(destruida) return;
        if (!fase3 && jefe != null) jefe.CamaraDestruida2(transform.position);
        destruida=true; GetComponent<Collider2D>().enabled=false; StopAllCoroutines(); StartCoroutine(Destruir());
        if(coordinada&&jefe!=null)
        {
            luzVigilancia.enabled=false;propulsionVigilancia.enabled=false;
            jefe.DronVigilanciaDestruido3(this,transform.position);
        }
    }
    private IEnumerator Destruir()
    {
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.DronDestruido, .45f);
        if(!coordinada)DestelloDiddy.Emitir(transform.position,new Color(1,.6f,.2f),8);
        yield return Animar("DronDestruccion",.8f,false); Destroy(gameObject);
    }
    private void OnDestroy() { if(vida!=null) { vida.OnMuerte-=Morir; vida.OnDanioRecibido-=Reaccion; } }
}
