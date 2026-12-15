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
        visual.sprite=imagen.sprite; Destroy(imagen); imagen=visual;
        imagen.transform.localScale=Vector3.one*(1.9f/imagen.sprite.bounds.size.x);
        vida.OnMuerte+=Morir; vida.OnDanioRecibido+=Reaccion;
        StartCoroutine(Rutina());
    }
    private void Reaccion()=>reaccionHasta=Time.time+.12f;
    private void Update()
    {
        if(imagen!=null) imagen.color=Time.time<reaccionHasta?new Color(1f,.5f,.5f):Color.white;
        if(destruida || jefe==null) return;
        if(fase3&&jefe.JugadorFase3Actual!=null)jugador=jefe.JugadorFase3Actual;
        else if (!fase3 && jefe.JugadorFase2Actual != null) jugador = jefe.JugadorFase2Actual;
        Vector2 blanco=destino+new Vector2(Mathf.Sin((Time.time-inicio)*.7f+indice)*1.4f,Mathf.Sin((Time.time-inicio)*2f)*.3f);
        transform.position=Vector2.MoveTowards(transform.position,blanco,Time.deltaTime*2.7f);
        imagen.flipX=jugador.transform.position.x<transform.position.x;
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
    }
    private IEnumerator Destruir()
    {
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.DronDestruido, .45f);
        DestelloDiddy.Emitir(transform.position,new Color(1,.6f,.2f),8);
        yield return Animar("DronDestruccion",.8f,false); Destroy(gameObject);
    }
    private void OnDestroy() { if(vida!=null) { vida.OnMuerte-=Morir; vida.OnDanioRecibido-=Reaccion; } }
}
