using System.Collections;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Presentación de la misma instancia del jefe. DirectorOleadas conserva la autoridad
// para iniciar enemigos, activar la barra y habilitar la primera/segunda fase.
[DisallowMultipleComponent]
[DefaultExecutionOrder(200)]
public sealed class CinematicaRenato : MonoBehaviour
{
    internal const string TextoInicial = "¡JAJAJA! ¿Crees que puedes vencerme? ¡Primero tendrás que derrotar a mis súbditos!";
    internal const string TextoEntrada = "¡¿QUÉ?! ¿¡DERROTASTE A TODOS MIS SÚBDITOS!? ¡AHORA VERÁS MI VERDADERO PODER!";
    [Header("Diálogos originales")]
    [SerializeField] private Sprite retrato;
    [SerializeField, TextArea(2, 5)] private string[] dialogosIniciales = { TextoInicial };
    [SerializeField, TextArea(2, 5)] private string[] dialogosEntrada = { TextoEntrada };
    [Header("Poses originales (sin transformación)")]
    [SerializeField] private Sprite agachado, dePie, lentes, orden;
    [SerializeField] private Sprite[] grito;
    [Header("Clips de actuación con los sprites originales")]
    [SerializeField] private AnimationClip risaClip, ordenClip, retiradaClip, caidaClip, aterrizajeClip,
        incorporacionClip, gritoClip, lentesClip;
    private BalconRenato balcon;
    [Header("Audio opcional — sólo recursos del proyecto")]
    [SerializeField] private AudioClip impactoAterrizaje, sonidoGrito, energia, risotada;
    [SerializeField, Range(0, .5f)] private float volumen = .24f;
    [Header("Entrada y encuadre")]
    [SerializeField, Min(.1f)] private float caida = .55f;
    [SerializeField, Min(.1f)] private float incorporacion = .7f;
    [SerializeField, Min(.4f)] private float duracionGrito = 1.45f;
    [SerializeField, Range(.01f, .2f)] private float sacudidaImpacto = .055f;
    [SerializeField, Range(.01f, .2f)] private float sacudidaGrito = .10f;
    [SerializeField] private Key teclaOmitir = Key.Tab;

    public enum Momento { Ninguno, Presentacion, Caida, Aterrizaje, Incorporacion, Grito, Lentes, Dialogo, Nombre, Regreso, Retirada }
    public Momento Etapa { get; private set; }
    public bool EnCurso { get; private set; }
    internal bool EnDialogo => EnCurso && enDialogo;
    private bool omitir, enDialogo, entradaTerminada;
    private Health jugador;
    private TMP_FontAsset fuente;
    private PresentacionRenato vista;
    private SeguirCamaraX moverJefe;
    private EfectosRenatoFinal efectos;
    private Camera camara;
    private CinemachineBrain brain;
    private Vector3 posicionCamara, escalaCamara, encuadre;
    private Quaternion rotacionCamara;
    private float ortografica, perspectiva, zoom, temblor;
    private bool brainPrevio, movimientoJefePrevio, controlaCamara;
    private PlayerMovement movimiento;
    private PlayerParry parry;
    private PlayerShooting disparo;
    private Rigidbody2D cuerpoJugador;
    private bool moverPrevio, parryPrevio, bloqueoDisparoPrevio, simularPrevio, invulnerablePrevio;
    private DialogoRenato dialogo;
    private AudioSource audioEntrada;
    private GameObject interfaz;
    private TMP_Text nombre;
    private GameObject cartelNombre;
    private LineRenderer[] lineasImpacto;
    private Material materialLineas;
    private HudCombate hud;
    private bool controlesHUDPrevios;
    private SpriteRenderer fondo;
    private bool pausaPrevia;

    internal void Vincular(Health mateo, TMP_FontAsset tipografia)
    {
        jugador = mateo; fuente = tipografia;
        vista = GetComponent<PresentacionRenato>();
        moverJefe = GetComponent<SeguirCamaraX>();
        efectos = GetComponent<EfectosRenatoFinal>();
    }

