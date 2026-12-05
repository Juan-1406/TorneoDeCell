using UnityEngine;

[DisallowMultipleComponent]
public sealed class VisualFlashDiddy : MonoBehaviour
{
    private TrailRenderer estela;
    private Material material;
    private SpriteRenderer imagen;
    private Bullet bala;
    private Rigidbody2D cuerpo;
    private ContactFilter2D suelo;
    private readonly RaycastHit2D[] contactos = new RaycastHit2D[4];
    private Sprite[] cuadros;
    private float nacimiento;
    public void AnimarFlotador(Sprite[] sprites)
    {
        cuadros = sprites;
        nacimiento = Time.time;
        imagen.sharedMaterial = material; // El flotador conserva los colores de su dibujo.
    }
    private void Awake()
    {
        bala = GetComponent<Bullet>();
        bala.Finalizo += Despedir;
        cuerpo = GetComponent<Rigidbody2D>();
        imagen = GetComponent<SpriteRenderer>();
        material = new Material(Shader.Find("Sprites/Default"));
        estela = gameObject.AddComponent<TrailRenderer>();
        estela.sharedMaterial = material;
        estela.time = .13f;
        estela.startWidth = .13f;
        estela.endWidth = 0;
        estela.minVertexDistance = .08f;
        estela.sortingOrder = imagen.sortingOrder-1;
        suelo.SetLayerMask(LayerMask.GetMask("Ground"));
        suelo.useTriggers = false;
    }
    private void Update()
    {
        bool devuelto = gameObject.layer == LayerMask.NameToLayer("PlayerBullet");
        Color color = devuelto ? new Color(.3f,1f,1f) : bala.EsReflejable ? new Color(1f,.35f,.7f) : new Color(1f,.65f,.12f);
        if (cuadros != null && cuadros.Length > 0)
        {
            imagen.sprite = cuadros[Mathf.FloorToInt((Time.time-nacimiento)*12f)%cuadros.Length];
            imagen.color = bala.EsReflejable ? Color.white : color;
            transform.rotation = Quaternion.identity;
            if (devuelto) cuerpo.gravityScale = 0f;
        }
        else
        {
            imagen.color = color;
            transform.rotation = Quaternion.Euler(0,0,Time.time*240f);
        }
        estela.startColor = color * new Color(1,1,1,.55f);
        estela.endColor = Color.clear;
    }
    private void FixedUpdate()
    {
        Vector2 paso = cuerpo.linearVelocity * Time.fixedDeltaTime;
        float radio = GetComponent<CircleCollider2D>().radius*Mathf.Abs(transform.lossyScale.x);
        int cantidad = Physics2D.CircleCast(cuerpo.position,radio,paso.normalized,suelo,contactos,paso.magnitude);
        if (cantidad > 0) bala.Terminar(true);
    }
    private void Despedir(bool impacto)
    {
        if (imagen == null) return;
        DestelloDiddy.Emitir(transform.position,imagen.color,impacto ? 8 : 4);
    }
    private void OnDestroy()
    {
        if (bala != null) bala.Finalizo -= Despedir;
        if(material != null) Destroy(material);
    }
}
