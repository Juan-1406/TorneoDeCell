using UnityEngine;

// Extends the existing Bullet for limited homing/wave paths and destructible missiles.
[DisallowMultipleComponent]
public sealed class ProyectilRobotDiddy : MonoBehaviour
{
    private DiddyGonzalez jefe;
    private Bullet bala;
    private Rigidbody2D rb;
    private Health salud;
    private bool misil, teledirigido, ondulado, orientar;
    private float rapidez, inicio, orientacion, angulo, giro;
    private Vector2 baseRumbo;
    private int capaJugador;
    private bool lluvia,subeLluvia;
    private Collider2D sueloLluvia;
    private SpriteRenderer avisoLluvia;
    private float techoLluvia,siguienteHumo,distanciaColaLluvia;
    private bool fichaPatron,fichaArmada;
    private Vector2 origenFicha,canalFicha;
    private float inicioFicha,despliegueFicha,minXFicha,maxXFicha,minYFicha,maxYFicha;
    public void Configurar(DiddyGonzalez jefe,Bullet bala,Vector2 rumbo,float rapidez,bool misil,bool seguir,bool onda,float orientacion,float giro,bool orientarAlVuelo)
    {
        this.jefe=jefe;this.bala=bala;this.misil=misil;teledirigido=seguir;ondulado=onda;this.rapidez=rapidez;this.orientacion=orientacion;this.giro=giro;
        orientar=orientarAlVuelo;
        rb=GetComponent<Rigidbody2D>(); inicio=Time.time; baseRumbo=rumbo.normalized;
        capaJugador=LayerMask.NameToLayer("PlayerBullet");
        angulo=Mathf.Atan2(rumbo.y,rumbo.x)*Mathf.Rad2Deg; bala.Finalizo+=Finalizar;
        if(seguir)
        {
            var blanco=new GameObject("Blindaje del misil"); blanco.layer=LayerMask.NameToLayer("Enemy"); blanco.transform.SetParent(transform,false);
            salud=blanco.AddComponent<Health>(); salud.IniciarEtapa(25);
            var col=blanco.AddComponent<CapsuleCollider2D>();col.isTrigger=true;
            col.size=GetComponent<SpriteRenderer>().sprite.bounds.size*.72f;
            col.direction=Mathf.Abs(orientacion)>45?CapsuleDirection2D.Vertical:CapsuleDirection2D.Horizontal;
            salud.OnMuerte+=DestruirMisil;
        }
    }
    private void DestruirMisil()=>bala.Terminar(true);
    internal void ConfigurarFichaPatron(Vector2 canal,float despliegue,float minX,float maxX,float minY,float maxY)
    {
        fichaPatron=true;canalFicha=canal;origenFicha=rb.position;inicioFicha=Time.time;despliegueFicha=Mathf.Max(0,despliegue);
        minXFicha=minX;maxXFicha=maxX;minYFicha=minY;maxYFicha=maxY;
        rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        rb.interpolation=RigidbodyInterpolation2D.Interpolate;
        fichaArmada=despliegueFicha==0;
        if(!fichaArmada){rb.linearVelocity=Vector2.zero;GetComponent<CircleCollider2D>().enabled=false;}
        else IgnorarPlataformasFicha();
    }
    private void IgnorarPlataformasFicha()
    {
        var caja=GetComponent<CircleCollider2D>();
        foreach(var plataforma in FindObjectsByType<PlataformaRobotDiddy>(FindObjectsSortMode.None))
            if(plataforma.gameObject.scene==gameObject.scene)Physics2D.IgnoreCollision(caja,plataforma.GetComponent<Collider2D>(),true);
    }
    internal void ConfigurarLluvia(bool sube,Collider2D suelo,SpriteRenderer aviso,float techo)
    {
        lluvia=true;subeLluvia=sube;sueloLluvia=suelo;avisoLluvia=aviso;techoLluvia=techo;
        rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        // Keep the body stable: the source crops were centered with different
        // flame lengths. The separate propulsion still plays its full sequence.
        var animacion=GetComponent<AnimadorSpriteDiddy>();if(animacion!=null)animacion.enabled=false;
        var imagen=GetComponent<SpriteRenderer>();var prop=transform.Find("Propulsion del misil");
        float cola=imagen.sprite.bounds.extents.y*(sube?.72f:.95f);
        distanciaColaLluvia=cola*Mathf.Abs(transform.lossyScale.y)+.35f;
        if(prop!=null)
        {
            var llama=prop.GetComponent<SpriteRenderer>();
            float semillama=llama.sprite.bounds.extents.y*Mathf.Abs(prop.localScale.y);
            prop.localPosition=new Vector3(0,(sube?-1:1)*(cola+semillama*.85f),0);
        }
    }
    internal void CancelarLluvia(){if(lluvia&&bala!=null)bala.Terminar(false);}
    internal void CancelarLanzador(DiddyGonzalez propietario)
    {
        if(jefe==propietario&&misil&&bala!=null)bala.Terminar(false);
    }
    private void FixedUpdate()
    {
        if(bala==null||rb==null||SesionJuego.EnPausa) return;
        if(fichaPatron)
        {
            if(!fichaArmada)
            {
                float t=Mathf.Clamp01((Time.time-inicioFicha)/Mathf.Max(.01f,despliegueFicha));
                rb.MovePosition(Vector2.Lerp(origenFicha,canalFicha,t));
                if(t<1)return;
                rb.position=canalFicha;fichaArmada=true;GetComponent<CircleCollider2D>().enabled=true;
                IgnorarPlataformasFicha();rb.linearVelocity=baseRumbo*rapidez;
            }
            if(rb.position.x<minXFicha||rb.position.x>maxXFicha||rb.position.y<minYFicha||rb.position.y>maxYFicha){bala.Terminar(false);return;}
        }
        if(lluvia)
        {
            if(subeLluvia&&rb.position.y>techoLluvia){bala.Terminar(false);return;}
            if(jefe!=null&&Time.time>=siguienteHumo)
            {
                siguienteHumo=Time.time+.09f;
                jefe.HumoLluvia3(rb.position-rb.linearVelocity.normalized*distanciaColaLluvia);
            }
        }
        bool fuera=lluvia?Mathf.Abs(rb.position.x)>17f||sueloLluvia!=null&&rb.position.y<sueloLluvia.bounds.max.y-3f||!subeLluvia&&rb.position.y>techoLluvia:
            Mathf.Abs(rb.position.x)>17f||rb.position.y < -12f||rb.position.y>18f;
        if(fuera){bala.Terminar(false);return;}
        if(gameObject.layer==capaJugador)return;
        if(teledirigido&&jefe!=null)
        {
            Vector2 rumbo=jefe.ObjetivoFase3-rb.position;
            float deseado=Mathf.Atan2(rumbo.y,rumbo.x)*Mathf.Rad2Deg;
            angulo=Mathf.MoveTowardsAngle(angulo,deseado,giro*Time.fixedDeltaTime);
            rb.linearVelocity=new Vector2(Mathf.Cos(angulo*Mathf.Deg2Rad),Mathf.Sin(angulo*Mathf.Deg2Rad))*rapidez;
        }
        else if(ondulado)
        {
            Vector2 normal=new Vector2(-baseRumbo.y,baseRumbo.x);
            rb.linearVelocity=baseRumbo*rapidez+normal*(Mathf.Cos((Time.time-inicio)*3f)*1.3f);
        }
        if(teledirigido&&Time.time-inicio>5.5f) bala.Terminar(true);
    }
    private void LateUpdate()
    {
        if(!orientar||rb==null||rb.linearVelocity.sqrMagnitude<.01f) return;
        transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(rb.linearVelocity.y,rb.linearVelocity.x)*Mathf.Rad2Deg-orientacion);
    }
    private void Finalizar(bool impacto)
    {
        if(lluvia)
        {
            if(jefe!=null)
            {
                jefe.RetirarAvisoLluvia3(avisoLluvia);avisoLluvia=null;
                if(impacto&&!subeLluvia)
                {
                    Vector2 punto=transform.position;
                    float altura=GetComponent<SpriteRenderer>().bounds.extents.y;
                    if(sueloLluvia!=null&&punto.y-sueloLluvia.bounds.max.y<altura+.3f)punto.y=sueloLluvia.bounds.max.y+.05f;
                    jefe.ImpactoLluvia3(punto);
                }
            }
            return;
        }
        if(impacto&&misil&&jefe!=null) jefe.ExplosionMisil3(transform.position);
    }
    private void OnDestroy()
    {
        if(bala!=null) bala.Finalizo-=Finalizar;
        if(salud!=null) salud.OnMuerte-=DestruirMisil;
    }
}