    internal IEnumerator PresentarInicial() => Ejecutar(false);
    internal IEnumerator PresentarTrasOleadas() => Ejecutar(true);

    private IEnumerator Ejecutar(bool segunda)
    {
        if (EnCurso || segunda && entradaTerminada || jugador == null || vista == null) yield break;
        string id = segunda ? "renato.entrada" : "renato.introduccion";
        if (SesionJuego.CinematicaVista(gameObject.scene.name, id)) yield break;
        // Esperar a Cinemachine antes de guardar su encuadre real al cargar el nivel.
        yield return null;
        if (!isActiveAndEnabled || jugador == null || jugador.VidaActual <= 0) yield break;
        SesionJuego.RegistrarCinematica(gameObject.scene.name, id);
        Preparar();
        try
        {
            yield return EsperarApoyo(jugador, () => Continuar);
            if (!Continuar) yield break;
            if (cuerpoJugador != null) cuerpoJugador.simulated = false;
            // Deja que Cinemachine procese la posición apoyada antes de guardar el encuadre normal.
            yield return null;
            if (!Continuar) yield break;
            if (camara != null)
            {
                posicionCamara = encuadre = camara.transform.position;
                rotacionCamara = camara.transform.rotation; escalaCamara = camara.transform.localScale;
                ortografica = zoom = camara.orthographicSize; perspectiva = camara.fieldOfView;
                if (brain != null) brain.enabled = false;
                controlaCamara = true;
            }
            vista.IniciarCinematica(jugador.transform.position.x);
            if (segunda) yield return Entrada();
            else yield return Inicial();
        }
        finally
        {
            if (segunda) entradaTerminada = true;
            Restaurar();
        }
    }

    // Conserva la gravedad normal mientras el actor termina un salto; sólo después se congela.
    internal static IEnumerator EsperarApoyo(Health actor, System.Func<bool> continuar = null)
    {
        var rb = actor != null ? actor.GetComponent<Rigidbody2D>() : null;
        var col = actor != null ? actor.GetComponent<Collider2D>() : null;
        if (rb == null || col == null || !rb.simulated) yield break;
        while (actor != null && actor.VidaActual > 0 && (continuar == null || continuar()))
        {
            var b = col.bounds;
            var suelo = Physics2D.Raycast(b.center, Vector2.down, 50f, LayerMask.GetMask("Ground"));
            if (suelo.collider == null || suelo.normal.y < .7f) yield break;
            if (suelo.distance <= b.extents.y + .04f && rb.linearVelocity.y <= .1f)
            {
                rb.linearVelocity = Vector2.zero;
                yield break;
            }
            if (!SesionJuego.EnPausa && Time.timeScale > 0)
                rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            yield return null;
        }
    }
    internal static Vector3 PosicionApoyada(Health actor, Vector3 destino)
    {
        if (actor.TryGetComponent(out ReaparicionMateo aparicion))
        {
            if (aparicion.IntentarBuscarPosicionSegura(destino, out Vector3 validada)) return validada;
            throw new System.InvalidOperationException("No hay una posicion segura configurada para Mateo en este nivel.");
        }
        var col = actor.GetComponent<Collider2D>();
        if (col == null) return destino;
        var suelo = Physics2D.Raycast(new Vector2(destino.x, destino.y + 3f), Vector2.down, 50f, LayerMask.GetMask("Ground"));
        if (suelo.collider != null && suelo.normal.y > .7f)
            destino.y = suelo.point.y + actor.transform.position.y - col.bounds.min.y + .015f;
        return destino;
    }

