using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(Rigidbody2D), typeof(CircleCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class EnemigoMenor : MonoBehaviour
{
    public enum TipoAtaque { Cercano, Proyectil, Volador }
    public enum EstadoEnemigo { Entrada, Buscando, Amago, Carga, Recuperacion, PreparandoRafaga, Disparando, Reposicion }
    [Header("Movimiento lateral")]
    [SerializeField] private TipoAtaque tipoAtaque;
    [SerializeField, Min(0f)] private float velocidad = 2.4f;
    [SerializeField, Min(0f)] private float distanciaMinima = 2.8f;
    [SerializeField, Min(0.1f)] private float aceleracion = 9f;
    [Header("Ataque")]
    [SerializeField, Min(0.1f)] private float distanciaAtaque = 1.3f;
    [SerializeField, Min(0.1f)] private float intervaloAtaque = 1.4f;
    [SerializeField, Min(0.1f)] private float avisoAtaque = 0.45f;
    [SerializeField, Min(0f)] private float esperaTrasAparecer = 0.8f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField] private Bullet proyectilPrefab;
    [Header("Carga melee")]
    [SerializeField, Min(1f)] private float alcanceCarga = 4.5f;
    [SerializeField, Min(1f)] private float velocidadCarga = 7f;
    [SerializeField, Min(0.1f)] private float duracionCarga = 0.32f;
    [Header("Ráfaga ranged")]
    [SerializeField, Range(1, 3)] private int disparosRafaga = 2;
    [SerializeField, Range(1, 5)] private int proyectilesAbanico = 3;
    [SerializeField, Range(0f, 25f)] private float dispersion = 11f;
    [SerializeField, Min(0.1f)] private float intervaloRafaga = 0.28f;
    [SerializeField, Min(0.7f)] private float recargaEvasion = 1.4f;
    [Header("Vuelo (solo tipo Volador)")]
    [Tooltip("Altura sobre Mateo a la que se queda flotando antes de lanzarse en picada.")]
    [SerializeField, Min(1f)] private float alturaVuelo = 3.6f;
    [Tooltip("Distancia hacia el lado: así queda en diagonal respecto a Mateo.")]
    [SerializeField, Min(1f)] private float separacionVuelo = 3.4f;
    [SerializeField, Min(1f)] private float velocidadPicada = 9f;
    [SerializeField, Tooltip("Variante morada: conserva la ráfaga de proyectiles mientras vuela.")]
    private bool proyectilesEnVuelo;
    [SerializeField, Tooltip("Área de respaldo para apariciones sin DirectorOleadas. Con director se usa el suelo real de la arena.")]
    private Rect areaVuelo = new Rect(-12.25f, -3.7f, 24.5f, 8.2f);
    [SerializeField, Min(0f)] private float margenVisualVuelo = .2f;
    [Header("Decisiones de los Cell Juniors voladores")]
    [SerializeField, Range(.3f,1.5f)] private float intervaloDecisionVuelo = .75f;
    [SerializeField, Range(1f,3f)] private float separacionCompaneros = 1.8f;
    [SerializeField, Range(0f,.3f)] private float anticipacionVuelo = .16f;
    [SerializeField, Range(.2f,.8f)] private float pausaEntreCells = .35f;
    private Vector2 puntoVueloTactico;
    private float siguienteDecisionVuelo, cederAtaqueHasta;
    private Collider2D colisionJugador;
    private Rigidbody2D movimientoJugador;

    private Health vida, jugador;
    internal SegundaFaseRenato JefeDeRefuerzo { get; set; }
    private Rigidbody2D cuerpo;
    private CircleCollider2D colision;
    private SpriteRenderer imagen;
    private Transform visual;
    private PresentacionEnemigoMenor presentacion;
    private Color colorBase;
    private float siguienteAtaque, velocidadX, flashHasta, reubicarHasta, revisarAmenaza;
    private float siguienteEvasion;
    private float direccionCarga, direccionReubicar;
    private float limiteIzquierdo = float.NegativeInfinity, limiteDerecho = float.PositiveInfinity;
    private bool eliminado, golpeAplicado;
    private Vector2 objetivoAtaque;
    private float ladoVuelo = 1f;
    private Rect arenaVuelo;
    private bool picadaInterrumpida;
    private ContactFilter2D filtroVuelo;
    private readonly List<RaycastHit2D> impactosVuelo = new List<RaycastHit2D>();
    private Vector2 velocidadVuelo, direccionPicada;
    private RecogibleCombate recompensaPrefab;
    private float probabilidadRecompensa;
    private RecompensasCombate recompensas;
    private static readonly HashSet<EnemigoMenor> presentes = new HashSet<EnemigoMenor>();
    public EstadoEnemigo EstadoActual { get; private set; }
    public bool PreparandoAtaque => EstadoActual == EstadoEnemigo.Amago || EstadoActual == EstadoEnemigo.PreparandoRafaga;
    public bool Entrando => EstadoActual == EstadoEnemigo.Entrada;
    public TipoAtaque Tipo => tipoAtaque;
    public float VelocidadHorizontal => velocidadX;
    internal Vector2 VelocidadVueloActual => velocidadVuelo;
    public Health Vida => vida;
    public Transform ObjetivoVisual => jugador != null ? jugador.transform : null;
    public Vector2 PuntoApuntado => objetivoAtaque;
    public float SentidoCarga => direccionCarga;
    public event Action<EnemigoMenor> Eliminado;
    public event Action<EnemigoMenor> Retirado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarRegistro() => presentes.Clear();
    private void OnEnable() => presentes.Add(this);
    private void Awake()
    {
        vida = GetComponent<Health>(); cuerpo = GetComponent<Rigidbody2D>(); colision = GetComponent<CircleCollider2D>();
        arenaVuelo = areaVuelo;
        var original = GetComponent<SpriteRenderer>();
        colorBase = original.color;
        presentacion = GetComponent<PresentacionEnemigoMenor>();
        if (presentacion != null)
        {
            visual = presentacion.VisualEntrada;
            imagen = presentacion.Imagen;
            presentacion.Vincular(this, vida);
        }
        else
        {
            var go = new GameObject("Visual enemigo");
            visual = go.transform; visual.SetParent(transform, false);
            imagen = go.AddComponent<SpriteRenderer>();
            imagen.sprite = original.sprite != null ? original.sprite : FeedbackCombate.Punto;
            imagen.sharedMaterial = original.sharedMaterial;
            imagen.sortingLayerID = original.sortingLayerID; imagen.sortingOrder = original.sortingOrder;
            imagen.color = colorBase;
        }
        original.enabled = false;
        vida.OnMuerte += AlMorir;
        vida.OnDanioRecibido += AlRecibirDanio;
    }
    private void OnDisable()
    {
        presentes.Remove(this); StopAllCoroutines(); velocidadX = 0;
        if (tipoAtaque == TipoAtaque.Volador && cuerpo != null)
        {
            cuerpo.linearVelocity = Vector2.zero;
            velocidadVuelo = Vector2.zero;
        }
        if (imagen != null) imagen.color = presentacion != null ? Color.white : colorBase;
    }
    private void OnDestroy()
    {
        if (vida != null) { vida.OnMuerte -= AlMorir; vida.OnDanioRecibido -= AlRecibirDanio; }
        Retirado?.Invoke(this);
    }
    public void Configurar(Health objetivo) => Configurar(objetivo, float.NegativeInfinity, float.PositiveInfinity);
    public void Configurar(Health objetivo, float izquierda, float derecha)
    {
        jugador = objetivo; limiteIzquierdo = izquierda; limiteDerecho = derecha;
        colisionJugador = jugador != null ? jugador.GetComponent<Collider2D>() : null;
        movimientoJugador = jugador != null ? jugador.GetComponent<Rigidbody2D>() : null;
        if (tipoAtaque == TipoAtaque.Volador)
        {
            var director = FindFirstObjectByType<DirectorOleadas>();
            arenaVuelo = director != null && director.gameObject.scene == gameObject.scene ? director.AreaVuelo : areaVuelo;
            arenaVuelo.xMin = Mathf.Max(arenaVuelo.xMin, izquierda);
            arenaVuelo.xMax = Mathf.Min(arenaVuelo.xMax, derecha);
            filtroVuelo.SetLayerMask(LayerMask.GetMask("Ground"));
            filtroVuelo.useTriggers = false;
            cuerpo.bodyType = RigidbodyType2D.Kinematic;
            cuerpo.gravityScale = 0f;
            cuerpo.constraints = RigidbodyConstraints2D.FreezeRotation;
            cuerpo.linearVelocity = Vector2.zero;
            if (jugador != null) ladoVuelo = transform.position.x < jugador.transform.position.x ? -1f : 1f;
            MantenerDentroDeArena();
            puntoVueloTactico = LimitarVuelo(cuerpo.position);
            siguienteDecisionVuelo = 0f;
            cederAtaqueHasta = 0f;
        }
        siguienteAtaque = Time.time + esperaTrasAparecer + UnityEngine.Random.Range(0f, 0.2f);
        StartCoroutine(Entrada());
    }
    public void ConfigurarRecompensa(RecogibleCombate prefab, float probabilidad, RecompensasCombate propietario = null)
    {
        recompensaPrefab = prefab; probabilidadRecompensa = Mathf.Clamp01(probabilidad); recompensas = propietario;
    }
    private IEnumerator Entrada()
    {
        EstadoActual = EstadoEnemigo.Entrada;
        colision.enabled = false; vida.Invulnerable = true;
        float tiempo = 0;
        while (tiempo < 0.38f)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / 0.38f);
            // Overshoot visual; la colisión conserva su tamaño durante todo el efecto.
            float escala = 1f + 2.70158f * Mathf.Pow(t - 1f, 3) + 1.70158f * Mathf.Pow(t - 1f, 2);
            visual.localScale = Vector3.one * Mathf.Max(0.05f, escala);
            visual.localPosition = Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f;
            yield return null;
        }
        visual.localScale = Vector3.one; visual.localPosition = Vector3.zero;
        if (jugador == null || jugador.VidaActual <= 0 && !jugador.MuerteTemporal) yield break;
        colision.enabled = true; vida.Invulnerable = false; EstadoActual = EstadoEnemigo.Buscando;
    }
    private bool PuedeActuar => jugador != null && (jugador.VidaActual > 0 || jugador.MuerteTemporal) && vida.VidaActual > 0 && !eliminado;
    private void FixedUpdate()
    {
        if (tipoAtaque == TipoAtaque.Volador)
        {
            MantenerDentroDeArena();
            if (PuedeActuar && !SesionJuego.EnPausa && !Entrando) Volar();
            return;
        }
        if (!PuedeActuar || SesionJuego.EnPausa || Entrando) return;
        float direccion = 0f;
        float dx = jugador.transform.position.x - cuerpo.position.x;
        if (EstadoActual == EstadoEnemigo.Carga)
        {
            Mover(direccionCarga * velocidadCarga * Time.fixedDeltaTime, false);
            Vector2 delta = jugador.transform.position - transform.position;
            if (!golpeAplicado && delta.magnitude <= distanciaAtaque &&
                delta.x * direccionCarga >= -0.3f && TieneLineaLibre(jugador.transform.position))
            { golpeAplicado = true; jugador.RecibirDanio(danio); }
            return;
        }
        if (EstadoActual == EstadoEnemigo.Amago) return;
        else if (EstadoActual == EstadoEnemigo.Reposicion) direccion = direccionReubicar * 1.45f;
        else if (EstadoActual == EstadoEnemigo.Buscando)
        {
            if (tipoAtaque == TipoAtaque.Cercano)
                direccion = Mathf.Abs(dx) > distanciaAtaque * 0.85f ? Mathf.Sign(dx) : 0f;
            else if (Mathf.Abs(dx) < distanciaMinima + 0.4f) direccion = -Mathf.Sign(dx);
            else if (Mathf.Abs(dx) > distanciaAtaque * 0.72f) direccion = Mathf.Sign(dx);
        }
        velocidadX = Mathf.MoveTowards(velocidadX, direccion * velocidad, aceleracion * Time.fixedDeltaTime);
        Mover(velocidadX * Time.fixedDeltaTime, true);
    }
    private void Mover(float paso, bool separar)
    {
        if (Mathf.Abs(paso) < 0.0001f) return;
        float x = Mathf.Clamp(cuerpo.position.x + paso, limiteIzquierdo, limiteDerecho);
        if (separar)
            foreach (var otro in presentes)
            {
                if (otro == this || otro == null || otro.vida.VidaActual <= 0 || otro.gameObject.scene != gameObject.scene) continue;
                float distancia = Mathf.Abs(otro.transform.position.x - cuerpo.position.x);
                if (tipoAtaque == TipoAtaque.Cercano && otro.Tipo == TipoAtaque.Proyectil) continue;
                if (Mathf.Abs(otro.transform.position.x - x) < 1.1f &&
                    Mathf.Abs(otro.transform.position.x - x) < distancia) { velocidadX = 0f; return; }
            }
        var pared = Physics2D.CircleCast(cuerpo.position, colision.radius * 0.95f,
            Vector2.right * Mathf.Sign(paso), Mathf.Abs(x - cuerpo.position.x) + 0.05f, LayerMask.GetMask("Ground"));
        if (pared.collider != null && !pared.collider.isTrigger) { velocidadX = 0f; return; }
        cuerpo.MovePosition(new Vector2(x, cuerpo.position.y));
    }
    private void Update()
    {
        if (!PuedeActuar || SesionJuego.EnPausa || Time.timeScale == 0f || Entrando) return;
        if (tipoAtaque == TipoAtaque.Volador &&
            (EstadoActual == EstadoEnemigo.Buscando || EstadoActual == EstadoEnemigo.Recuperacion) &&
            Time.time >= siguienteDecisionVuelo) ElegirPosicionVuelo();
        if (EstadoActual == EstadoEnemigo.Reposicion && Time.time >= reubicarHasta) EstadoActual = EstadoEnemigo.Buscando;
        if ((tipoAtaque == TipoAtaque.Proyectil || tipoAtaque == TipoAtaque.Volador) && EstadoActual == EstadoEnemigo.Buscando &&
            Time.time >= revisarAmenaza && Time.time >= siguienteEvasion)
        {
            revisarAmenaza = Time.time + 0.18f;
            foreach (var bala in Bullet.Activas)
                if (bala != null && bala.gameObject.scene == gameObject.scene && bala.AmenazaA(cuerpo.position))
                {
                    if (tipoAtaque == TipoAtaque.Volador)
                    {
                        ladoVuelo = -ladoVuelo;
                        siguienteDecisionVuelo = 0f;
                        siguienteEvasion = Time.time + Mathf.Max(.7f,recargaEvasion);
                    }
                    else Reposicionar();
                    break;
                }
        }
        if (EstadoActual != EstadoEnemigo.Buscando || Time.time < siguienteAtaque ||
            JefeDeRefuerzo != null && JefeDeRefuerzo.ReservandoLanzamiento) return;
        Vector2 delta = (Vector2)jugador.transform.position - cuerpo.position;
        // La carga apunta una vez y sólo recorre el eje horizontal.
        float recorrido = velocidadCarga * Mathf.Max(0f, duracionCarga - Time.fixedDeltaTime);
        float alcanceHorizontal = Mathf.Sqrt(Mathf.Max(0f, distanciaAtaque * distanciaAtaque - delta.y * delta.y));
        bool enRango = tipoAtaque == TipoAtaque.Volador
            ? Vector2.Distance(cuerpo.position, PuntoDeVuelo) < 1.2f
            : tipoAtaque == TipoAtaque.Cercano
            ? Mathf.Abs(delta.y) < distanciaAtaque && Mathf.Abs(delta.x) <= Mathf.Min(alcanceCarga, recorrido + alcanceHorizontal * .8f)
            : delta.magnitude <= distanciaAtaque;
        if (!enRango ||
            !TieneLineaLibre(jugador.transform.position)) return;
        if (tipoAtaque == TipoAtaque.Volador && !TieneTurnoDeVuelo()) return;
        if ((tipoAtaque == TipoAtaque.Proyectil || proyectilesEnVuelo) && proyectilPrefab == null) return;
        StartCoroutine(tipoAtaque == TipoAtaque.Volador ? (proyectilesEnVuelo ? Rafaga() : Picada())
            : tipoAtaque == TipoAtaque.Cercano ? Cargar() : Rafaga());
    }

    // ---------- Cell Junior volador ----------
    // Flota en diagonal sobre Mateo, avisa y se lanza en picada hacia donde estaba Mateo.
    // Después cruza al otro lado, así hay que apuntar en diagonal hacia ambos lados.
    private Vector2 PuntoDeVuelo => LimitarVuelo(puntoVueloTactico +
        Vector2.up * (Mathf.Sin(Time.time * 3f + GetInstanceID()) * .2f));

    private Vector2 BlancoDeVuelo()
    {
        Vector2 blanco = colisionJugador != null ? (Vector2)colisionJugador.bounds.center : (Vector2)jugador.transform.position;
        if (movimientoJugador != null)
            blanco.x += Mathf.Clamp(movimientoJugador.linearVelocity.x * anticipacionVuelo,-.8f,.8f);
        blanco.x = Mathf.Clamp(blanco.x,arenaVuelo.xMin+.4f,arenaVuelo.xMax-.4f);
        return blanco;
    }

    private void ElegirPosicionVuelo()
    {
        siguienteDecisionVuelo = Time.time + Mathf.Max(.3f,intervaloDecisionVuelo);
        Vector2 blanco = BlancoDeVuelo();
        Vector2 elegida = puntoVueloTactico;
        float mejor = float.PositiveInfinity;
        for (int i = 0; i < 6; i++)
        {
            float lado = i < 3 ? -1f : 1f;
            float altura = alturaVuelo + (i%3-1)*.9f;
            Vector2 punto = LimitarVuelo(blanco + new Vector2(lado*separacionVuelo,altura));
            float coste = (punto-cuerpo.position).sqrMagnitude*.08f;
            if (lado != ladoVuelo) coste += 1.2f;
            if (!TieneLineaLibreDesde(punto,blanco)) coste += 20f;
            if (Vector2.Distance(punto,blanco) < 2.2f) coste += 8f;
            foreach (var otro in presentes)
            {
                if (!ComparteVuelo(otro)) continue;
                float distancia = Vector2.Distance(punto,otro.puntoVueloTactico);
                coste += Mathf.Max(0f,separacionCompaneros*1.5f-distancia)*4f;
            }
            if (coste >= mejor) continue;
            mejor = coste;
            elegida = punto;
        }
        puntoVueloTactico = elegida;
    }

    private bool ComparteVuelo(EnemigoMenor otro) => otro != null && otro != this &&
        otro.isActiveAndEnabled && otro.tipoAtaque == TipoAtaque.Volador && otro.jugador == jugador &&
        otro.gameObject.scene == gameObject.scene && otro.PuedeActuar;

    private bool TieneTurnoDeVuelo()
    {
        if (Time.time < cederAtaqueHasta) return false;
        foreach (var otro in presentes)
        {
            if (!ComparteVuelo(otro)) continue;
            if (!otro.PreparandoAtaque && otro.EstadoActual != EstadoEnemigo.Carga &&
                otro.EstadoActual != EstadoEnemigo.Disparando) continue;
            cederAtaqueHasta = Time.time + pausaEntreCells;
            return false;
        }
        return true;
    }

    private Vector2 SepararVuelo()
    {
        Vector2 separacion = Vector2.zero;
        foreach (var otro in presentes)
        {
            if (!ComparteVuelo(otro)) continue;
            Vector2 delta = cuerpo.position-otro.cuerpo.position;
            float distancia = delta.magnitude;
            if (distancia >= separacionCompaneros) continue;
            Vector2 rumbo = distancia > .01f ? delta/distancia : Vector2.right*(GetInstanceID() < otro.GetInstanceID() ? -1f : 1f);
            separacion += rumbo*(separacionCompaneros-distancia)*2f;
        }
        return separacion;
    }

    private bool TieneLineaLibreDesde(Vector2 origen, Vector2 destino) =>
        Physics2D.Linecast(origen,destino,filtroVuelo,impactosVuelo) == 0;

    private float RadioVuelo => colision.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y));

    private Vector2 LimitarVuelo(Vector2 punto)
    {
        // Incluye la silueta y el margen de aleteo, además del radio de la hitbox.
        Bounds grafico = imagen.bounds;
        Vector2 centro = transform.position;
        Vector2 desplazamiento = transform.TransformVector(colision.offset);
        float izquierda = Mathf.Max(RadioVuelo - desplazamiento.x, centro.x - grafico.min.x + margenVisualVuelo);
        float derecha = Mathf.Max(RadioVuelo + desplazamiento.x, grafico.max.x - centro.x + margenVisualVuelo);
        float abajo = Mathf.Max(RadioVuelo - desplazamiento.y, centro.y - grafico.min.y + margenVisualVuelo);
        float arriba = Mathf.Max(RadioVuelo + desplazamiento.y, grafico.max.y - centro.y + margenVisualVuelo);
        float minX = Mathf.Min(arenaVuelo.xMin + izquierda, arenaVuelo.center.x);
        float maxX = Mathf.Max(arenaVuelo.xMax - derecha, arenaVuelo.center.x);
        float minY = Mathf.Min(arenaVuelo.yMin + abajo, arenaVuelo.center.y);
        float maxY = Mathf.Max(arenaVuelo.yMax - arriba, arenaVuelo.center.y);
        return new Vector2(Mathf.Clamp(punto.x, minX, maxX), Mathf.Clamp(punto.y, minY, maxY));
    }

    private void MantenerDentroDeArena()
    {
        Vector2 corregida = LimitarVuelo(cuerpo.position);
        if (corregida != cuerpo.position) cuerpo.position = corregida;
    }

    private Vector2 MoverVuelo(Vector2 paso)
    {
        Vector2 posicion = cuerpo.position;
        Vector2 restante = paso;
        for (int intento = 0; intento < 2 && restante.sqrMagnitude > .000001f; intento++)
        {
            Vector2 centro = posicion + (Vector2)transform.TransformVector(colision.offset);
            // Incluye la tolerancia de contacto usada por el motor al rodear esquinas.
            Physics2D.CircleCast(centro, RadioVuelo + Physics2D.defaultContactOffset, restante.normalized,
                filtroVuelo, impactosVuelo, restante.magnitude + .02f);
            RaycastHit2D cercano = default;
            foreach (var impacto in impactosVuelo)
                if (cercano.collider == null || impacto.distance < cercano.distance) cercano = impacto;
            if (cercano.collider == null) { posicion += restante; break; }
            picadaInterrumpida = true;
            Vector2 recorrido = restante.normalized * Mathf.Max(0f, cercano.distance - .02f);
            posicion += recorrido;
            restante -= recorrido;
            restante -= cercano.normal * Mathf.Min(0f, Vector2.Dot(restante, cercano.normal));
            velocidadVuelo -= cercano.normal * Mathf.Min(0f, Vector2.Dot(velocidadVuelo, cercano.normal));
            if (Mathf.Abs(cercano.normal.x) > .5f &&
                (EstadoActual == EstadoEnemigo.Buscando || EstadoActual == EstadoEnemigo.Recuperacion))
                velocidadVuelo.y = Mathf.Max(velocidadVuelo.y, velocidad);
        }
        return LimitarVuelo(posicion);
    }

    private void Volar()
    {
        float dt = Time.fixedDeltaTime;
        if (EstadoActual == EstadoEnemigo.Carga)
        {
            velocidadVuelo = direccionPicada * velocidadPicada;
            Vector2 delta = (Vector2)jugador.transform.position - cuerpo.position;
            if (!golpeAplicado && delta.magnitude <= distanciaAtaque && TieneLineaLibre(jugador.transform.position))
            { golpeAplicado = true; jugador.RecibirDanio(danio); }
        }
        else if (EstadoActual == EstadoEnemigo.Amago || EstadoActual == EstadoEnemigo.PreparandoRafaga || EstadoActual == EstadoEnemigo.Disparando)
            velocidadVuelo = Vector2.MoveTowards(velocidadVuelo, Vector2.zero, aceleracion * dt);
        else
        {
            Vector2 deseada = Vector2.ClampMagnitude((PuntoDeVuelo - cuerpo.position) * 2f + SepararVuelo(), velocidad * 1.8f);
            velocidadVuelo = Vector2.MoveTowards(velocidadVuelo, deseada, aceleracion * dt);
        }
        Vector2 siguiente = cuerpo.position + velocidadVuelo * dt;
        Vector2 limitada = LimitarVuelo(siguiente);
        if (limitada != siguiente)
        {
            picadaInterrumpida = true;
            if (limitada.x != siguiente.x) velocidadVuelo.x = 0f;
            if (limitada.y != siguiente.y) velocidadVuelo.y = 0f;
        }
        Vector2 destino = MoverVuelo(limitada - cuerpo.position);
        velocidadX = (destino.x - cuerpo.position.x) / dt;
        cuerpo.MovePosition(destino);
    }

    private IEnumerator Picada()
    {
        EstadoActual = EstadoEnemigo.Amago; golpeAplicado = false;
        objetivoAtaque = LimitarVuelo(BlancoDeVuelo());
        direccionCarga = objetivoAtaque.x >= cuerpo.position.x ? 1f : -1f;
        yield return new WaitForSeconds(Mathf.Max(0.5f, avisoAtaque));
        if (!PuedeActuar) yield break;
        // Apunta a donde estaba Mateo al empezar el aviso: si se mueve a tiempo, la esquiva.
        direccionPicada = (objetivoAtaque - cuerpo.position).normalized;
        picadaInterrumpida = false;
        EstadoActual = EstadoEnemigo.Carga;
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.CellCarga, .32f);
        float recorrido = Vector2.Distance(cuerpo.position, objetivoAtaque) + 1.5f;
        float duracion = Mathf.Min(1.2f, recorrido / velocidadPicada);
        for (float tiempo = 0f; tiempo < duracion && !picadaInterrumpida; tiempo += Time.deltaTime)
            yield return null;
        EstadoActual = EstadoEnemigo.Recuperacion;
        ladoVuelo = -ladoVuelo;
        siguienteDecisionVuelo = 0f;
        yield return new WaitForSeconds(0.4f);
        siguienteAtaque = Time.time + intervaloAtaque;
        EstadoActual = EstadoEnemigo.Buscando;
    }
    private IEnumerator Cargar()
    {
        EstadoActual = EstadoEnemigo.Amago; golpeAplicado = false; velocidadX = 0f;
        objetivoAtaque = jugador.transform.position;
        direccionCarga = objetivoAtaque.x >= cuerpo.position.x ? 1f : -1f;
        yield return new WaitForSeconds(Mathf.Max(0.45f, avisoAtaque));
        if (!PuedeActuar) yield break;
        velocidadX = 0f; EstadoActual = EstadoEnemigo.Carga;
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.CellCarga, .32f);
        yield return new WaitForSeconds(duracionCarga);
        EstadoActual = EstadoEnemigo.Recuperacion;
        yield return new WaitForSeconds(0.55f);
        siguienteAtaque = Time.time + intervaloAtaque * 0.65f;
        EstadoActual = EstadoEnemigo.Buscando;
    }
    private IEnumerator Rafaga()
    {
        EstadoActual = EstadoEnemigo.PreparandoRafaga;
        if(gameObject.scene.name=="Level1_Renato")VisualProyectilNeon.Destello(transform.position,2,.45f);
        objetivoAtaque = tipoAtaque == TipoAtaque.Volador ? BlancoDeVuelo() : (Vector2)jugador.transform.position;
        yield return new WaitForSeconds(Mathf.Max(0.55f, avisoAtaque));
        if (!PuedeActuar) yield break;
        EstadoActual = EstadoEnemigo.Disparando;
        Vector2 direccion = objetivoAtaque - (Vector2)transform.position;
        if (direccion.sqrMagnitude > 0.01f && TieneLineaLibre(objetivoAtaque))
            for (int ronda = 0; ronda < disparosRafaga; ronda++)
            {
                if (!PuedeActuar) yield break;
                for (int i = 0; i < proyectilesAbanico; i++)
                {
                    float angulo = (i - (proyectilesAbanico - 1) * 0.5f) * dispersion;
                    Vector2 vector = Quaternion.Euler(0, 0, angulo) * direccion.normalized;
                    var bala = Instantiate(proyectilPrefab, transform.position + (Vector3)(vector * 0.7f), Quaternion.identity);
                    bala.Disparar(vector);
                    if(gameObject.scene.name=="Level1_Renato")VisualProyectilNeon.Destello(bala.transform.position,2,.3f);
                }
                flashHasta = Time.time + 0.08f;
                BancoAudioTorneo.Reproducir(BancoAudioTorneo.CellDisparo, .30f);
                if (presentacion != null) presentacion.PulsoDisparo(direccion.normalized);
                if (ronda < disparosRafaga - 1) yield return new WaitForSeconds(intervaloRafaga);
            }
        siguienteAtaque = Time.time + intervaloAtaque;
        if (tipoAtaque == TipoAtaque.Volador)
        {
            ladoVuelo = -ladoVuelo;
            siguienteDecisionVuelo = 0f;
            EstadoActual = EstadoEnemigo.Recuperacion;
            yield return new WaitForSeconds(.4f);
            EstadoActual = EstadoEnemigo.Buscando;
        }
        else Reposicionar();
    }
    private void Reposicionar()
    {
        float lejos = cuerpo.position.x >= jugador.transform.position.x ? 1f : -1f;
        if (cuerpo.position.x + lejos * 1.5f > limiteDerecho || cuerpo.position.x + lejos * 1.5f < limiteIzquierdo) lejos = -lejos;
        direccionReubicar = lejos; reubicarHasta = Time.time + 0.65f;
        siguienteEvasion = Time.time + Mathf.Max(0.7f, recargaEvasion);
        EstadoActual = EstadoEnemigo.Reposicion;
    }
    private void LateUpdate()
    {
        if (presentacion != null || visual == null || Entrando || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        Color tinte = PreparandoAtaque ? Color.Lerp(colorBase, Color.white, 0.55f + 0.2f * Mathf.Sin(Time.time * 18f)) : colorBase;
        imagen.color = Time.time < flashHasta ? Color.white : tinte;
        Vector3 escala = Vector3.one;
        if (EstadoActual == EstadoEnemigo.Amago) escala = new Vector3(0.8f, 1.18f, 1);
        else if (EstadoActual == EstadoEnemigo.Carga) escala = new Vector3(1.3f, 0.78f, 1);
        else if (EstadoActual == EstadoEnemigo.PreparandoRafaga) escala = new Vector3(1.1f, 0.9f, 1);
        visual.localScale = Vector3.Lerp(visual.localScale, escala, 18f * Time.deltaTime);
        visual.localPosition = Vector3.up * (Mathf.Abs(velocidadX) > 0.2f ? Mathf.Abs(Mathf.Sin(Time.time * 11f)) * 0.09f : 0f);
    }
    private void AlRecibirDanio()
    {
        if (tipoAtaque == TipoAtaque.Proyectil && EstadoActual == EstadoEnemigo.Buscando &&
            jugador != null && Time.time >= siguienteEvasion) Reposicionar();
    }
    private void AlMorir()
    {
        if (eliminado) return;
        eliminado = true; StopAllCoroutines();
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.CellMuerte, .38f);
        if (presentacion != null) presentacion.MostrarDerrota();
        if (recompensas != null) recompensas.IntentarCrear(recompensaPrefab, probabilidadRecompensa, transform.position);
        Eliminado?.Invoke(this); gameObject.SetActive(false); Destroy(gameObject);
    }
    private bool TieneLineaLibre(Vector2 destino)
    {
        if (tipoAtaque == TipoAtaque.Volador) return TieneLineaLibreDesde(cuerpo.position,destino);
        var impacto = Physics2D.Linecast(transform.position, destino, LayerMask.GetMask("Ground"));
        return impacto.collider == null || impacto.collider.isTrigger;
    }
}
