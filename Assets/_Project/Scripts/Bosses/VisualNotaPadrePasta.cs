using UnityEngine;

// Se añade únicamente a las notas creadas por Padre Pasta.
[RequireComponent(typeof(Bullet), typeof(SpriteRenderer))]
public sealed class VisualNotaPadrePasta : MonoBehaviour
{
    private Bullet nota;
    private SpriteRenderer imagen;
    private TrailRenderer estela;
    private VisualCombatePadrePasta efectos;
    private Rigidbody2D cuerpo;
    private float intervaloFragmentos, siguienteFragmento;
    private int fotogramaImpacto = -1;
    private Color colorBase;
    private Vector2 ultimaPosicion;
    private Vector3 ultimaEscala;
    private Quaternion ultimaRotacion;
    private Sprite ultimoSprite;
    private Color ultimoColor;
    private bool retirada;
    private SpriteRenderer silueta;
    private SpriteRenderer dibujo;
    private RecursosPadrePastaVisuales arte;
    private CircleCollider2D nucleo;
    private float nacimiento;
    private int tipo;
    private bool efectoEmitido;

    internal void Configurar(Material material, float duracion, VisualCombatePadrePasta visual, float frecuencia, Color tono)
    {
        nota = GetComponent<Bullet>();
        imagen = GetComponent<SpriteRenderer>();
        cuerpo = GetComponent<Rigidbody2D>();
        efectos = visual;
        colorBase = tono;
        nacimiento = Time.time;
        tipo = tono.r > tono.b ? 1 : 0;
        arte = RecursosPadrePastaVisuales.Cargar();
        nucleo = GetComponent<CircleCollider2D>();
        silueta = new GameObject("Silueta de contraste de la nota").AddComponent<SpriteRenderer>();
        silueta.transform.SetParent(transform, false);
        silueta.sharedMaterial = material;
        silueta.sortingLayerID = imagen.sortingLayerID;
        silueta.sortingOrder = imagen.sortingOrder - 2;
        silueta.transform.localScale = Vector3.one * 1.16f;
        silueta.color = new Color(.035f, .025f, .1f, .95f);
        if (arte != null)
        {
            dibujo = new GameObject("Nota animada por cuadros").AddComponent<SpriteRenderer>();
            dibujo.transform.SetParent(transform, false);
            dibujo.sharedMaterial = material;
            dibujo.sortingLayerID = imagen.sortingLayerID;
            dibujo.sortingOrder = imagen.sortingOrder;
            imagen.forceRenderingOff = true;
            nota.Finalizo += AlTerminar;
        }
        intervaloFragmentos = frecuencia > 0f ? 1f / frecuencia : float.PositiveInfinity;
        siguienteFragmento = Time.time + intervaloFragmentos;
        estela = gameObject.AddComponent<TrailRenderer>();
        estela.sharedMaterial = material;
        estela.sortingLayerID = imagen.sortingLayerID;
        estela.sortingOrder = imagen.sortingOrder - 1;
        estela.time = Mathf.Clamp(duracion, .03f, .22f);
        estela.minVertexDistance = .08f;
        estela.startWidth = .08f;
        estela.endWidth = 0f;
        estela.numCapVertices = 2;
        LateUpdate();
    }

    private int Categoria => gameObject.layer == LayerMask.NameToLayer("PlayerBullet") ? 0 : nota.EsReflejable ? 2 : tipo;

    private void LateUpdate()
    {
        Color color = nota.EsReflejable ? new Color(1f, .32f, .72f) : imagen.color;
        if (!nota.EsReflejable && imagen.color == Color.white) color = colorBase;
        if (dibujo != null)
        {
            bool devuelta = gameObject.layer == LayerMask.NameToLayer("PlayerBullet");
            int categoria = Categoria;
            var cuadros = arte.Notas(categoria);
            // Ida y vuelta entre los cuatro dibujos de vuelo para evitar el salto del último al primero.
            int paso = Mathf.FloorToInt((Time.time - nacimiento) * 18f) % 6;
            dibujo.sprite = cuadros[paso <= 3 ? paso : 6 - paso];
            float diametro = nucleo.radius * Mathf.Abs(transform.lossyScale.x) * 2f;
            estela.startWidth = Mathf.Min(.15f, diametro * (paso % 2 == 0 ? .36f : .29f));
            float anchoNucleo = categoria == 2 ? .82f : .43f;
            dibujo.transform.localScale = Vector3.one * (diametro / anchoNucleo / Mathf.Abs(transform.lossyScale.x));
            float inclinacion = Mathf.Atan2(cuerpo.linearVelocity.y, Mathf.Abs(cuerpo.linearVelocity.x)) * Mathf.Rad2Deg;
            dibujo.flipX = cuerpo.linearVelocity.x > 0f;
            dibujo.transform.rotation = Quaternion.Euler(0, 0, dibujo.flipX ? inclinacion : -inclinacion);
            dibujo.color = devuelta ? new Color(.65f, 1f, .75f) : Color.white;
        }
        var visible = dibujo != null ? dibujo : imagen;
        silueta.sprite = visible.sprite;
        silueta.flipX = visible.flipX;
        silueta.flipY = visible.flipY;
        silueta.transform.localRotation = dibujo != null ? dibujo.transform.localRotation : Quaternion.identity;
        silueta.transform.localScale = (dibujo != null ? dibujo.transform.localScale : Vector3.one) * 1.09f;
        color.a = .64f;
        estela.startColor = color;
        color.a = 0f;
        estela.endColor = color;
        GuardarVisual();
        if (Time.time >= siguienteFragmento)
        {
            siguienteFragmento = Time.time + intervaloFragmentos;
            color.a = .65f;
            efectos.Fragmento(transform.position, cuerpo.linearVelocity, color);
        }
    }

