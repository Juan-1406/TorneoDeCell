using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SegundaFaseRenato : MonoBehaviour
{
    private enum Etapa { Primera, Transformacion, Segunda, Despedida, Victoria, Interrumpida }
    internal const string InstruccionFaseDorada = "Devuelve los mocos gigantes con parry.";

    private static readonly string[] Despedida =
    {
        "¿En serio perdí?",
        "Ni con todo ese poder pude ganarte…",
        "Está bien, ganaste. Déjame tomar aire."
    };

    [Header("Transformación")]
    [SerializeField, Min(3f)] private float duracionTransformacion = 4.4f;
    [SerializeField] private Sprite retratoDorado;
    [SerializeField] private Sprite retratoAbatido;
    [Header("Fase 2")]
    [SerializeField, Min(1)] private int vidaTransformado = 375;
    [SerializeField] private Bullet proyectil;
    [SerializeField, Min(1f)] private float rapidezProyectil = 7f;
    [SerializeField, Min(1)] private int danioDevuelto = 75;
    [SerializeField, Min(1)] private int danioEnemigos = 12;
    [SerializeField, Min(0)] private int maximoRefuerzos = 2;
    [SerializeField, Min(0.2f)] private float intervaloRefuerzos = 5f;
    [Header("Patrones de la segunda barra")]
    [SerializeField, Range(1.5f,3f)] private float intervaloGigantes=1.8f;
    [SerializeField, Range(.15f,.6f)] private float duracionTraslado=.25f;
    [SerializeField, Range(.35f,1f)] private float avisoGigante=.5f;
    internal enum Trayectoria { Directa, Diagonal, Globo, Guiado, Saltarin, Pendulo, Superestornudo, Nube, Emergencia }
    [System.Serializable]
    private class PatronGigante
    {
        public Trayectoria trayectoria;
        [Min(0f)] public float peso;
        [Min(0f)] public float recarga;
        [Min(.3f)] public float preparacion = .5f;
        [Min(.2f)] public float recuperacion = .3f;
        [Range(.5f, 1.65f)] public float velocidad = 1f;
        [System.NonSerialized] public float disponible;
        public PatronGigante(Trayectoria tipo, float probabilidad, float descanso)
        { trayectoria = tipo; peso = probabilidad; recarga = descanso; }
    }

    [SerializeField] private PatronGigante[] repertorio = {
        new PatronGigante(Trayectoria.Directa, 1.2f, 1.5f),
        new PatronGigante(Trayectoria.Diagonal, 1f, 2.5f),
        new PatronGigante(Trayectoria.Globo, .85f, 3.6f)
    };
    [SerializeField, Range(.5f, 3f)] private float alturaGlobo = 1.8f;
    [SerializeField, Range(.45f, 1f)] private float vueloMinimo = .58f;
    [SerializeField, Range(0f, .25f)] private float variacionRitmo = .13f;
    [Header("Contacto del gigante (unidades de cancha)")]
    [SerializeField, Range(.65f, 1f)] private float escalaNucleo = .92f;
    [SerializeField, Range(.05f, .5f)] private float margenParry = .28f;
    [SerializeField] private bool visualizarContactos;
    internal bool VerContactos => visualizarContactos;
    internal float EscalaDanioGigante => escalaNucleo;
    internal float MargenDefensa => margenParry;
    internal Collider2D CuerpoMateo { get; private set; }
    internal Health VidaMateo => jugador;
    internal Vector2 CentroVulnerable => hitbox.bounds.center;
    internal bool ReservandoLanzamiento { get; private set; }
    [SerializeField, Range(.15f, .65f)] private float seguimiento = .38f;
    [SerializeField, Range(20f, 130f)] private float gradosGuiado = 75f;
    [SerializeField, Range(.15f, 1f)] private float amplitudPendulo = .54f;
    [SerializeField, Range(.45f, 1.5f)] private float periodoPendulo = .95f;
    [SerializeField, Range(1, 3)] private int rebotesGigante = 2;
    internal float Guiado => seguimiento;
    internal float GiroGuiado => gradosGuiado;
    internal float AmplitudPendulo => amplitudPendulo;
    internal float PeriodoPendulo => periodoPendulo;
    internal int RebotesGigante => rebotesGigante;
    private PatronGigante ultimoPatron;
    private PatronGigante penultimoPatron;
    [SerializeField, Range(0f, 1f)] private float influenciaContexto = .8f;
    private LineRenderer marcaPendiente;
    private SpriteRenderer invitado, cargaGigante;
    private Animator aleteo;
    internal Bounds Cancha { get; private set; }
    private bool morado;
    private AtaqueMocoGiganteRenato gigante;
    private EfectosRenatoFinal efectos;
    private AtaqueExterno trasladoRafaga;
    public string PatronActual { get; private set; }
    public int PatronesCompletados { get; private set; }

    [Header("Presion de la segunda barra")]
    [SerializeField, Range(.65f,1f)] private float factorIntervalo = .8f;
    [SerializeField, Range(0f,.3f)] private float anticipacionHorizontal = .16f;
    [SerializeField, Range(0f,1f)] private float influenciaHabitos = .75f;
    [Header("Cells expulsados y continuidad")]
    [SerializeField, Range(1,6)] private int maximoAtaquesEntreCells = 2;
    [SerializeField, Range(1,3)] private int lanzamientosPorPosicion = 2;
    [SerializeField, Range(.12f,.4f)] private float ventanaRefuerzos = .2f;
    private int ataquesSinCell, lanzamientosEnPosicion;
    private Etapa etapa;
    private DirectorOleadas director;
    private Health jugador;
    private BossController controlador;
    private PresentacionRenato presentacion;
    private Collider2D hitbox;
    private TMP_FontAsset fuente;
    private DialogoRenato dialogo;
    private PlayerShooting disparo;
    private PlayerParry parry;
    private PlayerMovement movimiento;
    private Rigidbody2D cuerpoJugador;
    private PauseManager pausa;
    private bool bloqueado, parryPrevio, movimientoPrevio, simulacionPrevia, pausaPrevia, disparoPrevio;
    private bool rearmarDisparo;
    private Vector3 inicioJugador, inicioRenato;

    internal Health Vida { get; private set; }
    internal bool FueraDePrimeraFase => etapa != Etapa.Primera;
    internal bool CombateTransformado => etapa == Etapa.Segunda;
    internal Sprite RetratoEnSegundaFase => CombateTransformado ? retratoDorado : null;
    internal bool DurantePresentacion => etapa == Etapa.Transformacion || etapa == Etapa.Despedida || etapa == Etapa.Victoria;
    internal bool ConservarAbatido => etapa == Etapa.Victoria;

    internal void Vincular(DirectorOleadas directorOleadas, Health objetivo, TMP_FontAsset fuenteUI)
    {
        if (director != null || objetivo == null) return;
        if (proyectil == null || retratoDorado == null || retratoAbatido == null)
        {
            Debug.LogError("La segunda fase de Renato necesita proyectil y ambos retratos.", this);
            return;
        }

        director = directorOleadas;
        jugador = objetivo;
        CuerpoMateo = objetivo.GetComponent<Collider2D>();
        Cancha = GameObject.Find("Ground").GetComponent<Collider2D>().bounds;
        fuente = fuenteUI;
        Vida = GetComponent<Health>();
        controlador = GetComponent<BossController>();
        presentacion = GetComponent<PresentacionRenato>();
        gigante = GetComponent<AtaqueMocoGiganteRenato>();
        efectos = GetComponent<EfectosRenatoFinal>();
        trasladoRafaga = GetComponentInChildren<AtaqueExterno>();
        hitbox = GetComponent<Collider2D>();
        disparo = jugador.GetComponent<PlayerShooting>();
        parry = jugador.GetComponent<PlayerParry>();
        movimiento = jugador.GetComponent<PlayerMovement>();
        cuerpoJugador = jugador.GetComponent<Rigidbody2D>();
        inicioJugador = jugador.transform.position;
        inicioRenato = transform.position;
        Vida.AplazarMuerte = AplazarDerrota;
        jugador.OnMuerte += Interrumpir;
    }

    private void OnDisable()
    {
        if (Vida != null && Vida.AplazarMuerte == AplazarDerrota) Vida.AplazarMuerte = null;
        if (jugador != null) jugador.OnMuerte -= Interrumpir;
        StopAllCoroutines();
        CancelarAtaques();
        dialogo?.Destruir();
        if (bloqueado) DevolverControl();
    }

    private bool AplazarDerrota()
    {
        if (etapa == Etapa.Primera)
        {
            GetComponent<VocesCombateJefe>()?.Detener();
            SesionJuego.ActivarPuntoControlRenato(gameObject.scene.name);
            etapa = Etapa.Transformacion;
            controlador.DetenerCombate();
            director.LimpiarProyectiles();
            hitbox.enabled = false;
            BloquearJugador();
            StartCoroutine(Transformar());
        }
        else if (etapa == Etapa.Segunda)
        {
            GetComponent<VocesCombateJefe>()?.Detener();
            etapa = Etapa.Despedida;
            StopAllCoroutines();
            CancelarAtaques();
            director.CerrarCombateRenato();
            hitbox.enabled = false;
            BloquearJugador();
            StartCoroutine(Despedirse());
        }
        return true;
    }

    private IEnumerator Transformar()
    {
        if (SesionJuego.CinematicaVista(gameObject.scene.name, "renato.transformacion"))
        {
            IniciarSegundaFase();
            DevolverControl();
            yield return CombatirTransformado();
            yield break;
        }
        SesionJuego.RegistrarCinematica(gameObject.scene.name, "renato.transformacion");
        yield return CinematicaRenato.EsperarApoyo(jugador, () => bloqueado);
        if (!bloqueado) yield break;
        if (cuerpoJugador != null) cuerpoJugador.simulated = false;
        dialogo ??= new DialogoRenato(this, fuente);
        director.OcultarObjetivo();
        dialogo.Abrir(retratoDorado, false, "¡La pelea sigue!", InstruccionFaseDorada);
        presentacion.Transformarse(duracionTransformacion);
        bool suenaVoz = GetComponent<VocesCombateJefe>()?.ReproducirEscena(MomentoVozJefe.Transformacion) == true;
        efectos?.Transicion(suenaVoz);
        float lectura = Mathf.Min(3.4f, duracionTransformacion);
        yield return new WaitForSeconds(lectura);
        dialogo.Cerrar();
        yield return new WaitForSeconds(duracionTransformacion - lectura);
        IniciarSegundaFase();
        DevolverControl();
        yield return CombatirTransformado();
    }

    internal bool RestaurarPuntoControl()
    {
        if (director == null || !SesionJuego.TienePuntoControlRenato(gameObject.scene.name)) return false;
        IniciarSegundaFase();
        StartCoroutine(CombatirTransformado());
        return true;
    }

    private void IniciarSegundaFase()
    {
        etapa = Etapa.Segunda;
        controlador.DetenerCombate();
        ultimoPatron = penultimoPatron = null;
        ataquesSinCell = lanzamientosEnPosicion = 0;
        if (repertorio != null)
            foreach (var patron in repertorio)
                if (patron != null) patron.disponible = 0f;
        // La recarga elimina enemigos, proyectiles, recogibles y efectos del intento anterior.
        // La primera entrada usa las mismas posiciones de escena que los reintentos.
        director.LimpiarProyectiles();
        transform.position = inicioRenato;
        jugador.transform.position = CinematicaRenato.PosicionApoyada(jugador, inicioJugador);
        if (cuerpoJugador != null)
        {
            cuerpoJugador.position = jugador.transform.position;
            cuerpoJugador.linearVelocity = Vector2.zero;
            cuerpoJugador.angularVelocity = 0f;
        }
        Vida.IniciarEtapa(vidaTransformado);
        Vida.Invulnerable = true;
        hitbox.enabled = true;
        director.ObjetivoFaseDorada();
        presentacion.ReposoDorado();
        efectos?.SegundaFase();
        director.IniciarRefuerzosRenato(maximoRefuerzos, intervaloRefuerzos);
    }

    private IEnumerator CombatirTransformado()
    {
        yield return new WaitForSeconds(.85f);
        var mover = GetComponent<SeguirCamaraX>();
        while (CombateTransformado && jugador != null &&
               (jugador.VidaActual > 0 || jugador.MuerteTemporal || ConfiguracionCooperativo.HayOtroJugadorVivo(jugador)))
        {
            if (!jugador.gameObject.activeInHierarchy || jugador.VidaActual <= 0)
            {
                Health activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
                if (activo != null && activo != jugador)
                {
                    ActualizarJugadorCooperativo();
                }
            }
            var patron = ElegirPatron();
            if (patron == null) { yield return null; continue; }
            penultimoPatron = ultimoPatron;
            ultimoPatron = patron;
            PatronActual = patron.trayectoria.ToString();
            float inicio = Time.time;
            float distancia = patron.trayectoria == Trayectoria.Diagonal ? Random.Range(4.5f, 6.7f) : Random.Range(7f, 13f);
            Vector2 posicionLeida = controlador.AnticiparObjetivo(CuerpoMateo.bounds.center,.2f,.8f);
            float separacionActual = Mathf.Abs(posicionLeida.x-transform.position.x);
            if (lanzamientosEnPosicion >= lanzamientosPorPosicion || separacionActual < 4.5f || separacionActual > 11f ||
                patron.trayectoria == Trayectoria.Diagonal)
            {
                Vector2 destino = mover.DestinoDeLanzamiento(posicionLeida.x, distancia);
                yield return mover.TrasladoRapido(destino, Vector2.Distance(transform.position, destino) / duracionTraslado);
                lanzamientosEnPosicion = 0;
            }
            ReservandoLanzamiento = true;
            // Un refuerzo que ya anunció un ataque conserva tiempo para acabarlo.
            while (director.RefuerzoComprometido) yield return null;

            Vector2 blanco = controlador.AnticiparObjetivo(CuerpoMateo.bounds.center,anticipacionHorizontal,1f);
            var tipo = patron.trayectoria;
            float aviso = Mathf.Max(.32f, patron.preparacion * avisoGigante / .5f * Random.Range(1f - variacionRitmo, 1f + variacionRitmo));
            if (tipo == Trayectoria.Globo)
            {
                blanco.y = Cancha.max.y + .48f;
                marcaPendiente = EfectoBaba.Advertir(new Vector2(blanco.x, Cancha.max.y + .035f), .85f, efectos.MaterialParticulas);
                presentacion.PrepararMocoGigante(blanco.x);
                yield return new WaitForSeconds(.18f);
            }
            bool emergencia = tipo == Trayectoria.Emergencia;
            if (emergencia) yield return AproximarCell(blanco.x);
            bool superestornudo = tipo == Trayectoria.Superestornudo;
            bool gesto = emergencia || superestornudo;
            string clip = emergencia ? (morado ? "AtascoMorado" : "AtascoRojo") : "SuperEstornudo";
            float contacto = emergencia ? .94f : .74f;
            if (gesto) presentacion.GestoNasal(clip, blanco.x);
            else presentacion.PrepararDisparoDorado(blanco.x);
            if (!gesto) contacto = PresentacionRenato.InstanteDisparoDorado;
            presentacion.Animador.speed = contacto / aviso;
            efectos?.Preparar(escupitajo: superestornudo);
            var arte = RecursosRenatoFinal.Cargar();
            yield return presentacion.EsperarSalida(gesto ? clip : "RenatoDoradoDisparo", contacto, gesto ? efectos : null,
                gesto ? null : (System.Action<float>)(t => MostrarCarga(patron, arte, blanco, t)));
            if (cargaGigante != null) cargaGigante.enabled = false;
            presentacion.SincronizarPuntoDisparo();
            Vector2 nariz = presentacion.OrigenDisparo;
            if (tipo == Trayectoria.Guiado) blanco = CuerpoMateo.bounds.center;
            Vector2 salida = CalcularSalida(patron, blanco - nariz, out float vuelo, out float caida);
            var bala = Instantiate(proyectil, nariz, Quaternion.identity);
            bala.DispararEnergia(this, salida, salida.magnitude, danioDevuelto, danioEnemigos, 0f);
            var moco = bala.GetComponent<ProyectilRenato>();
            moco.ConfigurarGigante();
            moco.ConfigurarVuelo(tipo, caida, marcaPendiente, morado);
            marcaPendiente = null;
            efectos?.Lanzar(nariz, salida, potente: true, escupitajo: superestornudo);
            if (gesto) efectos?.Estornudar(nariz, salida, sonidoImpacto: emergencia);
            presentacion.PulsoDisparo(false);
            presentacion.Animador.speed = 1f;
            PatronesCompletados++;
            lanzamientosEnPosicion++;
            ataquesSinCell = emergencia ? 0 : ataquesSinCell + 1;
            patron.disponible = Time.time + patron.recarga;
            float recuperacion = patron.recuperacion;
            if (gesto)
            {
                var estado = presentacion.Animador.GetCurrentAnimatorStateInfo(0);
                if (estado.IsName(clip))
                    recuperacion = Mathf.Max(recuperacion, estado.length * (1f - Mathf.Clamp01(estado.normalizedTime)));
            }
            yield return new WaitForSeconds(recuperacion);
            presentacion.ReposoDorado();
            // Protege el cruce por Mateo y deja al lanzador en su sitio para la devolución.
            yield return new WaitForSeconds(Mathf.Max(.05f, vuelo - recuperacion + .12f));
            ReservandoLanzamiento = false;
            // Da a los Cells una oportunidad de anunciar su turno antes de reservar el siguiente disparo.
            if (director.EnemigosActivos > 0) yield return new WaitForSeconds(ventanaRefuerzos);
            float siguiente = inicio + intervaloGigantes * factorIntervalo * Random.Range(1f - variacionRitmo, 1f + variacionRitmo);
            while (Time.time < siguiente || moco != null && (moco.DevueltoAlJefe || tipo == Trayectoria.Saltarin)) yield return null;
        }
    }

    private Vector2 CalcularSalida(PatronGigante patron, Vector2 delta, out float vuelo, out float caida)
    {
        vuelo = Mathf.Max(vueloMinimo, delta.magnitude / (rapidezProyectil * patron.velocidad));
        if (patron.trayectoria == Trayectoria.Guiado) vuelo = Mathf.Max(vuelo, seguimiento + .55f);
        caida = patron.trayectoria == Trayectoria.Globo ? 8f * alturaGlobo / (vuelo * vuelo) : 0f;
        Vector2 salida = delta / vuelo + Vector2.up * (.5f * caida * vuelo);
        if (patron.trayectoria == Trayectoria.Saltarin) { caida = 12f; salida.y = -1f; }
        return salida;
    }

    private void MostrarCarga(PatronGigante patron, RecursosRenatoFinal arte, Vector2 blanco, float t)
    {
        var tipo = patron.trayectoria;
        if (cargaGigante == null)
        {
            cargaGigante = new GameObject("Anticipo del moco gigante").AddComponent<SpriteRenderer>();
            cargaGigante.transform.SetParent(transform, false);
            cargaGigante.sortingOrder = 25;
        }
        var cuadros = tipo == Trayectoria.Nube ? arte.nube : tipo == Trayectoria.Pendulo ? arte.curva :
            tipo == Trayectoria.Saltarin ? arte.burbuja : arte.gota;
        cargaGigante.enabled = true;
        cargaGigante.sprite = cuadros[Mathf.Min((int)(t * cuadros.Length), cuadros.Length - 1)];
        presentacion.SincronizarPuntoDisparo();
        Vector2 nariz = presentacion.OrigenDisparo;
        if (tipo == Trayectoria.Guiado) blanco = CuerpoMateo.bounds.center;
        Vector2 rumbo = CalcularSalida(patron, blanco - nariz, out _, out _).normalized;
        float pulso = Mathf.Sin(t * Mathf.PI * 2f);
        Vector2 altura = tipo == Trayectoria.Pendulo ? Vector2.up * (.2f * pulso) :
            tipo == Trayectoria.Saltarin ? Vector2.up * (.30f * Mathf.Abs(pulso)) : Vector2.zero;
        cargaGigante.transform.position = nariz + rumbo * .18f + altura;
        cargaGigante.transform.right = rumbo;
        float ancho = Mathf.Lerp(.16f, tipo == Trayectoria.Nube ? 1.05f : .66f, t);
        cargaGigante.transform.localScale = Vector3.one * (ancho / cargaGigante.sprite.bounds.size.x);
    }

    private IEnumerator AproximarCell(float blancoX)
    {
        morado = Random.value < .5f;
        var arte = RecursosRenatoFinal.Cargar();
        var celdas = morado ? arte.cellMorado : arte.cellRojo;
        presentacion.GestoNasal("AlertaNasal", blancoX);
        presentacion.SincronizarPuntoDisparo();
        if (invitado == null)
        {
            invitado = new GameObject("Cell Junior del estornudo").AddComponent<SpriteRenderer>();
            invitado.transform.SetParent(transform, false);
            invitado.sortingOrder = 25;
            aleteo = invitado.gameObject.AddComponent<Animator>();
        }
        var vuelo = RecursosAnimacionesCombate.Cargar();
        aleteo.enabled = true;
        aleteo.runtimeAnimatorController = morado ? vuelo.cellMorado : vuelo.cellRojo;
        aleteo.Play("Desplazar", 0, 0f);
        aleteo.Update(0f);
        invitado.enabled = true;
        float lado = blancoX < transform.position.x ? -1f : 1f;
        Vector2 inicio = presentacion.OrigenDisparo + Vector2.right * lado * 6.5f;
        for (float t = 0f; t < .72f; t += Time.deltaTime)
        {
            float u = Mathf.Clamp01(t / .72f);
            if (u >= .40f)
            {
                aleteo.enabled = false;
                invitado.sprite = celdas[u < .57f ? 0 : 1];
            }
            invitado.flipX = lado > 0f;
            invitado.transform.position = Vector2.Lerp(inicio, presentacion.OrigenDisparo,
                Mathf.SmoothStep(0f, 1f, u)) + Vector2.up * (.09f * Mathf.Sin(u * 7f * Mathf.PI));
            invitado.transform.rotation = Quaternion.Euler(0, 0, lado * (u < .58f ? 3f * Mathf.Sin(u*22f) : 15f*(1-u)));
            invitado.transform.localScale = Vector3.one * (1.35f / invitado.sprite.bounds.size.x);
            yield return null;
        }
        invitado.enabled = false;
    }

    private PatronGigante ElegirPatron()
    {
        if (repertorio == null || repertorio.Length == 0) return null;
        // La animación nasal vuelve tras varias rondas, respetando su recarga y la desactivación por peso.
        if (ataquesSinCell >= Mathf.Max(1,maximoAtaquesEntreCells))
            foreach (var patron in repertorio)
                if (patron != null && patron.trayectoria == Trayectoria.Emergencia && patron.peso > 0f &&
                    patron.disponible <= Time.time && patron != ultimoPatron) return patron;
        bool otraLista = false;
        foreach (var patron in repertorio)
            if (patron != null && patron != ultimoPatron && patron.peso > 0f && patron.disponible <= Time.time)
            { otraLista = true; break; }
        float suma = 0f;
        Vector2 posicion = CuerpoMateo.bounds.center;
        bool elevado = CuerpoMateo.bounds.min.y > Cancha.max.y + .6f;
        float distancia = Mathf.Abs(posicion.x - transform.position.x);
        int amenazas = director.EnemigosActivos + controlador.AmenazasCercanas(posicion);
        var memoria = controlador.Memoria;
        PatronGigante elegido = null;
        foreach (var p in repertorio)
        {
            if (p == null || p.peso <= 0f || p.disponible > Time.time || otraLista && p == ultimoPatron) continue;
            float contexto = 1f;
            switch (p.trayectoria)
            {
                case Trayectoria.Directa: contexto = amenazas > 0 ? 1.8f : 1f; break;
                case Trayectoria.Diagonal: contexto = elevado || distancia < 6f ? 1.5f : .85f; break;
                case Trayectoria.Globo: contexto = elevado ? .65f : 1.35f; break;
                case Trayectoria.Nube:
                case Trayectoria.Guiado:
                case Trayectoria.Saltarin: contexto = amenazas > 0 ? .45f : 1.15f; break;
            }
            float peso = p.peso * Mathf.Lerp(1f, contexto, influenciaContexto);
            if (memoria.TieneHistoria)
                peso *= Mathf.Lerp(1f,AfinidadHabitos(p.trayectoria,memoria,amenazas),influenciaHabitos);
            if (p == penultimoPatron) peso *= .6f;
            suma += peso;
            if (Random.value * suma <= peso) elegido = p;
        }
        return elegido;
    }

    private float AfinidadHabitos(Trayectoria tipo, MemoriaCombateRenato memoria, int amenazas)
    {
        bool aire = memoria.FraccionAire > .55f;
        bool baja = memoria.Elevado && memoria.VelocidadVertical < -2f;
        float peso = 1f;
        switch (tipo)
        {
            case Trayectoria.Directa: peso = memoria.PermaneceEnZona ? 1.55f : 1f; break;
            case Trayectoria.Diagonal: peso = aire ? 1.8f : 1f; break;
            case Trayectoria.Globo: peso = memoria.PermaneceEnZona ? 1.9f : baja ? 1.45f : .8f; break;
            case Trayectoria.Guiado: peso = Mathf.Abs(memoria.VelocidadHorizontal) > 3f && !memoria.Zigzag ? 1.6f : .7f; break;
            case Trayectoria.Saltarin: peso = baja ? 1.6f : aire ? .45f : 1.1f; break;
            case Trayectoria.Pendulo: peso = memoria.Zigzag ? 1.7f : 1f; break;
            case Trayectoria.Nube: peso = memoria.PermaneceEnZona ? 1.5f : memoria.Zigzag ? 1.3f : .85f; break;
            case Trayectoria.Superestornudo: peso = aire ? 1.35f : 1f; break;
        }
        if (ultimoPatron != null && ultimoPatron.trayectoria == Trayectoria.Globo &&
            !memoria.PermaneceEnZona && tipo == Trayectoria.Directa) peso *= 1.3f;
        // Con peligros cercanos favorece tiros simples que Mateo puede devolver.
        if (amenazas >= 3) peso *= tipo == Trayectoria.Directa || tipo == Trayectoria.Diagonal ? 1.4f : .4f;
        return Mathf.Clamp(peso,.2f,2.5f);
    }

    private void OnDrawGizmos()
    {
        if (!visualizarContactos || CuerpoMateo == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(CuerpoMateo.bounds.center, CuerpoMateo.bounds.size);
    }

    private void CancelarAtaques()
    {
        ReservandoLanzamiento = false;
        if (marcaPendiente != null) Destroy(marcaPendiente.gameObject);
        if (invitado != null) { invitado.enabled = false; aleteo.enabled = false; }
        if (cargaGigante != null) cargaGigante.enabled = false;
        gigante?.Cancelar(); trasladoRafaga?.Cancelar();
        controlador?.DetenerCombate();
        GetComponent<SeguirCamaraX>()?.CancelarTrasladoRapido();
        PatronActual = null;
    }

    private IEnumerator Despedirse()
    {
        yield return CinematicaRenato.EsperarApoyo(jugador, () => bloqueado);
        if (!bloqueado) yield break;
        if (cuerpoJugador != null) cuerpoJugador.simulated = false;
        presentacion.MostrarAbatido();
        GetComponent<VocesCombateJefe>()?.ReproducirEscena(MomentoVozJefe.Derrota);
        efectos?.Victoria();
        dialogo ??= new DialogoRenato(this, fuente);
        dialogo.Abrir(retratoAbatido, true, Despedida[0], "Haz clic o confirma  ·  1/3");
        yield return new WaitForSecondsRealtime(1.2f);
        int pagina = 0;
        while (pagina < Despedida.Length)
        {
            yield return null;
            if (!dialogo.ClicDentro()) continue;
            pagina++;
            if (pagina < Despedida.Length)
                dialogo.Mostrar(Despedida[pagina], pagina == Despedida.Length - 1
                    ? "Confirma para ver resultados  ·  3/3" : $"Clic o confirmar  ·  {pagina + 1}/3");
        }
        dialogo.Cerrar();
        etapa = Etapa.Victoria;
        Vida.ConfirmarMuerte();
    }

    internal void RecibirEnergiaDevuelta(int cantidad)
    {
        if (!CombateTransformado) return;
        GetComponent<VocesCombateJefe>()?.Reproducir(MomentoVozJefe.Parry);
        Vida.Invulnerable = false;
        try { Vida.RecibirDanio(cantidad); }
        finally { Vida.Invulnerable = true; }
    }

    internal bool FueraDeArena(Vector2 punto) => director.FueraDeArena(punto);

    private void Interrumpir()
    {
        if (jugador != null && jugador.MuerteTemporal) return;
        if (ConfiguracionCooperativo.HayOtroJugadorVivo(jugador) || ConfiguracionCooperativo.HayOtroJugadorReapareciendo(jugador)) return;
        if (!FueraDePrimeraFase) return;
        etapa = Etapa.Interrumpida;
        StopAllCoroutines();
        CancelarAtaques();
        director.CerrarCombateRenato();
        dialogo?.Cerrar();
        presentacion.ApagarAuraDorada();
    }

    private void BloquearJugador()
    {
        if (bloqueado) return;
        bloqueado = true;
        pausa = FindFirstObjectByType<PauseManager>();
        if (pausa != null) { pausaPrevia = pausa.enabled; pausa.enabled = false; }
        if (movimiento != null) { movimientoPrevio = movimiento.enabled; movimiento.enabled = false; }
        if (parry != null) { parryPrevio = parry.enabled; parry.enabled = false; }
        if (disparo != null) { disparoPrevio = disparo.BloqueadoPorDialogo; disparo.BloqueadoPorDialogo = true; }
        if (cuerpoJugador != null) { simulacionPrevia = cuerpoJugador.simulated; }
    }

    internal bool EnDialogo => bloqueado;

    private void DevolverControl()
    {
        bloqueado = false;
        if (pausa != null) pausa.enabled = pausaPrevia;
        if (movimiento != null) movimiento.enabled = movimientoPrevio;
        if (parry != null) parry.enabled = parryPrevio;
        if (cuerpoJugador != null) cuerpoJugador.simulated = simulacionPrevia;
        rearmarDisparo = disparo != null;
    }

    private void Update()
    {
        ActualizarJugadorCooperativo();
        // Una pulsación de disparo mantenida durante el diálogo debe soltarse para rearmar.
        if (!rearmarDisparo || PlayerShooting.EntradaDisparoActiva) return;
        rearmarDisparo = false;
        if (disparo != null && !bloqueado) disparo.BloqueadoPorDialogo = disparoPrevio;
    }

    private void ActualizarJugadorCooperativo()
    {
        if (bloqueado || jugador == null || jugador.VidaActual > 0) return;
        var activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
        if (activo == null || activo == jugador || activo.VidaActual <= 0) return;
        jugador.OnMuerte -= Interrumpir;
        jugador = activo; jugador.OnMuerte += Interrumpir;
        CuerpoMateo = jugador.GetComponent<Collider2D>(); cuerpoJugador = jugador.GetComponent<Rigidbody2D>();
        disparo = jugador.GetComponent<PlayerShooting>(); parry = jugador.GetComponent<PlayerParry>();
        movimiento = jugador.GetComponent<PlayerMovement>(); inicioJugador = jugador.transform.position;
    }
}
