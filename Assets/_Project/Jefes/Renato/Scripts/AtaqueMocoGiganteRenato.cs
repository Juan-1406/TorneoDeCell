using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class AtaqueMocoGiganteRenato : MonoBehaviour
{
    [SerializeField, Min(.6f)] private float advertencia = .85f;
    [SerializeField, Min(.65f)] private float tiempoVuelo = 1.1f;
    [SerializeField, Range(.3f, 4f)] private float alturaArco = 1.6f;
    [SerializeField, Range(.6f, 3f)] private float radioImpacto = 1.65f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField, Min(.3f)] private float recuperacion = .65f;
    [SerializeField, Range(0f, .1f)] private float sacudida = .075f;
    [SerializeField, Min(3f)] private float recarga = 7f;
    private SpriteRenderer aviso, sombra, moco, salpicadura, cuentaImpacto;
    private Collider2D terrenoCollider;
    private SegundaFaseRenato segundaFase;
    private float escalaAdvertencia;
    [SerializeField, Range(.05f,.4f)] private float margenLecturaImpacto = .18f;
    private RecursosRenatoFinal recursos;
    private PresentacionRenato vista;
    private EfectosRenatoFinal efectos;
    private float siguiente;
    private int generacion;
    public bool Activo { get; private set; }
    public bool EnVuelo { get; private set; }
    public Vector2 Destino { get; private set; }
    public Vector2 OrigenLanzamiento { get; private set; }
    public Vector2 UltimoImpacto { get; private set; }
    public int Impactos { get; private set; }
    internal bool Disponible => !Activo && Time.time >= siguiente;

    private void Awake()
    {
        recursos = RecursosRenatoFinal.Cargar(); vista = GetComponent<PresentacionRenato>();
        efectos = GetComponent<EfectosRenatoFinal>();
        terrenoCollider = GameObject.Find("Ground")?.GetComponent<Collider2D>();
        segundaFase = GetComponent<SegundaFaseRenato>();
        cuentaImpacto = Crear("Cuenta regresiva del impacto",20);
        cuentaImpacto.sprite = FeedbackCombate.Aro;
        aviso = Crear("Destino anunciado del moco gigante", 19);
        aviso.sprite = FeedbackCombate.Aro;
        sombra = Crear("Sombra de impacto del moco gigante", 18); sombra.sprite = FeedbackCombate.Aro;
        moco = Crear("Moco gigante en vuelo", 24); salpicadura = Crear("Salpicadura del moco gigante", 23);
    }
    private SpriteRenderer Crear(string nombre, int orden)
    {
        var go = new GameObject(nombre); go.transform.SetParent(transform, false);
        var r = go.AddComponent<SpriteRenderer>(); r.sharedMaterial = vista.Cuerpo.sharedMaterial;
        r.sortingLayerID = vista.Cuerpo.sortingLayerID; r.sortingOrder = orden; r.enabled = false;
        return r;
    }
    internal IEnumerator Ejecutar(Health objetivo)
    {
        if (!Disponible || terrenoCollider == null || objetivo == null || recursos == null || recursos.moco == null || recursos.moco.Length < 6) yield break;
        Activo = true;
        int intento = ++generacion;
        var terreno = terrenoCollider.bounds;
        float objetivoX = objetivo.TryGetComponent(out Collider2D objetivoCollider) ? objetivoCollider.bounds.center.x : objetivo.transform.position.x;
        Destino = new Vector2(Mathf.Clamp(objetivoX, terreno.min.x + radioImpacto + .2f,
            terreno.max.x - radioImpacto - .2f), terreno.max.y + .035f);
        float escalaAviso = radioImpacto * 64f / 30f;
        escalaAdvertencia = escalaAviso;
        aviso.transform.localScale = Vector3.one * escalaAviso;
        sombra.transform.localScale = new Vector3(escalaAviso, escalaAviso * .24f, 1f);
        aviso.enabled = sombra.enabled = cuentaImpacto.enabled = true;
        vista.PrepararMocoGigante(objetivoX);
        efectos?.Preparar(escupitajo: true);
        float inicio = Time.time;
        while (Time.time - inicio < advertencia)
        {
            if (intento != generacion || !isActiveAndEnabled) yield break;
            Avisar(.65f * (Time.time - inicio) / advertencia);
            yield return null;
        }
        vista.LanzarMocoGigante();
        yield return new WaitForSeconds(.18f);
        if (intento != generacion || !isActiveAndEnabled) yield break;
        vista.SincronizarPuntoDisparo();
        OrigenLanzamiento = vista.OrigenDisparo;
        EnVuelo = true; moco.enabled = true;
        moco.transform.localScale = Vector3.one * 1.65f;
        efectos?.Lanzar(OrigenLanzamiento, Destino - OrigenLanzamiento, potente: true, escupitajo: true);
        inicio = Time.time; float gota = 0f;
        while (Time.time - inicio < tiempoVuelo)
        {
            if (intento != generacion || !isActiveAndEnabled) yield break;
            float t = Mathf.Clamp01((Time.time - inicio) / tiempoVuelo);
            Vector2 posicion = Vector2.Lerp(OrigenLanzamiento, Destino, t) + Vector2.up * (4f * alturaArco * t * (1f - t));
            moco.transform.position = posicion;
            moco.sprite = recursos.moco[Mathf.FloorToInt(t * 18f) % 6];
            Vector2 tangente = (Destino - OrigenLanzamiento) + Vector2.up * (4f * alturaArco * (1f - 2f * t));
            moco.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.left, tangente));
            Avisar(.65f + t * .35f);
            if (Time.time >= gota) { efectos?.Gota(posicion); gota = Time.time + .045f; }
            yield return null;
        }
        if (intento != generacion || !isActiveAndEnabled) yield break;
        moco.transform.position = Destino;
        UltimoImpacto = Destino; Impactos++;
        moco.enabled = aviso.enabled = sombra.enabled = cuentaImpacto.enabled = false; EnVuelo = false;
        efectos?.Impactar(Destino, false, sacudida);
        // El círculo solo informa. Se consulta la hitbox real una única vez al aterrizar.
        var colision = objetivo.GetComponent<Collider2D>();
        if (objetivo.VidaActual > 0 && colision != null &&
            Vector2.Distance(colision.ClosestPoint(Destino), Destino) <= radioImpacto)
            objetivo.RecibirDanio(danio);
        if (objetivo == null || objetivo.VidaActual <= 0 && !objetivo.MuerteTemporal || segundaFase?.CombateTransformado != true)
        { Cancelar(); yield break; }
        salpicadura.transform.position = Destino; salpicadura.transform.rotation = Quaternion.identity;
        salpicadura.transform.localScale = Vector3.one * (radioImpacto * 2f);
        salpicadura.enabled = true;
        inicio = Time.time;
        while (Time.time - inicio < recuperacion)
        {
            if (intento != generacion || !isActiveAndEnabled) yield break;
            float t = Time.time - inicio;
            var frames = t < .35f ? recursos.impacto : recursos.residuo;
            if (frames != null && frames.Length > 0)
            {
                salpicadura.sprite = frames[Mathf.Clamp(Mathf.FloorToInt((t < .35f ? t / .35f : (t - .35f) / Mathf.Max(.1f, recuperacion - .35f)) * frames.Length), 0, frames.Length - 1)];
                float ancho = Mathf.Max(.01f,salpicadura.sprite.bounds.size.x);
                salpicadura.transform.localScale = Vector3.one * (radioImpacto*2f/ancho);
                // Place the lowest painted edge on the court throughout the sequence.
                salpicadura.transform.position = Destino;
                salpicadura.transform.position += Vector3.up * (Destino.y-salpicadura.bounds.min.y);
            }
            salpicadura.color = new Color(1, 1, 1, Mathf.Clamp01((recuperacion - t) * 5f));
            yield return null;
        }
        Cancelar(); siguiente = Time.time + recarga;
        if (objetivo != null && objetivo.VidaActual > 0) vista.ReposoDorado();
    }
    private void Avisar(float avance)
    {
        avance = Mathf.Clamp01(avance);
        aviso.transform.position = sombra.transform.position = cuentaImpacto.transform.position = Destino;
        cuentaImpacto.transform.localScale = Vector3.one * escalaAdvertencia * Mathf.Lerp(1.65f,1f,avance);
        cuentaImpacto.color = new Color(1f,1f,.5f,Mathf.Lerp(.12f,.8f,avance));
        float pulso = avance > 1f-margenLecturaImpacto ? .08f*Mathf.Sin(Time.time*26f) : 0f;
        aviso.transform.localScale = Vector3.one * escalaAdvertencia;
        cuentaImpacto.color += new Color(0,0,0,pulso);
        aviso.color = new Color(.75f, 1f, .15f, Mathf.Lerp(.35f, .85f, Mathf.Clamp01(avance)));
        sombra.color = new Color(.12f, .22f, .02f, .3f);
    }
    internal void Cancelar()
    {
        generacion++;
        Activo = EnVuelo = false;
        if (cuentaImpacto != null) cuentaImpacto.enabled = false;
        if (aviso != null) aviso.enabled = false; if (sombra != null) sombra.enabled = false;
        if (moco != null) moco.enabled = false; if (salpicadura != null) salpicadura.enabled = false;
    }
    private void OnDisable() { StopAllCoroutines(); Cancelar(); }
}