    private void Preparar()
    {
        omitir = false; EnCurso = true; pausaPrevia = false; controlaCamara = false;
        camara = Camera.main;
        if (camara != null)
        {
            posicionCamara = encuadre = camara.transform.position;
            rotacionCamara = camara.transform.rotation; escalaCamara = camara.transform.localScale;
            ortografica = zoom = camara.orthographicSize; perspectiva = camara.fieldOfView;
            brain = camara.GetComponent<CinemachineBrain>();
            brainPrevio = brain != null && brain.enabled;

        }
        movimiento = jugador.GetComponent<PlayerMovement>(); parry = jugador.GetComponent<PlayerParry>();
        disparo = jugador.GetComponent<PlayerShooting>(); cuerpoJugador = jugador.GetComponent<Rigidbody2D>();
        moverPrevio = movimiento != null && movimiento.enabled;
        parryPrevio = parry != null && parry.enabled;
        bloqueoDisparoPrevio = disparo != null && disparo.BloqueadoPorDialogo;
        simularPrevio = cuerpoJugador != null && cuerpoJugador.simulated;
        invulnerablePrevio = jugador.Invulnerable;
        if (movimiento != null) movimiento.enabled = false;
        if (parry != null) parry.enabled = false;
        if (disparo != null) disparo.BloqueadoPorDialogo = true;
        jugador.Invulnerable = true;
        jugador.OnMuerte += Cancelar;
        movimientoJefePrevio = moverJefe != null && moverJefe.enabled;
        if (moverJefe != null) moverJefe.enabled = false;

        hud = FindFirstObjectByType<HudCombate>();
        controlesHUDPrevios = hud != null && hud.ControlesVisibles;
        if (hud != null) hud.ControlesVisibles = false;
        var arena = FindFirstObjectByType<PrimerPlanoArenaRenato>();
        fondo = arena != null ? arena.GetComponent<SpriteRenderer>() : null;
        balcon = GetComponent<BalconRenato>();
        if (balcon == null) balcon = gameObject.AddComponent<BalconRenato>();
        balcon.Preparar(fondo, vista.Cuerpo);
        dialogo ??= new DialogoRenato(this, fuente);
        dialogo.Cerrar();
        if (audioEntrada == null)
        {
            audioEntrada = gameObject.AddComponent<AudioSource>();
            audioEntrada.playOnAwake = false; audioEntrada.spatialBlend = 0;
        }
        CrearInterfaz();
        efectos?.MezclarMusicaEntrada(0f);
    }

    private IEnumerator Inicial()
    {
        Etapa = Momento.Presentacion;
        float elevacion = balcon.Apoyo.y - transform.position.y;
        float desplazamiento = balcon.Apoyo.x - transform.position.x;
        vista.PerspectivaCinematica(.55f, desplazamiento, new Color(.92f,.95f,1f));
        vista.PoseCinematica(dePie, elevacion);
        vista.Cuerpo.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        balcon.MostrarContacto();
        yield return null;
        elevacion += balcon.Apoyo.y - vista.Cuerpo.bounds.min.y;
        vista.PoseCinematica(dePie,elevacion);
        yield return null;
        Sonar(energia, .55f);
        yield return Enfocar(.85f, 1.35f);
        if (GetComponent<VocesCombateJefe>()?.ReproducirEscena(MomentoVozJefe.Entrada) != true) Sonar(risotada);
        yield return Actuar(risaClip, .9f, elevacion);
        yield return Dialogos(dialogosIniciales);
        Sonar(impactoAterrizaje, .7f);
        yield return Actuar(ordenClip,.8f,elevacion);
        if (!Continuar) yield break;
        Etapa = Momento.Retirada;
        Sonar(energia, .5f);
        GetComponent<VocesCombateJefe>()?.ReproducirEscena(MomentoVozJefe.Retirada);
        // Retrocede y baja detrás del muro; la máscara impide verlo atravesar la cancha.
        float altura = vista.Cuerpo.bounds.size.y + .3f;
        yield return Animar(.75f,t=>{
            vista.PerspectivaCinematica(Mathf.Lerp(.55f,.48f,t),desplazamiento+t*.3f,new Color(.92f,.95f,1f));
            vista.PoseCinematica(null,elevacion-altura*t);
            vista.MuestrearCinematica(retiradaClip,t*(retiradaClip!=null?retiradaClip.length:0));
        });
        balcon.OcultarContacto();
        yield return Regresar(.7f);
    }

    private IEnumerator Actuar(AnimationClip clip,float duracion,float elevacion=0)
    {
        yield return Animar(duracion,t=>{
            vista.PoseCinematica(null,elevacion);
            vista.MuestrearCinematica(clip,t*(clip!=null?clip.length:0));
        });
    }

