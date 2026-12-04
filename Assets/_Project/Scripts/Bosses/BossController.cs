using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossController : MonoBehaviour
{
    [SerializeField] private Health vida;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField] private float retardoInicial = 1.5f;
    [SerializeField] private FaseJefe[] fases;

    [Header("Manotazo de Renato")]
    [SerializeField, Min(0f)] private float distanciaActivacionManotazo = 2.8f;
    [SerializeField, Min(0f)] private float radioManotazo = 3.4f;
    [SerializeField, Min(1)] private int danioManotazo = 1;
    [SerializeField, Min(0f)] private float fuerzaEmpujeManotazo = 11f;
    [SerializeField, Min(0f)] private float recargaManotazo = 5f;
    [Header("Respuesta a Mateo sobre Renato")]
    [SerializeField, Min(1f)] private float alcanceSuperior = 2.8f;
    [SerializeField, Range(.2f, .8f)] private float inicioZonaSuperior = .4f;
    [SerializeField, Min(.5f)] private float alturaZonaGolpe = .5f;
    [SerializeField, Range(-1f, 0f), Tooltip("Desplazamiento desde el centro del jugador. La franja baja permite superar el golpe con el doble salto.")]
    private float desplazamientoVerticalZonaGolpe = -.3f;
    [SerializeField, Min(1f)] private float recargaManotazoSuperior = 6f;

    [Header("Escudo de Renato")]
    [SerializeField, Min(1)] private int disparosParaEscudo = 4;
    [SerializeField, Min(0.1f)] private float ventanaDisparos = 1f;
    [SerializeField, Min(0.1f)] private float duracionEscudo = 2.5f;
    [SerializeField, Range(0f, 0.95f)] private float reduccionDanioEscudo = 0.65f;
    [SerializeField, Min(0f)] private float recargaEscudo = 5f;

    [SerializeField, Range(0f, .25f)] private float variacionPausa = .12f;
    [SerializeField, Range(0f, 1f)] private float influenciaPosicion = .8f;
    private float ultimaPosicionObjetivo = float.NaN;
    private Transform objetivo;
    private SeguirCamaraX movimiento;
    private int faseActual = -1;
    private BossAttack ataqueActual;
    private BossAttack ultimoAtaque;
    private readonly List<BossAttack> candidatos = new List<BossAttack>();
    private bool iniciado;
    private PresentacionRenato presentacion;
    private SegundaFaseRenato segundaFase;
    private int faseVisualPendiente = -1;
    private float siguienteManotazo;
    private float siguienteManotazoSuperior;
    private bool golpeSuperior;
    private Bounds zonaSuperiorAnunciada;
    private LineRenderer avisoSuperior;
    private Material materialAvisoSuperior;
    public int ManotazosSuperiores { get; private set; }
    private readonly EscudoPorDisparos escudo = new EscudoPorDisparos();
    public int FaseActual => faseActual;
    public bool EscudoActivo => escudo.Activo;
    internal static Bounds ZonaManoEnSuelo(Vector2 centro, float radio) =>
        new Bounds(centro + Vector2.up * .38f, new Vector3(radio * 2f, .85f, 2f));

    private void Awake()
    {
        movimiento = GetComponent<SeguirCamaraX>();
        presentacion = GetComponent<PresentacionRenato>();
        segundaFase = GetComponent<SegundaFaseRenato>();
    }

    private void OnEnable()
    {
        if (vida != null)
        {
            vida.OnVidaCambiada += RevisarFase;
            vida.OnMuerte += DetenerCombate;
        }

        if (iniciado) IniciarCombate();
    }

    private void OnDisable()
    {
        DetenerCombate();
        if (vida != null)
        {
            vida.OnVidaCambiada -= RevisarFase;
            vida.OnMuerte -= DetenerCombate;
        }
    }

    private void Start()
    {
        iniciado = true;
        if (vida == null || fases == null || fases.Length == 0)
        {
            Debug.LogWarning("El jefe necesita vida y fases configuradas para atacar.", this);
            return;
        }

        IniciarCombate();
    }

    private void IniciarCombate()
    {
        if (vida == null || vida.VidaActual <= 0) return;

        if (movimiento != null) movimiento.enabled = true;

        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (jugador != null) objetivo = jugador.transform;

        RevisarFase(vida.VidaActual, vida.VidaMaxima);
        StartCoroutine(Combate());
    }

    public bool RecibirDisparoRenato(int danio)
    {
        if (segundaFase != null && segundaFase.FueraDePrimeraFase) return false;
        if (danio <= 0 || vida.VidaActual <= 0 || vida.EsInvulnerable) return false;

        escudo.Registrar(disparosParaEscudo, ventanaDisparos, duracionEscudo, recargaEscudo);
        return vida.RecibirDanio(escudo.AjustarDanio(danio, reduccionDanioEscudo));
    }

    private void RevisarFase(int actual, int maxima)
    {
        if (segundaFase != null && segundaFase.FueraDePrimeraFase) return;
        if (actual <= 0 || maxima <= 0 || fases == null) return;

        float porcentaje = (float)actual / maxima;
        int nueva = -1;

        for (int i = 0; i < fases.Length; i++)
        {
            if (fases[i] == null) continue;
            if (nueva < 0) nueva = i;
            if (porcentaje <= fases[i].activaBajoVida) nueva = i;
        }

        if (nueva < 0 || nueva == faseActual) return;

        faseActual = nueva;
        if (movimiento != null) movimiento.EstablecerFase(nueva);
        if (presentacion != null)
        {
            if (nueva == 0) presentacion.EstablecerFase(nueva);
            else faseVisualPendiente = nueva;
        }
        if (sprite != null) sprite.color = fases[nueva].color;
        if (movimiento != null)
            movimiento.ConfigurarOscilacion(fases[nueva].amplitudHorizontal,
                fases[nueva].amplitudVertical, fases[nueva].ciclosPorSegundo);
        Debug.Log("Jefe en fase: " + fases[nueva].nombre);
    }

    private IEnumerator Combate()
    {
        if (presentacion != null) yield return presentacion.Entrada();
        yield return new WaitForSeconds(Mathf.Max(0f, retardoInicial - (presentacion != null ? 0.85f : 0f)));

        while (isActiveAndEnabled && vida != null && vida.VidaActual > 0)
        {
            if (presentacion != null && faseVisualPendiente >= 0)
            {
                int pendiente = faseVisualPendiente; faseVisualPendiente = -1;
                yield return presentacion.CambioFase(pendiente);
            }
            FaseJefe fase = fases != null && faseActual >= 0 && faseActual < fases.Length
                ? fases[faseActual] : null;
            BossAttack ataque = SeleccionarAtaque(fase);

            if (objetivo == null || ataque == null)
            {
                yield return null;
                continue;
            }

            ultimoAtaque = ataque;
            if (presentacion != null)
            {
                if (PuedeDarManotazo()) yield return DarManotazo();
                if (objetivo == null) continue;
                if (movimiento != null) yield return movimiento.ColocarParaAtaque(ataque, objetivo);
                if (PuedeDarManotazo()) yield return DarManotazo();
                if (objetivo == null) continue;
                if (!(ataque is AtaqueNasalRenato))
                {
                    yield return new WaitForSeconds(presentacion.Preparar(ataque));
                    presentacion.IniciarAtaque(ataque);
                    yield return null;
                }
            }
            ataqueActual = ataque;
            yield return StartCoroutine(ataque.Ejecutar(objetivo));
            ataque.Completado();
            if (ataqueActual != null) ataqueActual.Cancelar();
            ataqueActual = null;

            // La fase nueva se utiliza en la siguiente seleccion, sin solapar ataques.
            if (presentacion != null)
            {
                // Los patrones nasales ya esperan su propia recuperación configurable.
                if (!(ataque is AtaqueNasalRenato))
                {
                    presentacion.Recuperar();
                    yield return new WaitForSeconds(0.4f);
                }
                presentacion.Reposo();
            }
            float pausa = Mathf.Max(0f, fase.pausaEntreAtaques - (presentacion != null ? 0.4f : 0f));
            float finPausa = Time.time + pausa * Random.Range(1f - variacionPausa, 1f + variacionPausa);
            while (Time.time < finPausa)
            {
                if (PuedeDarManotazo()) yield return DarManotazo();
                else yield return null;
            }
        }
    }

    internal bool PuedeDarManotazo()
    {
        return presentacion != null && presentacion.isActiveAndEnabled && objetivo != null && !SesionJuego.EnPausa &&
            (EnZonaSuperior() && Time.time >= siguienteManotazoSuperior || Time.time >= siguienteManotazo &&
            ((Vector2)objetivo.position - presentacion.CentroManotazo).sqrMagnitude <=
                distanciaActivacionManotazo * distanciaActivacionManotazo);
    }

    private bool EnZonaSuperior()
    {
        if (objetivo == null || presentacion == null) return false;
        Bounds dibujo = presentacion.Cuerpo.bounds;
        Vector2 punto = objetivo.TryGetComponent(out Collider2D c) ? c.bounds.center : objetivo.position;
        return Mathf.Abs(punto.x - dibujo.center.x) <= alcanceSuperior &&
            punto.y >= dibujo.min.y + dibujo.size.y * inicioZonaSuperior && punto.y <= dibujo.max.y + 1.5f;
    }

    internal IEnumerator DarManotazo()
    {
        golpeSuperior = EnZonaSuperior() && Time.time >= siguienteManotazoSuperior;
        var suelo = GameObject.Find("Ground").GetComponent<Collider2D>();
        Vector2 centro = new Vector2(presentacion.CentroManotazo.x, suelo.bounds.max.y + .04f);
        if (golpeSuperior)
        {
            Vector3 centroSuperior = objetivo.TryGetComponent(out Collider2D jugadorCollider) ? jugadorCollider.bounds.center : objetivo.position;
            centroSuperior.y += desplazamientoVerticalZonaGolpe;
            zonaSuperiorAnunciada = new Bounds(centroSuperior, new Vector3(alcanceSuperior * 1.5f, alturaZonaGolpe, 1f));
            MostrarAvisoSuperior();
        }
        yield return presentacion.ManoAlSuelo(centro, radioManotazo, objetivo.position.x, () => ImpactarManotazo(centro));
        if (avisoSuperior != null) avisoSuperior.enabled = false;
        if (golpeSuperior) siguienteManotazoSuperior = Time.time + recargaManotazoSuperior;
        siguienteManotazo = Time.time + recargaManotazo;
        golpeSuperior = false;
    }

    private void ImpactarManotazo(Vector2 centro)
    {
        if (objetivo == null) return;
        if (golpeSuperior) ManotazosSuperiores++;
        GetComponent<EfectosRenatoFinal>()?.Impactar(centro, true, .065f);
        Vector2 distancia = (Vector2)objetivo.position - centro;
        var colision = objetivo.GetComponent<Collider2D>();
        Bounds sueloGolpe = ZonaManoEnSuelo(centro, radioManotazo);
        if (colision == null || !(sueloGolpe.Intersects(colision.bounds) || golpeSuperior && zonaSuperiorAnunciada.Intersects(colision.bounds))) return;
        if (!objetivo.TryGetComponent(out Health vidaJugador) || !vidaJugador.RecibirDanio(danioManotazo)) return;

        if (objetivo.TryGetComponent(out PlayerMovement jugador))
        {
            float direccion = Mathf.Approximately(distancia.x, 0f) ? -presentacion.Orientacion : Mathf.Sign(distancia.x);
            jugador.RecibirEmpuje(new Vector2(direccion, 0.4f) * fuerzaEmpujeManotazo);
        }
    }

    private void MostrarAvisoSuperior()
    {
        if (avisoSuperior == null)
        {
            var go = new GameObject("Aviso del manotazo superior"); go.transform.SetParent(transform, false);
            avisoSuperior = go.AddComponent<LineRenderer>(); materialAvisoSuperior = new Material(Shader.Find("Sprites/Default"));
            avisoSuperior.sharedMaterial = materialAvisoSuperior; avisoSuperior.useWorldSpace = true;
            avisoSuperior.loop = true; avisoSuperior.positionCount = 4; avisoSuperior.widthMultiplier = .045f;
            avisoSuperior.sortingOrder = 23;
            avisoSuperior.startColor = avisoSuperior.endColor = new Color(1f, .5f, .15f, .7f);
        }
        Vector3 a = zonaSuperiorAnunciada.min, b = zonaSuperiorAnunciada.max;
        avisoSuperior.SetPositions(new[] { new Vector3(a.x,a.y,0),new Vector3(b.x,a.y,0),new Vector3(b.x,b.y,0),new Vector3(a.x,b.y,0) });
        avisoSuperior.enabled = true;
    }

    private BossAttack SeleccionarAtaque(FaseJefe fase)
    {
        candidatos.Clear();
        if (fase == null || fase.ataques == null) return null;

        bool puedeRepetir = false;
        foreach (BossAttack ataque in fase.ataques)
        {
            if (ataque == null || !ataque.isActiveAndEnabled || ataque.Peso <= 0f || ataque.Disponible > Time.time) continue;
            if (ataque == ultimoAtaque)
            {
                puedeRepetir = true;
                continue;
            }
            if (!candidatos.Contains(ataque)) candidatos.Add(ataque);
        }

        float total = 0f;
        BossAttack elegido = null;
        bool leerCancha = objetivo != null && presentacion != null && movimiento != null;
        float x = leerCancha ? objetivo.position.x : 0f;
        bool permanece = leerCancha && Mathf.Abs(x - ultimaPosicionObjetivo) < 1.5f;
        bool elevado = leerCancha && objetivo.TryGetComponent(out Collider2D cuerpo) &&
            cuerpo.bounds.min.y > movimiento.SueloY + .4f;
        foreach (var candidato in candidatos)
        {
            float peso = candidato.Peso;
            if (leerCancha && candidato is AtaqueNasalRenato nasal)
                peso *= Mathf.Lerp(1f, nasal.Afinidad(elevado, permanece, Mathf.Abs(x - transform.position.x)), influenciaPosicion);
            total += peso;
            if (Random.value * total <= peso) elegido = candidato;
        }
        if (leerCancha && (elegido != null || puedeRepetir)) ultimaPosicionObjetivo = x;
        if (elegido != null) return elegido;
        return puedeRepetir ? ultimoAtaque : null;
    }

    internal void DetenerCombate()
    {
        StopAllCoroutines();
        // Cancelar la corutina no garantiza que se retiren sus avisos visuales.
        if (ataqueActual != null) ataqueActual.Cancelar();
        ataqueActual = null;
        if (presentacion != null) presentacion.CancelarManotazo();
        escudo.Reiniciar();
        siguienteManotazo = 0f;
        siguienteManotazoSuperior = 0f; golpeSuperior = false;
        if (avisoSuperior != null) avisoSuperior.enabled = false;
        if (movimiento != null)
        {
            movimiento.CancelarTrasladoRapido();
            movimiento.enabled = false;
        }
    }
    private void OnDestroy() { if (materialAvisoSuperior != null) Destroy(materialAvisoSuperior); }
}
