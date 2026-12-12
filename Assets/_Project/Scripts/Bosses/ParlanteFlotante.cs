using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
[DefaultExecutionOrder(-30)]
public sealed partial class ParlanteFlotante : MonoBehaviour
{
    public enum Funcion { Ascensor, Movil, Sobrecarga }
    [SerializeField] private Funcion funcion;
    [SerializeField, Range(.2f, 2f)] private float recorridoHorizontal = .65f;
    [SerializeField, Min(4f)] private float periodoMovimiento = 8f;
    [SerializeField, Range(0f, 1.5f)] private float recorridoVertical = .65f;
    [SerializeField, Range(0f, .5f)] private float elevacionAlSubir = .24f;
    [SerializeField] private Sprite encendido;
    [SerializeField] private Vector2 desplazamientoEntrada = Vector2.left * 12f;
    [SerializeField, Min(0f)] private float retraso = 2f;
    [SerializeField, Min(0.1f)] private float duracionEntrada = 1.2f;

    internal Funcion Rol => funcion;
    internal bool Disponible => lista && isActiveAndEnabled && !AusenteProcesion && !EntrandoProcesion && !RetiradaPorReaparicion;
    internal Vector2 Velocidad { get; private set; }
    internal Bounds Superficie => superficie.bounds;
    internal bool AvisandoSobrecarga { get; private set; }
    internal bool MovimientoFijado => Time.time < fijadaHasta;
    internal bool SolicitaSobrecarga => funcion == Funcion.Sobrecarga && segundosOcupada >= 2.4f;
    private SpriteRenderer imagen, luz;
    private BoxCollider2D superficie;
    private Rigidbody2D cuerpo;
    private Vector2 destino;
    private float tiempoMovimiento, fijadaHasta;
    private bool lista, combateActivo = true;
    private RecursosPadrePastaVisuales arte;
    private SpriteRenderer sombra;
    private float progresoSobrecarga;
    private PlayerMovement jugador;
    private Collider2D cuerpoJugador;
    private bool ignorandoDesdeAbajo;
    private float segundosOcupada, impulsoAscensor, velocidadAscensor;
    public bool RetiradaPorReaparicion { get; private set; }
    private Bounds zonaAntesDeRetirada;
    private Vector2 posicionAntesDeRetirada;
    private bool simulacionAntesDeRetirada;
    private Renderer[] dibujosRetirados;
    private bool[] visibilidadAntesDeRetirada;

    internal void RetirarParaReaparicion(Bounds zona)
    {
        if (RetiradaPorReaparicion || !Disponible || !superficie.enabled || !cuerpo.simulated ||
            !superficie.bounds.Intersects(zona)) return;
        zonaAntesDeRetirada = superficie.bounds;
        posicionAntesDeRetirada = cuerpo.position;
        zonaAntesDeRetirada.Expand(.2f);
        simulacionAntesDeRetirada = cuerpo.simulated;
        dibujosRetirados = GetComponentsInChildren<Renderer>(true);
        visibilidadAntesDeRetirada = System.Array.ConvertAll(dibujosRetirados, sr => sr.enabled);
        RetiradaPorReaparicion = true;
        cuerpo.linearVelocity = Vector2.zero;
        cuerpo.simulated = false;
        Velocidad = Vector2.zero;
        foreach (var sr in dibujosRetirados) sr.enabled = false;
    }

    internal void RestaurarTrasReaparicion()
    {
        if (!RetiradaPorReaparicion) return;
        RetiradaPorReaparicion = false;
        transform.position = new Vector3(posicionAntesDeRetirada.x, posicionAntesDeRetirada.y, transform.position.z);
        cuerpo.position = posicionAntesDeRetirada;
        for (int i = 0; i < dibujosRetirados.Length; i++)
            if (dibujosRetirados[i] != null) dibujosRetirados[i].enabled = visibilidadAntesDeRetirada[i];
        cuerpo.simulated = simulacionAntesDeRetirada;
        ActualizarPasoDesdeAbajo();
    }

