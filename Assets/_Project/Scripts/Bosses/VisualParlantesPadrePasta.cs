using UnityEngine;

// Decorado mecánico y animación; las trayectorias y los impactos siguen en PadrePasta.
public sealed class VisualParlantesPadrePasta : MonoBehaviour
{
    private sealed class Torre
    {
        internal Transform raiz;
        internal SpriteRenderer caja, mastil, cable;
        internal float altura, desde, destino, inicio, duracion, disparoHasta, recuperar, suelo;
        internal bool derecha;
    }
    private RecursosPadrePastaVisuales arte;
    private SpriteRenderer referenciaHorizontal, referenciaVertical, suspendido, carro;
    private Torre izquierda, derecha;
    private LineRenderer[] cables;
    private float piso, cargaHasta, impactoHasta, xCarro;
    private Material material;
    internal bool Listo => arte != null;
    private bool retiradoSuspendido;

    internal void OcultarParlanteDerecho()
    {
        if (derecha != null && derecha.raiz != null) derecha.raiz.gameObject.SetActive(false);
    }

    internal void RetirarSuspendido()
    {
        retiradoSuspendido = true;
        suspendido.enabled = carro.enabled = false;
        foreach (var c in cables) c.enabled = false;
        foreach (var l in GetComponentsInChildren<LineRenderer>())
            if (l.name == "Riel del cabrestante" || l.name == "Canto metálico del riel") l.enabled = false;
    }

    internal void AdaptarSueloProcesion(System.Func<float, float> altura)
    {
        foreach (var torre in new[] { izquierda, derecha })
        {
            torre.suelo = altura(torre.raiz.position.x);
            torre.raiz.position = new Vector3(torre.raiz.position.x, torre.suelo);
            torre.altura = torre.desde = torre.destino = torre.suelo + .36f;
            torre.recuperar = 0;
            var sombra = torre.raiz.Find("Sombra de contacto con madera").GetComponent<SpriteRenderer>();
            sombra.sprite = SombraSuaveMuelle.Sprite;
            float pendiente = Mathf.Atan2(altura(torre.raiz.position.x + .1f) - altura(torre.raiz.position.x - .1f), .2f) * Mathf.Rad2Deg;
            sombra.transform.localRotation = Quaternion.Euler(0, 0, pendiente);
        }
    }

    internal void Configurar(SpriteRenderer horizontal, SpriteRenderer vertical, Material lineas, Vector2 limites, float suelo)
    {
        arte = RecursosPadrePastaVisuales.Cargar();
        if (arte == null) return;
        // El prefab del jefe tiene escala propia; el montaje se dimensiona en metros del muelle.
        Vector3 escalaPadre = transform.parent.lossyScale;
        transform.localScale = new Vector3(1f / escalaPadre.x, 1f / escalaPadre.y, 1f / escalaPadre.z);
        piso = suelo; material = lineas;
        referenciaHorizontal = horizontal; referenciaVertical = vertical;
        horizontal.forceRenderingOff = vertical.forceRenderingOff = true;
        izquierda = CrearTorre("Parlante apoyado izquierdo", limites.x + .43f, false);
        derecha = CrearTorre("Parlante apoyado derecho", limites.y - .43f, true);
        suspendido = Imagen("Caja suspendida animada", arte.suspendido[0], 11, transform);
        carro = Imagen("Carro sujeto al riel", arte.lateral[7], 11, transform);
        carro.transform.localScale = Vector3.one * .7f;
        xCarro = (limites.x + limites.y) * .5f;
        var riel = Linea("Riel del cabrestante", .11f, 10, new Color(.22f, .2f, .3f));
        riel.SetPosition(0, new Vector3(limites.x, 5.05f)); riel.SetPosition(1, new Vector3(limites.y, 5.05f));
        var brillo = Linea("Canto metálico del riel", .025f, 11, new Color(.65f, .7f, .75f));
        brillo.SetPosition(0, new Vector3(limites.x, 5.09f)); brillo.SetPosition(1, new Vector3(limites.y, 5.09f));
        cables = new[] { Linea("Cable de suspensión izquierdo", .035f, 10, new Color(.12f,.1f,.18f)),
            Linea("Cable de suspensión derecho", .035f, 10, new Color(.12f,.1f,.18f)) };
        LateUpdate();
    }

