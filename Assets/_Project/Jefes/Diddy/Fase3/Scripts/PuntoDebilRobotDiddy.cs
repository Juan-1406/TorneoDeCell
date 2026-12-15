using UnityEngine;

// Child Health components receive ordinary player bullets. Root Health is their aggregate HUD.
[DisallowMultipleComponent]
public sealed class PuntoDebilRobotDiddy : MonoBehaviour
{
    private DiddyGonzalez jefe;
    private Health vida;
    private SpriteRenderer marca;
    private Collider2D caja;
    private int indice;
    private float destelloHasta;
    public Health Salud => vida;
    public bool Destruido => vida!=null&&vida.VidaActual==0;
    public void Configurar(DiddyGonzalez jefe,int indice,int cantidad,SpriteRenderer marca)
    {
        this.jefe=jefe; this.indice=indice; this.marca=marca;
        vida=GetComponent<Health>(); caja=GetComponent<Collider2D>(); vida.IniciarEtapa(cantidad);
        vida.Invulnerable=true;
        vida.DanioAplicado+=AlDanio; vida.OnMuerte+=AlMorir;
    }
    private void AlDanio(int cantidad) { destelloHasta=Time.time+.13f; jefe.SumarDanioRobot3(cantidad); }
    private void AlMorir()
    {
        caja.enabled=false; marca.enabled=false;
        var bucle=marca.GetComponent<AnimadorSpriteDiddy>();if(bucle!=null)bucle.enabled=false;
        jefe.ComponenteDestruido3(indice,transform.position);
    }
    private void Update()
    {
        if(vida==null||Destruido||marca==null) return;
        marca.color=Time.time<destelloHasta?Color.white:vida.Invulnerable?new Color(.3f,.5f,.8f,.2f):new Color(1,.76f,.3f,.35f+.12f*Mathf.Sin(Time.time*2f+indice));
    }
    private void OnTriggerEnter2D(Collider2D otro)
    {
        // The protected cabin still absorbs a shot, rather than letting it damage a part behind it.
        if(vida!=null&&vida.EsInvulnerable&&otro.gameObject.layer==LayerMask.NameToLayer("PlayerBullet")&&otro.TryGetComponent(out Bullet bala))
        {
            if (indice == 3 && jefe != null) jefe.RebotarCabina3(this);
            bala.Terminar(true);
        }
    }
    private void OnDestroy() { if(vida!=null) { vida.DanioAplicado-=AlDanio; vida.OnMuerte-=AlMorir; } }
}