    private void Awake()
    {
        imagen = GetComponent<SpriteRenderer>();
        superficie = GetComponent<BoxCollider2D>();
        destino = transform.position;
        arte = RecursosPadrePastaVisuales.Cargar();
        cuerpo = gameObject.AddComponent<Rigidbody2D>();
        cuerpo.bodyType = RigidbodyType2D.Kinematic;
        // Mismo reloj físico que Mateo; sin interpolar solo uno de los dos cuerpos.
        cuerpo.interpolation = RigidbodyInterpolation2D.None;
        cuerpo.simulated = false;
    }

    private IEnumerator Start()
    {
        var mateo = GameObject.FindGameObjectWithTag("Player");
        if (mateo != null) { jugador = mateo.GetComponent<PlayerMovement>(); cuerpoJugador = mateo.GetComponent<Collider2D>(); }
        if (modoProcesion) yield break;
        Vector3 entrada = (Vector3)destino + (Vector3)desplazamientoEntrada;
        transform.position = entrada;
        imagen.enabled = false;
        superficie.enabled = false;
        yield return new WaitForSeconds(retraso);

        imagen.enabled = true;
        float inicio = Time.time;
        while (Time.time - inicio < duracionEntrada)
        {
            float avance = Mathf.SmoothStep(0f, 1f, (Time.time - inicio) / duracionEntrada);
            transform.position = Vector3.Lerp(entrada, destino, avance);
            yield return null;
        }
        transform.position = destino;
        if (cuerpo != null) { cuerpo.position = destino; cuerpo.simulated = true; }
        superficie.enabled = true;
        imagen.sprite = encendido;
        lista = true;
        ActualizarPasoDesdeAbajo();
        CrearSombra();
    }

    private void CrearSombra()
    {
        if (sombra != null) return;
        sombra = new GameObject("Sombra sobre el muelle").AddComponent<SpriteRenderer>();
        sombra.transform.SetParent(transform, false);
        sombra.sprite = FeedbackCombate.Punto;
        sombra.sharedMaterial = imagen.sharedMaterial;
        sombra.sortingOrder = 2;
        sombra.transform.localScale = new Vector3(2.1f, .13f, 1f);
        sombra.color = new Color(.12f, .08f, .18f, .22f);
    }

    private void FixedUpdate()
    {
        Velocidad = Vector2.zero;
        if (RetiradaPorReaparicion) return;
        if (!lista || !isActiveAndEnabled || cuerpo == null) return;
        ActualizarPasoDesdeAbajo();
        if (modoProcesion) { ActualizarRutaProcesion(); return; }
        bool ocupada = jugador != null && jugador.isActiveAndEnabled && jugador.PlataformaActual == this;
        segundosOcupada = ocupada && !AvisandoSobrecarga ? segundosOcupada + Time.fixedDeltaTime : 0f;
        if (!combateActivo || MovimientoFijado || SesionJuego.EnPausa)
        {
            cuerpo.linearVelocity = Vector2.zero;
            return;
        }
        tiempoMovimiento += Time.fixedDeltaTime;
        float fase = tiempoMovimiento * 2f * Mathf.PI / Mathf.Max(4f, periodoMovimiento);
        float avance = (1f - Mathf.Cos(fase)) * .5f;
        Vector2 siguiente;
        if (funcion == Funcion.Ascensor)
        {
            impulsoAscensor = Mathf.SmoothDamp(impulsoAscensor, ocupada ? elevacionAlSubir : 0f,
                ref velocidadAscensor, .32f, .85f, Time.fixedDeltaTime);
            siguiente = destino + Vector2.up * (recorridoVertical * avance + impulsoAscensor);
        }
        else if (funcion == Funcion.Movil)
        {
            siguiente = destino + new Vector2(recorridoHorizontal * Mathf.Sin(fase), -recorridoVertical * avance);
        }
        else
        {
            siguiente = destino + new Vector2(recorridoHorizontal, recorridoVertical) * avance;
        }
        MoverApoyo(siguiente);
    }