    private Torre CrearTorre(string nombre, float x, bool ladoDerecho)
    {
        var t = new Torre { raiz = new GameObject(nombre).transform, derecha = ladoDerecho,
            altura = piso + .36f, desde = piso + .36f, destino = piso + .36f, duracion = .1f, suelo = piso };
        t.raiz.SetParent(transform, false); t.raiz.position = new Vector3(x, piso);
        var sombra = Imagen("Sombra de contacto con madera", FeedbackCombate.Punto, 3, t.raiz);
        sombra.transform.localScale = new Vector3(1.05f,.12f,1);
        sombra.color = new Color(.1f,.06f,.14f,.4f);
        var basePesada = Imagen("Base con patas sobre el muelle", arte.lateral[4], 8, t.raiz);
        basePesada.transform.localScale = new Vector3(1.3f,.5f,1);
        t.mastil = Imagen("Columna telescópica", arte.lateral[5], 7, t.raiz);
        t.mastil.transform.localPosition = new Vector3(0,.12f);
        t.cable = Imagen("Cable de audio conectado", arte.lateral[6], 7, t.raiz);
        t.cable.transform.localPosition = new Vector3(ladoDerecho ? .16f : -.16f,.18f);
        t.cable.transform.localScale = Vector3.one * .5f;
        t.caja = Imagen("Woofer animado", arte.lateral[0], 9, t.raiz);
        t.caja.transform.localScale = Vector3.one * 1.2f;
        t.caja.flipX = !ladoDerecho;
        return t;
    }

    private SpriteRenderer Imagen(string nombre, Sprite sprite, int orden, Transform padre)
    {
        var r = new GameObject(nombre).AddComponent<SpriteRenderer>();
        r.transform.SetParent(padre, false); r.sprite = sprite;
        r.sharedMaterial = referenciaHorizontal != null ? referenciaHorizontal.sharedMaterial : material;
        r.sortingOrder = orden; return r;
    }
    private LineRenderer Linea(string nombre, float ancho, int orden, Color color)
    {
        var l = new GameObject(nombre).AddComponent<LineRenderer>(); l.transform.SetParent(transform, false);
        l.sharedMaterial = material; l.positionCount = 2; l.widthMultiplier = ancho;
        l.sortingOrder = orden; l.startColor = l.endColor = color; return l;
    }
    internal void PrepararHorizontal(Vector2 boca, float aviso)
    {
        if (!Listo) return;
        var t = boca.x < (izquierda.raiz.position.x + derecha.raiz.position.x) * .5f ? izquierda : derecha;
        t.desde = t.altura; t.destino = boca.y; t.inicio = Time.time;
        t.duracion = Mathf.Max(.1f, aviso * .8f); t.recuperar = 0f;
    }
    internal void DispararHorizontal(Vector2 boca)
    {
        if (!Listo) return;
        var t = boca.x < (izquierda.raiz.position.x + derecha.raiz.position.x) * .5f ? izquierda : derecha;
        t.disparoHasta = Time.time + .25f; t.recuperar = Time.time + .45f;
    }
    internal void PrepararSuspendido(float segundos) => cargaHasta = Time.time + segundos;
    internal void ImpactarSuspendido() => impactoHasta = Time.time + .38f;

