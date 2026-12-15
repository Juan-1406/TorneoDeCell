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
    private Sprite[] impactoAdjunto;
    private bool adjunto;
    private bool conservarColorAdjunto;
    private Material materialContorno;
    private bool conContorno;
    private Sprite cuadroContorno;
    public void AnimarAdjunto(Sprite[] dibujos, Sprite[] impacto, float ancho, bool contorno = false, bool conservarColor = false)
    {
        if (dibujos == null || dibujos.Length == 0) return;
        float radio = colision.radius*Mathf.Abs(transform.lossyScale.x);
        transform.localScale = Vector3.one*(ancho/dibujos[0].bounds.size.x);
        colision.radius = radio/Mathf.Abs(transform.lossyScale.x);
        cuadros = dibujos;
        impactoAdjunto = impacto;
        adjunto = true;
        conservarColorAdjunto = conservarColor;
        nacimiento = Time.time;
        imagen.sprite = dibujos[0];
        conContorno = contorno;
        if (contorno && materialContorno == null)
            materialContorno = new Material(Resources.Load<Shader>("ContornoEstrellaDiddy"));
        imagen.sharedMaterial = contorno ? materialContorno : material;
        ActualizarContorno();
    }

    private void ActualizarContorno()
    {
        if (!conContorno || imagen.sprite == cuadroContorno) return;
        cuadroContorno = imagen.sprite;
        Rect rect = cuadroContorno.textureRect;
        var textura = cuadroContorno.texture;
        materialContorno.SetVector("_RectSprite", new Vector4((rect.xMin + .5f) / textura.width,
            (rect.yMin + .5f) / textura.height, (rect.xMax - .5f) / textura.width, (rect.yMax - .5f) / textura.height));
    }
    private float nacimiento;
    private Sprite objeto, rotura;
    private Sprite[] secuencia;
    private int cuadrosVuelo, capaJugador;
    private CircleCollider2D colision;
    private float fpsSecuencia;
    public void Secuencia(Sprite[] dibujos, float fps)
    {
        if (dibujos == null || dibujos.Length == 0) return;
        fpsSecuencia = Mathf.Max(1f,fps);
        nacimiento = Time.time;
        cuadrosVuelo = Mathf.Max(1,dibujos.Length/2);
        secuencia = dibujos;
        float escalaAnterior = Mathf.Abs(transform.localScale.x);
        float escalaNueva = escalaAnterior * imagen.sprite.bounds.size.x / dibujos[0].bounds.size.x;
        transform.localScale = Vector3.one * escalaNueva;
        colision.radius *= escalaAnterior / escalaNueva;
        objeto = imagen.sprite = dibujos[0];
        if (marcaParry != null)
        {
            marcaParry.transform.localPosition = Vector3.up*objeto.bounds.extents.y;
            marcaParry.transform.localScale = Vector3.one*(.14f/Mathf.Abs(transform.lossyScale.x));
        }
    }
    private SpriteRenderer marcaParry;
    public void Vestir(Sprite dibujo, Sprite impacto)
    {
        objeto = imagen.sprite = dibujo;
        rotura = impacto;
        if (bala.EsReflejable)
        {
            marcaParry = new GameObject("Marca de parry").AddComponent<SpriteRenderer>();
            marcaParry.transform.SetParent(transform,false);
            marcaParry.transform.localPosition = new Vector3(0,dibujo.bounds.extents.y,0);
            marcaParry.transform.localRotation = Quaternion.Euler(0,0,45f);
            marcaParry.transform.localScale = Vector3.one*(.14f / transform.lossyScale.x);
            marcaParry.sprite = FeedbackCombate.Punto;
            marcaParry.color = new Color(1f,.40f,.75f);
            marcaParry.sortingOrder = imagen.sortingOrder+1;
        }
        imagen.sharedMaterial = material;
        transform.rotation = Quaternion.identity;
    }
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
        colision = GetComponent<CircleCollider2D>();
        capaJugador = LayerMask.NameToLayer("PlayerBullet");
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
        if (secuencia != null)
            imagen.sprite = secuencia[Mathf.FloorToInt((Time.time-nacimiento)*fpsSecuencia)%cuadrosVuelo];
        bool devuelto = gameObject.layer == capaJugador;
        bool indicarParry = bala.EsReflejable && !conservarColorAdjunto;
        Color color = devuelto ? new Color(.3f,1f,1f) : indicarParry ? new Color(1f,.35f,.7f) : new Color(1f,.65f,.12f);
        if (cuadros != null && cuadros.Length > 0)
        {
            imagen.sprite = cuadros[Mathf.FloorToInt((Time.time-nacimiento)*12f)%cuadros.Length];
            imagen.color = adjunto ? (devuelto ? Color.cyan : indicarParry ? new Color(1f,.65f,.85f) : Color.white) : bala.EsReflejable ? Color.white : color;
            transform.rotation = Quaternion.identity;
            if (devuelto) cuerpo.gravityScale = 0f;
        }
        else if (objeto != null)
        {
            if (marcaParry != null) marcaParry.enabled = !devuelto;
            imagen.color = devuelto ? Color.cyan : bala.EsReflejable ? new Color(1f,.62f,.83f) : Color.white;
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
        ActualizarContorno();
    }
    private void FixedUpdate()
    {
        Vector2 paso = cuerpo.linearVelocity * Time.fixedDeltaTime;
        float radio = colision.radius*Mathf.Abs(transform.lossyScale.x);
        int cantidad = Physics2D.CircleCast(cuerpo.position,radio,paso.normalized,suelo,contactos,paso.magnitude);
        for (int i = 0; i < cantidad; i++)
        {
            if (contactos[i].collider == null || contactos[i].collider.usedByEffector) continue;
            cuerpo.position = contactos[i].centroid;
            transform.position = cuerpo.position;
            bala.Terminar(true);
            return;
        }
    }
    private void Despedir(bool impacto)
    {
        if (imagen == null) return;
        if (impacto && impactoAdjunto != null) ImpactoSpriteDiddy.Crear(transform.position,impactoAdjunto,imagen.sortingOrder,12f);
        if (impacto && secuencia != null && secuencia.Length > cuadrosVuelo)
            ImpactoSpriteDiddy.Crear(transform.position,secuencia,imagen.sortingOrder,fpsSecuencia,cuadrosVuelo);
        if (impacto && secuencia == null && rotura != null)
        {
            var mancha = new GameObject("Huevo roto").AddComponent<SpriteRenderer>();
            mancha.sprite = rotura;
            mancha.transform.position = transform.position;
            mancha.transform.localScale = Vector3.one * (.85f/rotura.bounds.size.x);
            mancha.sortingOrder = imagen.sortingOrder;
            Destroy(mancha.gameObject,.24f);
        }
        DestelloDiddy.Emitir(transform.position,imagen.color,impacto ? 8 : 4);
    }
    private void OnDestroy()
    {
        if (bala != null) bala.Finalizo -= Despedir;
        if(material != null) Destroy(material);
        if(materialContorno != null) Destroy(materialContorno);
    }
}