    private void MoverApoyo(Vector2 siguiente)
    {
        // Mateo usa este mismo desplazamiento en su paso físico.
        Vector2 posicion = Vector2.MoveTowards(cuerpo.position, siguiente, 2.8f * Time.fixedDeltaTime);
        Velocidad = (posicion - cuerpo.position) / Time.fixedDeltaTime;
        cuerpo.MovePosition(posicion);
    }

    // Se detiene antes de anunciar un impacto. Reanuda desde la misma fase, sin saltar de posición.
    internal void Fijar(float segundos) => fijadaHasta = Mathf.Max(fijadaHasta, Time.time + segundos);

    private void ActualizarPasoDesdeAbajo()
    {
        if (cuerpoJugador == null || jugador == null) return;
        bool debajo = jugador.PlataformaActual != this && cuerpoJugador.bounds.min.y < superficie.bounds.max.y - .04f &&
            cuerpoJugador.bounds.Intersects(superficie.bounds);
        if (debajo == ignorandoDesdeAbajo) return;
        ignorandoDesdeAbajo = debajo;
        Physics2D.IgnoreCollision(cuerpoJugador, superficie, debajo);
    }

    internal void MostrarSobrecarga(bool activa, float progreso = 0f)
    {
        AvisandoSobrecarga = activa;
        progresoSobrecarga = progreso;
        if (activa && luz == null)
        {
            luz = new GameObject("Aviso naranja de sobrecarga").AddComponent<SpriteRenderer>();
            luz.transform.SetParent(transform, false);
            luz.sprite = FeedbackCombate.Aro;
            luz.sharedMaterial = imagen.sharedMaterial;
            luz.sortingOrder = imagen.sortingOrder + 1;
            luz.transform.localScale = new Vector3(2.3f, .35f, 1f);
        }
        if (luz != null)
        {
            luz.enabled = activa;
            luz.color = new Color(1f, .45f, .08f, .5f + .35f * Mathf.Sin(progreso * Mathf.PI * 8f));
        }
        imagen.color = activa ? Color.Lerp(Color.white, new Color(1f, .5f, .15f), .3f + progreso * .4f) : Color.white;
    }

    private void LateUpdate()
    {
        if (RetiradaPorReaparicion)
        {
            if (!SesionJuego.EnReaparicion && cuerpoJugador != null && cuerpoJugador.enabled &&
                cuerpoJugador.attachedRigidbody != null && cuerpoJugador.attachedRigidbody.simulated &&
                !cuerpoJugador.bounds.Intersects(zonaAntesDeRetirada)) RestaurarTrasReaparicion();
            else foreach (var sr in GetComponentsInChildren<Renderer>(true)) sr.enabled = false;
            return;
        }
        if (!lista) return;
        if (arte != null && arte.plataformas.Length == 8)
        {
            int cuadro = AvisandoSobrecarga ? 4 + Mathf.Min(3, Mathf.FloorToInt(progresoSobrecarga * 4f)) :
                SolicitaSobrecarga ? 4 : Mathf.FloorToInt(Time.time * 8f + (int)funcion) % 4;
            imagen.sprite = arte.plataformas[cuadro];
            imagen.color = Color.white;
        }
        if (sombra != null) sombra.transform.position = new Vector3(transform.position.x, -4.12f, .1f);
        if (modoProcesion) VisualRutaProcesion();
    }

    internal void DetenerCombate()
    {
        RestaurarCapasProcesion();
        combateActivo = false;
        if (modoProcesion) StopAllCoroutines();
        Velocidad = Vector2.zero;
        if (cuerpo != null) cuerpo.linearVelocity = Vector2.zero;
        MostrarSobrecarga(false);
    }

    private void OnDisable()
    {
        RestaurarTrasReaparicion();
        RestaurarCapasProcesion();
        if (ignorandoDesdeAbajo && cuerpoJugador != null && superficie != null)
            Physics2D.IgnoreCollision(cuerpoJugador, superficie, false);
        ignorandoDesdeAbajo = false;
        lista = false;
        Velocidad = Vector2.zero;
        if (imagen != null) MostrarSobrecarga(false);
    }
}
