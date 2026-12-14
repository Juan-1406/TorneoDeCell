using UnityEngine;

[DisallowMultipleComponent]
public sealed class DadoRobotDiddy : MonoBehaviour
{
    private DiddyGonzalez jefe;
    private Rigidbody2D rb;
    private Vector2 velocidad;
    private float inicio, finAviso;
    private int rebotes;
    private SpriteRenderer aviso;
    private readonly RaycastHit2D[] contactos=new RaycastHit2D[8];
    private ContactFilter2D terreno;
    public void Configurar(DiddyGonzalez jefe,Vector2 velocidad)
    {
        this.jefe=jefe;this.velocidad=velocidad;inicio=Time.time;
        rb=GetComponent<Rigidbody2D>();terreno.SetLayerMask(LayerMask.GetMask("Ground"));terreno.useTriggers=false;
    }
    private void FixedUpdate()
    {
        if(jefe==null||SesionJuego.EnPausa||Time.timeScale==0) return;
        if(finAviso>0)
        {
            if(Time.time>=finAviso) { jefe.ExplotarDado3(transform.position); Destroy(gameObject); }
            return;
        }
        velocidad+=Vector2.down*(10f*Time.fixedDeltaTime);
        Vector2 paso=velocidad*Time.fixedDeltaTime;
        int n=velocidad.y<0?Physics2D.CircleCast(rb.position,.38f,paso.normalized,terreno,contactos,paso.magnitude+.02f):0;
        if(n>0)
        {
            rb.position=contactos[0].centroid+Vector2.up*.02f;
            velocidad=new Vector2(velocidad.x*.75f,Mathf.Abs(velocidad.y)*.48f);rebotes++;
        }
        else rb.MovePosition(rb.position+paso);
        if(rebotes>=2||Time.time-inicio>3.2f)
        {
            finAviso=Time.time+jefe.AvisoExplosion3;
            aviso=jefe.AdvertirDado3(transform.position);velocidad=Vector2.zero;
        }
        if(Mathf.Abs(rb.position.x)>14f||rb.position.y < -12f) Destroy(gameObject);
    }
    private void OnDestroy()
    {
        if(jefe!=null)jefe.RetirarAdvertenciaDado3(aviso);
        else if(aviso!=null)Destroy(aviso.gameObject);
    }
}
