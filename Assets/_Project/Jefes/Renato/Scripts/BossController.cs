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
    [Header("Presion de Renato")]
    [SerializeField, Range(.4f,1f)] private float factorPausaRenato = .65f;
    [SerializeField, Range(.15f,.4f)] private float recuperacionRenato = .25f;
    [Header("Memoria de combate")]
    [SerializeField, Range(.6f,2.5f)] private float ventanaMemoria = 2.2f;
    [SerializeField, Range(.15f,1f)] private float pesoPenultimoAtaque = .45f;
    [SerializeField, Range(0f,1f)] private float influenciaHabitos = .75f;
    internal MemoriaCombateRenato Memoria { get; } = new MemoriaCombateRenato();
    private Collider2D cuerpoObjetivo, sueloObservado;
    private Health vidaObjetivo;
    private Transform objetivo;
    private SeguirCamaraX movimiento;
    private int faseActual = -1;
    private BossAttack ataqueActual;
    private BossAttack ultimoAtaque;
    private BossAttack penultimoAtaque;
    private readonly List<BossAttack> candidatos = new List<BossAttack>();
    private bool iniciado;
    private PresentacionRenato presentacion;
    private SegundaFaseRenato segundaFase;
    private VocesCombateJefe voces;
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
        voces = VocesCombateJefe.Asegurar(gameObject, "VocesJefes/VocesRenato");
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
        voces?.Detener();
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
        cuerpoObjetivo = jugador != null ? jugador.GetComponent<Collider2D>() : null;
        vidaObjetivo = jugador != null ? jugador.GetComponent<Health>() : null;
        sueloObservado = GameObject.Find("Ground")?.GetComponent<Collider2D>();
        Memoria.Reiniciar();

        RevisarFase(vida.VidaActual, vida.VidaMaxima);
        StartCoroutine(Combate());
    }

    private void Update()
    {
        if (objetivo == null || !objetivo.gameObject.activeInHierarchy || vidaObjetivo == null || vidaObjetivo.VidaActual <= 0)
        {
            Transform nuevo = ConfiguracionCooperativo.ObtenerObjetivoActivo(objetivo);
            if (nuevo != null && nuevo != objetivo)
            {
                objetivo = nuevo;
                vidaObjetivo = objetivo.GetComponent<Health>();
                cuerpoObjetivo = objetivo.GetComponent<Collider2D>();
            }
        }
        if (presentacion == null || cuerpoObjetivo == null || sueloObservado == null ||
            vidaObjetivo == null || vidaObjetivo.VidaActual <= 0 || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        if (segundaFase != null && segundaFase.FueraDePrimeraFase && !segundaFase.CombateTransformado) return;
        Memoria.Observar(cuerpoObjetivo.bounds,sueloObservado.bounds.max.y,ventanaMemoria);
    }

    internal Vector2 AnticiparObjetivo(Vector2 centro, float segundos, float maximo)
    {
        if (!Memoria.TieneHistoria || Memoria.Zigzag) return centro;
        centro.x += Mathf.Clamp(Memoria.VelocidadHorizontal*Mathf.Max(0f,segundos),-maximo,maximo);
        if (sueloObservado != null)
            centro.x = Mathf.Clamp(centro.x,sueloObservado.bounds.min.x+.5f,sueloObservado.bounds.max.x-.5f);
        return centro;
    }

    internal int AmenazasCercanas(Vector2 centro)
    {
        int cantidad = 0;
        int capaHostil = LayerMask.NameToLayer("EnemyBullet");
        foreach (var bala in Bullet.Activas)
            if (bala.gameObject.scene == gameObject.scene && bala.gameObject.layer == capaHostil &&
                ((Vector2)bala.transform.position-centro).sqrMagnitude < 36f) cantidad++;
        return cantidad;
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

            penultimoAtaque = ultimoAtaque;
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
                    yield return new WaitForSeconds(recuperacionRenato);
                }
                presentacion.Reposo();
            }
            float pausa = Mathf.Max(0f, fase.pausaEntreAtaques - (presentacion != null ? recuperacionRenato : 0f));
            if (presentacion != null) pausa *= factorPausaRenato;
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
        bool permanece = leerCancha && Memoria.PermaneceEnZona;
        bool elevado = leerCancha && objetivo.TryGetComponent(out Collider2D cuerpo) &&
            cuerpo.bounds.min.y > movimiento.SueloY + .4f;
        int amenazas = leerCancha ? AmenazasCercanas(objetivo.position) : 0;
        foreach (var candidato in candidatos)
        {
            float peso = candidato.Peso;
            if (leerCancha && candidato is AtaqueNasalRenato nasal)
                peso *= Mathf.Lerp(1f, nasal.Afinidad(elevado, permanece, Mathf.Abs(x - transform.position.x)), influenciaPosicion);
            if (leerCancha)
            {
                peso *= Mathf.Lerp(1f,ValorarRespuesta(candidato,amenazas),influenciaHabitos);
                if (candidato == penultimoAtaque) peso *= pesoPenultimoAtaque;
            }
            total += peso;
            if (Random.value * total <= peso) elegido = candidato;
        }
        if (elegido != null) return elegido;
        return puedeRepetir ? ultimoAtaque : null;
    }

    private float ValorarRespuesta(BossAttack ataque, int amenazas)
    {
        float valor = 1f;
        bool saltando = Memoria.TieneHistoria && Memoria.FraccionAire > .55f;
        bool aterrizando = Memoria.Elevado && Memoria.VelocidadVertical < -2f;
        if (ataque is AtaqueRafaga)
            valor = Memoria.PermaneceEnZona ? 1.65f : saltando ? 1.35f : 1f;
        else if (ataque is AtaqueAbanico)
            valor = Memoria.Zigzag ? 1.8f : saltando ? 1.5f : 1f;
        else if (ataque is AtaqueExterno)
            valor = Memoria.PermaneceEnZona ? 1.6f : Memoria.Zigzag ? .7f : 1f;
        else if (ataque is AtaqueNasalRenato nasal)
        {
            switch (nasal.Patron)
            {
                case AtaqueNasalRenato.Tipo.Rastrero: valor = aterrizando ? 1.6f : saltando ? .4f : 1f; break;
                case AtaqueNasalRenato.Tipo.Saltarin: valor = Memoria.Zigzag ? 1.5f : 1f; break;
                case AtaqueNasalRenato.Tipo.Burbuja: valor = saltando || Memoria.Zigzag ? 1.6f : 1f; break;
                case AtaqueNasalRenato.Tipo.Lluvia: valor = Memoria.PermaneceEnZona ? 1.6f : aterrizando ? 1.35f : .8f; break;
            }
        }
        // Un ataque bajo invita al salto. La respuesta siguiente usa un patrón aéreo anunciado.
        if (ultimoAtaque is AtaqueNasalRenato anterior && anterior.Patron == AtaqueNasalRenato.Tipo.Rastrero &&
            Memoria.Elevado && (ataque is AtaqueRafaga || ataque is AtaqueAbanico)) valor *= 1.3f;
        if (amenazas >= 3) valor *= ataque is AtaqueRafaga ? 1.4f : .45f;
        return Mathf.Clamp(valor,.2f,2.5f);
    }

    internal void DetenerCombate()
    {
        StopAllCoroutines();
        Memoria.Reiniciar();
        ultimoAtaque = penultimoAtaque = null;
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
