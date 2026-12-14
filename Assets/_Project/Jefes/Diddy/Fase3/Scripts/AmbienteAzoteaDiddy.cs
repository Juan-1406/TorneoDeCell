using UnityEngine;

// A handful of persistent decorative sprites; no colliders, bullets or combat callbacks.
public sealed class AmbienteAzoteaDiddy : MonoBehaviour
{
    private Transform helicoptero;
    private float reloj,suelo;
    private DiddyGonzalez jefe;
    private AmbientacionEscenario ambiente;
    public void Configurar(DiddyGonzalez jefe,SpriteRenderer fondo,float suelo)
    {
        this.suelo=suelo;this.jefe=jefe;
        ambiente=gameObject.AddComponent<AmbientacionEscenario>();
        ambiente.ConfigurarFondo(fondo,new[]{
            new AmbientacionEscenario.Zona("Neon roto original",AmbientacionEscenario.Efecto.Neon,44,70,490,200,.65f,.45f),
            new AmbientacionEscenario.Zona("Nubes nocturnas",AmbientacionEscenario.Efecto.Nube,760,25,790,320,.5f,.4f),
            new AmbientacionEscenario.Zona("Ventanas de la ciudad",AmbientacionEscenario.Efecto.Bombillas,478,594,1110,140,.45f,.5f),
            new AmbientacionEscenario.Zona("Reflejos de azotea",AmbientacionEscenario.Efecto.Reflejo,480,749,1110,85,.4f,.6f)
        });
        Crear(jefe,"Baliza",new Vector2(11f,suelo+1.8f),.8f,-72,new Color(1,1,1,.85f),7f);
        Crear(jefe,"Cenizas",new Vector2(5f,suelo+6f),8f,-73,new Color(.6f,.55f,.7f,.23f),5f);
        Crear(jefe,"Chispas",new Vector2(-11f,suelo+3f),.65f,-71,new Color(.7f,.6f,.8f,.4f),6f);
        helicoptero=Crear(jefe,"Helicoptero",new Vector2(18f,suelo+9f),2.2f,-75,new Color(.7f,.65f,.8f,.7f),12f).transform;
    }
    private SpriteRenderer Crear(DiddyGonzalez jefe,string recurso,Vector2 punto,float ancho,int orden,Color color,float fps)
    {
        var r=new GameObject("Decoracion "+recurso).AddComponent<SpriteRenderer>();r.sprite=jefe.DibujosFase3(recurso)[0];
        r.transform.SetParent(transform,false);r.transform.position=punto;r.transform.localScale=Vector3.one*(ancho/r.sprite.bounds.size.x);
        r.sortingOrder=orden;r.color=color;
        r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,jefe.DibujosFase3(recurso),fps);
        return r;
    }
    private void Update()
    {
        if(SesionJuego.EnPausa||helicoptero==null)return;
        reloj+=Time.deltaTime;
        if(jefe!=null&&jefe.isActiveAndEnabled&&ambiente!=null)
        {
            if(jefe.EtapaRobot3==3||jefe.JackpotEnCurso3)ambiente.Reaccionar(AmbientacionEscenario.ReaccionAmbiental.Fallo,.4f);
            if(jefe.EstadoRobot3=="Carga")ambiente.Reaccionar(AmbientacionEscenario.ReaccionAmbiental.Carga,.2f);
            if(jefe.EstadoRobot3=="Rayo")ambiente.Reaccionar(AmbientacionEscenario.ReaccionAmbiental.Disparo,.2f);
        }
        float ciclo=reloj%38f;
        helicoptero.position=new Vector3(ciclo<17f?18f-ciclo*2.1f:18f,suelo+9f+Mathf.Sin(reloj*.5f)*.12f,0);
    }
}