    private IEnumerator Entrada()
    {
        Etapa = Momento.Caida;
        // Mantenerlo fuera de pantalla mientras la cámara busca el punto de entrada.
        float alto = AlturaFueraDePantalla();
        balcon.RetirarDelCombate();
        vista.PoseCinematica(agachado, alto);
        yield return MoverCamara(posicionCamara + Vector3.right * (transform.position.x - posicionCamara.x) * .45f, ortografica, .55f);
        alto = AlturaFueraDePantalla();
        Sonar(energia, .5f);
        yield return Animar(caida, t => {
            vista.PoseCinematica(agachado, Mathf.Lerp(alto, -.25f, t * t));
            vista.MuestrearCinematica(caidaClip,t*(caidaClip!=null?caidaClip.length:0));
        });
        if (!Continuar) yield break;
        Etapa = Momento.Aterrizaje;
        efectos?.PolvoEntrada(new Vector2(vista.Cuerpo.bounds.center.x,
            moverJefe != null ? moverJefe.SueloY : transform.position.y));
        Sonar(impactoAterrizaje);
        yield return Animar(.24f, t => {
            temblor = sacudidaImpacto * (1f - t);
            vista.MuestrearCinematica(aterrizajeClip,t*(aterrizajeClip!=null?aterrizajeClip.length:0));
        });
        temblor = 0;
        yield return Esperar(.28f);
        Etapa = Momento.Incorporacion;
        Vector3 origen = encuadre;
        float zoomOrigen = zoom;
        Vector3 centro = CentroJefe();
        float medio = Mathf.Max(TamanoEncuadre(1.3f), ortografica * .95f);
        yield return Animar(incorporacion, t => {
            vista.PoseCinematica(t < .65f ? agachado : dePie, Mathf.Lerp(-.25f, 0f, t));
            vista.MuestrearCinematica(incorporacionClip,t*(incorporacionClip!=null?incorporacionClip.length:0));
            encuadre = Vector3.Lerp(origen, centro, t); zoom = Mathf.Lerp(zoomOrigen, medio, t);
        });
        yield return Esperar(.18f);
        if (!Continuar) yield break;
        Etapa = Momento.Grito;
        var voces = GetComponent<VocesCombateJefe>();
        bool suenaEntrada = voces?.ReproducirEscena(MomentoVozJefe.Entrada) == true;
        if (!suenaEntrada) Sonar(sonidoGrito);
        Sonar(energia);
        // Un anillo breve de la misma familia de impactos que ya usa el combate.
        CrearLineasImpacto();
        origen = encuadre; zoomOrigen = zoom;
        centro = CentroJefe(); centro.y -= vista.Cuerpo.bounds.size.y * .04f;
        float cercano = TamanoEncuadre(1.10f);
        yield return Animar(duracionGrito, t => {
            float acercamiento = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .35f));
            encuadre = Vector3.Lerp(origen, centro, acercamiento);
            zoom = Mathf.Lerp(zoomOrigen, cercano, acercamiento);
            if (grito != null && grito.Length > 0) vista.PoseCinematica(grito[Mathf.FloorToInt(t * 12f) % grito.Length]);
            vista.MuestrearCinematica(gritoClip,t*(gritoClip!=null?gritoClip.length:0));
            // Sólo el pico vibra: no queda ningún impulso de Cinemachine pendiente.
            temblor = t >= .28f && t < .48f ? sacudidaGrito * Mathf.Sin((t - .28f) / .20f * Mathf.PI) : 0f;
            if (lineasImpacto != null)
                foreach (var linea in lineasImpacto) linea.enabled = t >= .28f && t < .48f;
        });
        temblor = 0; audioEntrada.Stop();
        while (Continuar && voces?.VozDeEscenaActiva == true) yield return null;
        if (!Continuar) yield break;
        if (voces?.ReproducirEscena(MomentoVozJefe.RisaEntrada) == true) yield return Actuar(risaClip, .4f);
        else yield return Esperar(.4f);
        if (!Continuar) yield break;
        Etapa = Momento.Lentes;
        vista.PoseCinematica(lentes);
        Vector3 focoLentes=CentroJefe();float tamanoLentes=TamanoEncuadre(1.4f);
        Vector3 inicioLentes=encuadre;float zoomLentes=zoom;
        yield return Animar(.85f,t=>{
            encuadre=Vector3.Lerp(inicioLentes,focoLentes,t);zoom=Mathf.Lerp(zoomLentes,tamanoLentes,t);
            vista.MuestrearCinematica(lentesClip,t*(lentesClip!=null?lentesClip.length:0));
        });
        vista.PoseCinematica(dePie);
        yield return Dialogos(dialogosEntrada);
        if (!Continuar) yield break;
        Etapa = Momento.Nombre;
        cartelNombre.SetActive(true);
        var cartel = (RectTransform)cartelNombre.transform;
        yield return Animar(.2f, t => cartel.anchoredPosition = new Vector2(Mathf.Lerp(-1400, 0, t), -150));
        yield return Esperar(.6f);
        yield return Animar(.15f, t => cartel.anchoredPosition = new Vector2(Mathf.Lerp(0, 1400, t), -150));
        cartelNombre.SetActive(false);
        yield return Regresar(.85f);
        while (Continuar && voces?.VozDeEscenaActiva == true) yield return null;
    }

    private bool Continuar => EnCurso && !omitir;
    private IEnumerator Animar(float duracion, System.Action<float> cuadro)
    {
        for (float t = 0; t < duracion && Continuar;)
        {
            if (!SesionJuego.EnPausa && Time.timeScale > 0)
            {
                t += Time.deltaTime;
                cuadro(Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / duracion)));
            }
            yield return null;
        }
    }
    private IEnumerator Esperar(float segundos) => Animar(segundos, _ => { });
    private IEnumerator Enfocar(float duracion, float margen) => MoverCamara(CentroJefe(), TamanoEncuadre(margen), duracion);
    private IEnumerator MoverCamara(Vector3 destino, float tamano, float duracion)
    {
        Vector3 inicio = encuadre; float inicial = zoom;
        yield return Animar(duracion, t => { encuadre = Vector3.Lerp(inicio, destino, t); zoom = Mathf.Lerp(inicial, tamano, t); });
    }
    private IEnumerator Regresar(float duracion)
    {
        Etapa = Momento.Regreso; temblor = 0;
        Vector3 inicio = encuadre; float inicial = zoom;
        yield return Animar(duracion, t => {
            encuadre = Vector3.Lerp(inicio, posicionCamara, t); zoom = Mathf.Lerp(inicial, ortografica, t);
            efectos?.MezclarMusicaEntrada(t);
        });
    }
    private IEnumerator Dialogos(string[] lineas)
    {
        if (lineas == null) yield break;
        foreach (string linea in lineas)
        {
            if (!Continuar) break;
            if (string.IsNullOrWhiteSpace(linea)) continue;
            Etapa = Momento.Dialogo; enDialogo = true;
            dialogo.AbrirPresentacion(retrato != null ? retrato : dePie, "Renato Puente", linea,
                "Clic en el cuadro / Confirmar · Tab: omitir");
            // ClicDentro evita consumir la pulsación del cuadro anterior.
            while (Continuar)
            {
                if (!SesionJuego.EnPausa && Time.timeScale > 0 && dialogo.ClicDentro()) break;
                yield return null;
            }
            dialogo.Cerrar(); enDialogo = false;
            yield return null;
        }
    }
    private Vector3 CentroJefe()
    {
        Vector3 punto = vista.Cuerpo.bounds.center;
        punto.z = posicionCamara.z;
        return punto;
    }
    private float TamanoEncuadre(float margen)
    {
        Bounds b = vista.Cuerpo.bounds;
        float aspecto = camara != null ? camara.aspect : 16f / 9f;
        // Evita ampliar en exceso las poses de menor resolución de la cinemática.
        float limiteNitidez = ortografica * .8f * vista.PerspectivaActual;
        return Mathf.Max(2f, limiteNitidez, b.extents.y * margen, b.extents.x * margen / Mathf.Max(.1f, aspecto));
    }
    private float AlturaFueraDePantalla() =>
        (camara != null ? camara.orthographicSize * 2f : 14f) + vista.AlturaVisual + 4f;

    private void CrearInterfaz()
    {
        interfaz = new GameObject("Presentación de Renato", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        interfaz.transform.SetParent(transform, false);
        var canvas = interfaz.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
        var escala = interfaz.GetComponent<CanvasScaler>(); escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);
        var area = AreaSeguraCombate.Crear((RectTransform)interfaz.transform, "Área segura de la presentación");
        var marco = EstiloTorneo.Caja(area.Contenido, "Omitir introducción");
        EstiloTorneo.Anclar(marco, Vector2.one, new Vector2(-24, -24), new Vector2(410, 60));
        var placa = PlacaCombate.Crear(marco, "Afiche", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 8);
        placa.raycastTarget = true;
        var imagenBoton = EstiloTorneo.Imagen(placa.transform, "Botón", EstiloTorneo.Azul, .01f, .04f, .98f, .92f);
        imagenBoton.raycastTarget = true;
        var boton = imagenBoton.gameObject.AddComponent<Button>(); boton.targetGraphic = imagenBoton;
        var etiqueta = EstiloTorneo.Texto(imagenBoton.transform, "Tab / Select · Omitir", fuente, 28, .04f, .08f, .92f, .84f, EstiloTorneo.Papel);
        EstiloTorneo.Boton(boton, etiqueta, false); boton.onClick.AddListener(Omitir);
        var cartel = EstiloTorneo.Caja(area.Contenido, "Nombre del jefe");
        EstiloTorneo.Anclar(cartel, new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(920, 150));
        var fondo = PlacaCombate.Crear(cartel, "Afiche del jefe", EstiloTorneo.Tinta, EstiloTorneo.Oro, 4, 25);
        nombre = EstiloTorneo.Texto(fondo.transform, "RENATO PUENTE", fuente, 90, .03f, .08f, .94f, .84f, EstiloTorneo.Oro);
        nombre.fontStyle |= FontStyles.Italic;
        cartelNombre = cartel.gameObject;
        cartel.gameObject.SetActive(false);
    }
    private void CrearLineasImpacto()
    {
        materialLineas = new Material(Shader.Find("Sprites/Default"));
        lineasImpacto = new LineRenderer[8];
        Bounds limites = vista.Cuerpo.bounds;
        for (int i = 0; i < lineasImpacto.Length; i++)
        {
            var go = new GameObject("Línea de impacto de Renato"); go.transform.SetParent(transform, false);
            var linea = go.AddComponent<LineRenderer>(); lineasImpacto[i] = linea;
            linea.sharedMaterial = materialLineas; linea.positionCount = 2;
            linea.sortingLayerID = vista.Cuerpo.sortingLayerID; linea.sortingOrder = vista.Cuerpo.sortingOrder - 1;
            float angulo = i * Mathf.PI * 2 / lineasImpacto.Length;
            var direccion = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0);
            Vector3 borde = limites.center + Vector3.Scale(direccion, limites.extents) * 1.1f;
            linea.SetPositions(new[] { borde, borde + direccion * .7f });
            linea.startWidth = .045f; linea.endWidth = .005f;
            linea.startColor = linea.endColor = new Color(1, .92f, .76f, .65f);
            linea.enabled = false;
        }
    }
    private void Sonar(AudioClip clip, float nivel = 1f)
    {
        if (clip != null && Continuar && !SesionJuego.EnPausa && Time.timeScale > 0f)
            audioEntrada.PlayOneShot(clip, volumen * nivel);
    }
    public void Omitir()
    {
        if (!EnCurso || SesionJuego.EnPausa) return;
        omitir = true;
        audioEntrada?.Stop();
        GetComponent<VocesCombateJefe>()?.Detener();
    }
    private void Update()
    {
        if (!EnCurso) return;
        bool pausa = SesionJuego.EnPausa || Time.timeScale == 0;
        if (pausaPrevia && !pausa && enDialogo) dialogo.RearmarEntrada();
        pausaPrevia = pausa;
        if (interfaz != null) interfaz.SetActive(!pausa);
        if (enDialogo) dialogo.VisibleDurantePausa(!pausa);
        if (audioEntrada != null) { if (pausa) audioEntrada.Pause(); else audioEntrada.UnPause(); }
        if (!pausa && (ConfiguracionCooperativo.TecladoHabilitado && Keyboard.current != null && Keyboard.current[teclaOmitir].wasPressedThisFrame ||
            Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame)) Omitir();
    }
    private void LateUpdate()
    {
        if (!EnCurso || !controlaCamara || camara == null || SesionJuego.EnPausa) return;
        Vector3 vibracion = new Vector3(Mathf.Sin(Time.time * 101), Mathf.Sin(Time.time * 127 + 1), 0) * temblor;
        float tamano = zoom;
        if (Etapa != Momento.Caida && Etapa != Momento.Regreso)
            tamano = Mathf.Max(tamano, vista.Cuerpo.bounds.extents.x * 1.1f / Mathf.Max(.1f, camara.aspect));
        Vector3 punto = encuadre;
        if (fondo != null)
        {
            // El paneo no debe revelar los bordes de la imagen del escenario.
            Bounds b = fondo.bounds;
            float ancho = tamano * camara.aspect;
            punto.x = b.size.x >= ancho * 2 ? Mathf.Clamp(punto.x, b.min.x + ancho, b.max.x - ancho) : b.center.x;
            punto.y = b.size.y >= tamano * 2 ? Mathf.Clamp(punto.y, b.min.y + tamano, b.max.y - tamano) : b.center.y;
        }
        camara.transform.SetPositionAndRotation(punto + vibracion, rotacionCamara);
        camara.orthographicSize = tamano;
    }
    public void Cancelar() { omitir = true; Restaurar(); }
    private void Restaurar()
    {
        if (!EnCurso) return;
        GetComponent<VocesCombateJefe>()?.Detener();
        EnCurso = false; enDialogo = false; temblor = 0;
        Etapa = Momento.Ninguno; dialogo?.Cerrar();
        if (interfaz != null) { interfaz.SetActive(false); Destroy(interfaz); }
        if (audioEntrada != null) audioEntrada.Stop();
        if (lineasImpacto != null)
            foreach (var linea in lineasImpacto) if (linea != null) { linea.enabled = false; Destroy(linea.gameObject); }
        lineasImpacto = null;
        if (materialLineas != null) Destroy(materialLineas);
        efectos?.LimpiarPolvoEntrada();
        efectos?.MezclarMusicaEntrada(1f);
        vista?.TerminarCinematica();
        balcon?.RetirarDelCombate();
        if (moverJefe != null) moverJefe.enabled = movimientoJefePrevio;
        if (camara != null)
        {
            if (!controlaCamara)
            {
                posicionCamara = camara.transform.position; rotacionCamara = camara.transform.rotation;
                escalaCamara = camara.transform.localScale; ortografica = camara.orthographicSize;
                perspectiva = camara.fieldOfView;
            }
            camara.transform.SetPositionAndRotation(posicionCamara, rotacionCamara);
            camara.transform.localScale = escalaCamara;
            camara.orthographicSize = ortografica; camara.fieldOfView = perspectiva;
        }
        if (brain != null) brain.enabled = brainPrevio;
        if (hud != null) hud.ControlesVisibles = controlesHUDPrevios;
        if (jugador != null) { jugador.Invulnerable = invulnerablePrevio; jugador.OnMuerte -= Cancelar; }
        if (movimiento != null) movimiento.enabled = moverPrevio;
        if (parry != null) { parry.enabled = parryPrevio; parry.IgnorarClicDeMenu(); }
        if (disparo != null) disparo.BloqueadoPorDialogo = bloqueoDisparoPrevio;
        if (cuerpoJugador != null) cuerpoJugador.simulated = simularPrevio;
        SesionJuego.SoltarEntradaDeMenu = true;
    }
    private void OnDisable() { Cancelar(); dialogo?.Destruir(); dialogo = null; }
}
