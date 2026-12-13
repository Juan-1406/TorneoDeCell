using UnityEngine;

public sealed class OlaPiscinaDiddy : MonoBehaviour
{
    private DiddyGonzalez propietario;
    private Health jugador;
    private SpriteRenderer imagen;
    private Sprite[] cuadros;
    private Vector2 posicion;
    private float velocidad, alto, edad;
    private int danio;
    private bool resuelta;
    private ContactFilter2D filtro;
    private readonly RaycastHit2D[] contactos = new RaycastHit2D[4];
    public Bounds ZonaDanio => new Bounds(posicion + Vector2.up * (alto*.34f),new Vector3(1.7f,alto*.68f,1f));
    public void Iniciar(DiddyGonzalez jefe, Health objetivo, Sprite[] dibujos, Vector2 inicio, float rapidez, float altura, int impacto)
    {
        propietario=jefe; jugador=objetivo; cuadros=dibujos; posicion=inicio; velocidad=rapidez; alto=altura; danio=impacto;
        imagen=gameObject.AddComponent<SpriteRenderer>();
        imagen.sortingOrder=23;
        imagen.sprite=cuadros[0];
        float altoDibujo = imagen.sprite.bounds.size.y;
        if (cuadros[0].name.StartsWith("OlaFX_"))
            foreach (var cuadro in cuadros) altoDibujo = Mathf.Max(altoDibujo,cuadro.bounds.size.y);
        transform.localScale=Vector3.one*(alto/altoDibujo);
        // New sheets travel right natively; retain the orientation of the old sheet.
        imagen.flipX=cuadros[0].name.StartsWith("OlaFX_") ? velocidad<0 : velocidad>0;
        transform.position=posicion;
        filtro.SetLayerMask(1<<jugador.gameObject.layer);
        filtro.useTriggers=true;
    }
    private void FixedUpdate()
    {
        if(resuelta || propietario==null || !propietario.isActiveAndEnabled) { Destroy(gameObject); return; }
        float paso=velocidad*Time.fixedDeltaTime;
        Bounds zona=ZonaDanio;
        int cantidad=Physics2D.BoxCast(zona.center,zona.size,0,new Vector2(Mathf.Sign(paso),0),filtro,contactos,Mathf.Abs(paso));
        for(int i=0;i<cantidad;i++)
        {
            if(contactos[i].collider.GetComponent<Health>()!=jugador)continue;
            jugador.RecibirDanio(danio);
            resuelta=true;
            propietario.SalpicarFase1(contactos[i].point);
            DestelloDiddy.Emitir(contactos[i].point,new Color(.15f,.8f,1f),8);
            Destroy(gameObject);
            return;
        }
        posicion.x+=paso;
        transform.position=posicion;
        if(Mathf.Abs(posicion.x)>14f)Destroy(gameObject);
    }
    private void Update()
    {
        if(imagen==null)return;
        edad+=Time.deltaTime;
        imagen.sprite=cuadros[Mathf.FloorToInt(edad*12f)%cuadros.Length];
    }
}
