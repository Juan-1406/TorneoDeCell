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
    internal void CancelarLanzador(DiddyGonzalez propietario)
    {
        if(jefe==propietario&&misil&&bala!=null)bala.Terminar(false);
    }
    private void FixedUpdate()
    {
        if(bala==null||rb==null||SesionJuego.EnPausa) return;
        if(Mathf.Abs(rb.position.x)>17f||rb.position.y < -12f||rb.position.y>18f){bala.Terminar(false);return;}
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
        if(impacto&&misil&&jefe!=null) jefe.ExplosionMisil3(transform.position);
    }
    private void OnDestroy()
    {
        if(bala!=null) bala.Finalizo-=Finalizar;
        if(salud!=null) salud.OnMuerte-=DestruirMisil;
    }
}