    private void ActualizarTorre(Torre t)
    {
        if (t.recuperar > 0f && Time.time >= t.recuperar)
        {
            t.desde = t.altura; t.destino = t.suelo + .36f; t.inicio = Time.time;
            t.duracion = .65f; t.recuperar = 0f;
        }
        t.altura = Mathf.Lerp(t.desde, t.destino, Mathf.SmoothStep(0,1,(Time.time-t.inicio)/t.duracion));
        float retroceso = Mathf.Clamp01((t.disparoHasta - Time.time) / .25f);
        t.caja.transform.position = new Vector3(t.raiz.position.x + (t.derecha ? 1 : -1) * .045f * Mathf.Sin(retroceso * Mathf.PI), t.altura);
        int cuadro = Time.time < t.disparoHasta ? 2 : Mathf.FloorToInt(Time.time * 7f) % 4;
        t.caja.sprite = arte.lateral[cuadro];
        float alto = Mathf.Max(0f, t.altura - t.suelo - .3f);
        t.mastil.enabled = alto > .07f;
        t.mastil.transform.localScale = new Vector3(.65f, alto / .88f, 1f);
        t.cable.transform.localScale = new Vector3(.45f, .35f + alto * .3f, 1f);
    }

    private void LateUpdate()
    {
        if (!Listo || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        ActualizarTorre(izquierda); ActualizarTorre(derecha);
        bool activo = referenciaVertical.enabled && !retiradoSuspendido;
        carro.enabled = !retiradoSuspendido;
        suspendido.enabled = activo;
        foreach (var c in cables) c.enabled = activo;
        float blanco = activo ? referenciaVertical.transform.position.x : xCarro;
        xCarro = Mathf.MoveTowards(xCarro, blanco, Time.deltaTime * 24f);
        carro.transform.position = new Vector3(xCarro, 4.95f);
        if (!activo) return;
        bool impacto = Time.time < impactoHasta;
        int cuadro = impacto ? 4 + Mathf.Min(3, Mathf.FloorToInt((.38f - (impactoHasta - Time.time)) * 11f)) :
            Mathf.FloorToInt(Time.time * (Time.time < cargaHasta ? 12f : 6f)) % 4;
        suspendido.sprite = arte.suspendido[cuadro];
        suspendido.transform.position = referenciaVertical.transform.position;
        Vector3 caja = referenciaVertical.bounds.size;
        suspendido.transform.localScale = new Vector3(caja.x / 1.2f, caja.y / 1.4f, 1f);
        suspendido.transform.rotation = Quaternion.Euler(0,0,impacto ? 0f : Mathf.Sin(Time.time * 3f) * 1.1f);
        for (int i = 0; i < cables.Length; i++)
        {
            float lado = i == 0 ? -.22f : .22f;
            cables[i].SetPosition(0, new Vector3(xCarro + lado, 4.9f));
            cables[i].SetPosition(1, new Vector3(referenciaVertical.bounds.center.x + lado, referenciaVertical.bounds.max.y - .05f));
        }
    }
    private void OnDisable()
    {
        // Las referencias antiguas solo sirven de ancla. No reaparecen al cerrar la ronda.
        if (referenciaHorizontal != null) referenciaHorizontal.forceRenderingOff = true;
        if (referenciaVertical != null) referenciaVertical.forceRenderingOff = true;
    }
}

// Mancha de contacto suave compartida; conserva el tamaño de las sombras existentes.
internal static class SombraSuaveMuelle
{
    private static Sprite imagen;
    internal static Sprite Sprite
    {
        get
        {
            if (imagen != null) return imagen;
            var textura = new Texture2D(64, 64, TextureFormat.RGBA32, false)
                { name = "Sombra de contacto difusa", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var colores = new Color[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                Vector2 punto = (new Vector2(x + .5f, y + .5f) - Vector2.one * 32f) / 32f;
                float densidad = Mathf.Clamp01(1f - punto.sqrMagnitude);
                colores[y * 64 + x] = new Color(1, 1, 1, densidad * densidad);
            }
            textura.SetPixels(colores); textura.Apply();
            imagen = Sprite.Create(textura, new Rect(0, 0, 64, 64), Vector2.one * .5f, 64);
            imagen.name = "Sombra suave del muelle"; return imagen;
        }
    }
}