    private void GuardarVisual()
    {
        var visible = dibujo != null ? dibujo : imagen;
        ultimaPosicion = visible.transform.position;
        ultimaEscala = visible.transform.lossyScale;
        ultimaRotacion = visible.transform.rotation;
        ultimoSprite = visible.sprite;
        ultimoColor = visible.color;
    }

    private void AlTerminar(bool impacto)
    {
        if (efectoEmitido || efectos == null || !efectos.Disponible || dibujo == null) return;
        efectoEmitido = true;
        GuardarVisual();
        var go = new GameObject(impacto ? "Impacto musical por cuadros" : "Disipación musical por cuadros");
        go.transform.SetParent(efectos.transform, false);
        go.transform.SetPositionAndRotation(ultimaPosicion, ultimaRotacion);
        Vector3 padreEscala = efectos.transform.lossyScale;
        go.transform.localScale = new Vector3(ultimaEscala.x / padreEscala.x, ultimaEscala.y / padreEscala.y, ultimaEscala.z / padreEscala.z);
        go.AddComponent<ImpactoNotaPadrePasta>().Configurar(arte.Notas(Categoria), dibujo.sharedMaterial, dibujo.sortingOrder, impacto);
        if (impacto) efectos.Impacto(ultimaPosicion, nota.EsReflejable ? new Color(1f, .32f, .72f) : imagen.color == Color.white ? colorBase : imagen.color);
    }

    private void OnTriggerEnter2D(Collider2D otro)
    {
        if (!isActiveAndEnabled) return;
        bool suelo = otro.gameObject.layer == LayerMask.NameToLayer("Ground");
        bool jugador = gameObject.layer == LayerMask.NameToLayer("EnemyBullet") &&
            otro.gameObject.layer == LayerMask.NameToLayer("Player");
        bool devuelta = gameObject.layer == LayerMask.NameToLayer("PlayerBullet") && otro.GetComponent<Health>() != null &&
            otro.gameObject.layer != LayerMask.NameToLayer("Player");
        if (devuelta) retirada = true;
        if (suelo || jugador) fotogramaImpacto = Time.frameCount;
        GuardarVisual();
    }

    private void OnDestroy()
    {
        if (nota != null) nota.Finalizo -= AlTerminar;
        // Desactivar el árbol del jefe antes de limpiarlo impide efectos al morir o recargar la escena.
        if (efectoEmitido || retirada || efectos == null || !efectos.Disponible) return;
        if (imagen != null) GuardarVisual();
        efectos.Desvanecer(ultimoSprite, ultimaPosicion, ultimaEscala, ultimaRotacion, ultimoColor);
        if (fotogramaImpacto == Time.frameCount)
            efectos.Impacto(ultimaPosicion, ultimoColor == Color.white ? colorBase : ultimoColor);
    }

    private void OnDisable()
    {
        // Destroy deshabilita el componente; SetActive(false) representa una retirada de combate.
        retirada |= !gameObject.activeSelf;
    }
}

// Solo presentación: no tiene Bullet ni Collider y desaparece con el árbol visual del jefe.
public sealed class ImpactoNotaPadrePasta : MonoBehaviour
{
    private Sprite[] cuadros;
    private SpriteRenderer imagen;
    private float inicio;
    private bool impacto;
    internal void Configurar(Sprite[] serie, Material material, int orden, bool golpe)
    {
        cuadros = serie;
        impacto = golpe;
        inicio = Time.time;
        imagen = gameObject.AddComponent<SpriteRenderer>();
        imagen.sharedMaterial = material;
        imagen.sortingOrder = orden;
        Update();
    }
    private void Update()
    {
        if (imagen == null) return;
        int cuadro = Mathf.FloorToInt((Time.time - inicio) * 14f);
        if (cuadro >= 4) { Destroy(gameObject); return; }
        imagen.sprite = cuadros[impacto ? 4 + cuadro : Mathf.Min(7, 6 + cuadro / 2)];
        imagen.color = new Color(1, 1, 1, Mathf.Clamp01(1f - (Time.time - inicio) * 2f));
    }
}
