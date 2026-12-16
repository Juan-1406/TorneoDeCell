using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer))]
public sealed partial class PadrePasta : MonoBehaviour
{
    [Header("Poses")]
    [SerializeField] private Sprite reposo, carga, disparo, avisoHorizontal, avisoVertical, danio;
    [SerializeField] private SpriteRenderer escudoVisual;

    [Header("Escudo")]
    [SerializeField, Min(1)] private int disparosParaEscudo = 4;
    [SerializeField, Min(0.1f)] private float ventanaDisparos = 1f;
    [SerializeField, Min(0.1f)] private float duracionEscudo = 2.5f;
    [SerializeField, Range(0f, 0.95f)] private float reduccionDanioEscudo = 0.65f;
    [SerializeField, Min(0f)] private float recargaEscudo = 5f;

    [Header("Ataques")]
    [SerializeField] private Bullet notaPrefab;
    [SerializeField] private Sprite notaCeleste, notaNaranja;
    [Tooltip("Sprite de la nota que se puede devolver con parry. Si se deja vacío, se pinta la celeste de rosado.")]
    [SerializeField] private Sprite notaRosada;
    [SerializeField, Range(.6f, 1f)] private float escalaNotas = .8f;
    [SerializeField] private Transform bocaMicrofono;
    [SerializeField] private GameObject senalesHorizontales, senalesVerticales;
    [SerializeField] private SpriteRenderer parlanteHorizontal, parlanteVertical;
    [SerializeField] private Sprite flechaFrontal;
    [SerializeField] private Vector2 limitesMuelle = new Vector2(-9.75f, 4.65f);
    [SerializeField] private float alturaMuelle = -4.15f;
    [SerializeField, Range(0.1f, 0.9f)] private float umbralContratiempo = 0.5f;
    [SerializeField, Min(0.25f)] private float descanso = 1.1f, descansoFinal = 0.7f;
    [Header("Ritmo de la primera fase")]
    [Tooltip("0.65 reduce un 35% los intervalos y descansos originales, sin acelerar las notas.")]
    [SerializeField, Range(.4f, 1f)] private float factorIntervalos = .65f;
    [SerializeField, Range(1, 3)] private int repeticionesAbanico = 2;
    [Tooltip("Recuperación tras el micrófono. Las notas anteriores pueden seguir viajando.")]
    [SerializeField, Range(.15f, 1f)] private float recuperacionMicrofono = .3f;
    [SerializeField, Range(.15f, 1f)] private float recuperacionBorde = .25f;

    [Header("Micrófono")]
    [SerializeField, Min(0.6f)] private float avisoMicrofono = 0.9f;
    [SerializeField, Min(0.12f)] private float intervaloRafaga = 0.24f;
    [SerializeField, Range(1, 6)] private int notasPorRafaga = 5;
    [SerializeField, Min(4f)] private float velocidadFrontal = 10f;
    [SerializeField, Min(1)] private int danioFrontal = 1;
    [Tooltip("Ángulo entre las notas del abanico. La del centro va directo a Mateo y es la rosada.")]
    [SerializeField, Range(8f, 35f)] private float aperturaAbanico = 20f;

    [Header("Parlante suspendido")]
    [SerializeField, Min(0.7f)] private float avisoCaida = .9f;
    [SerializeField, Min(0.2f)] private float duracionCaida = .3f;
    [SerializeField, Min(1)] private int danioCaida = 1;
    [Tooltip("Al aterrizar, el parlante suelta una nota por el suelo hacia cada lado.")]
    [SerializeField] private bool ondasAlAterrizar = true;
    [SerializeField, Min(1f)] private float velocidadOndas = 9f;
    [SerializeField, Range(0.5f, 2f)] private float escalaOndas = 1.2f;

    [Header("Parlante del borde")]
    [SerializeField, Min(0.7f)] private float avisoBorde = .85f;
    [SerializeField, Min(4f)] private float velocidadBorde = 12f;
    [SerializeField, Min(1)] private int danioBorde = 1;
    [Tooltip("Alterna notas bajas (se saltan) y altas (se esquivan agachado).")]
    [SerializeField] private bool alternarNotaAlta = true;

    [Header("Plataformas y progresión de la primera fase")]
    [SerializeField, Min(1.2f)] private float avisoSobrecarga = 1.5f;
    [SerializeField, Min(.9f)] private float recuperacionParry = 1.4f;
    [SerializeField, Range(.4f, .8f)] private float umbralCombinaciones = .65f;
    [SerializeField, Min(1f)] private float avisoCruce = 1.4f;
    [SerializeField, Min(.3f)] private float descansoEntrePatrones = .42f;
    [SerializeField, Min(.85f)] private float intervaloContrapunto = .95f;

    [Header("Segunda fase")]
    [Tooltip("Prototipo antiguo al 50%. Desactivado: la futura segunda barra de vida se implementará por separado.")]
    [SerializeField] private bool habilitarContratiempo = false;
    [SerializeField, Min(1f)] private float multiplicadorCadencia = 1.5f;
    [SerializeField, Min(1f)] private float multiplicadorVelocidad = 1.25f;
    [SerializeField, Range(.5f, 1f)] private float multiplicadorAviso = .75f;
    [SerializeField, Min(.45f)] private float avisoMinimo = .6f;
    [SerializeField, Range(1, 6)] private int notasSegundaFase = 4;
    [SerializeField, Range(1, 3), Tooltip("Rayos a cada lado del centro rosado en la segunda fase.")]
    private int ladosAbanicoSegundaFase = 2;
    [SerializeField, Min(.1f)] private float duracionEnfurecimiento = 1.2f;
    [SerializeField, Min(.1f)] private float descansoTransicion = .65f;
    [SerializeField, Range(0f, .12f)] private float vibracionTransicion = .07f;
    [SerializeField] private Color colorSegundaFase = new Color(1f, .68f, .48f);

    [Header("Anticipación y efectos")]
    [SerializeField, Range(.02f, .15f)] private float anchoTrayectoria = .075f;
    [SerializeField, Range(.05f, .8f)] private float opacidadTrayectoria = .55f;
    [SerializeField, Range(.03f, .3f)] private float duracionEstela = .16f;
    [SerializeField, Range(0, 6)] private int particulasPorLinea = 3;
    [SerializeField, Range(0f, 20f)] private float particulasViajePorSegundo = 8f;
    [SerializeField, Range(0, 20)] private int particulasImpacto = 8;
    [SerializeField, Range(0f, .15f)] private float retrocesoVisual = .065f;
    [SerializeField, Range(0f, .08f)] private float vibracionAtaquePotente = .025f;

    public bool SegundaFaseActiva { get; private set; }
    public bool EnTransicion { get; private set; }
    internal event System.Action<string> AvisoPatron;
    private SpriteRenderer aura;
    private SpriteRenderer brilloMicrofono;
    private float destelloHasta;
    private Color colorInicial;
    private Material materialLineas;
    private VisualCombatePadrePasta visual;
    private VisualParlantesPadrePasta visualParlantes;
    private AudioSource audioMusica, audioAtaques;
    [SerializeField] private AudioClip musicaCombate, musicaPredicador;
    [SerializeField, Range(0f, 1f)] private float volumenMusica = .28f;
    [SerializeField, Range(0f, 1f)] private float volumenAtaques = .65f;
    private bool ataquesPausados;
    private float siguienteNota;

    private bool ContratiempoActivo => habilitarContratiempo && SegundaFaseActiva && !ProcesionAlcanzada;
    private float Rapidez(float valor) => valor * (ContratiempoActivo ? Mathf.Max(1f, multiplicadorVelocidad) : 1f);
    private float Advertencia(float valor) => ContratiempoActivo
        ? Mathf.Max(avisoMinimo, valor * multiplicadorAviso) : valor;
    private float Intervalo => Mathf.Max(.04f, intervaloRafaga) * Mathf.Clamp(factorIntervalos, .4f, 1f) /
        (ContratiempoActivo ? Mathf.Max(1f, multiplicadorCadencia) : 1f);

    private readonly EscudoPorDisparos escudo = new EscudoPorDisparos();
    private static readonly Color ParlanteEnEspera = new Color(0.75f, 0.75f, 0.8f);
    private static readonly Color RosadoParry = new Color(1f, 0.32f, 0.72f);
    private Health vida;
    private Health jugador;
    private Collider2D cuerpoJugador;
    private SpriteRenderer cuerpo;
    private Transform efectos;
    private Camera camara;
    private float semialtoArena;
    private Sprite pose;
    private float reaccionHasta;
    private Vector3 posicionParlanteVertical;
    private Vector3 posicionParlanteHorizontal;
    private LineRenderer cable;
    private VocesCombateJefe voces;
    private PlayerMovement movimientoJugador;
    private int notasDelBorde;
    private int rafagas;
    internal enum Patron { Rafaga, Abanico, Baja, Alta, Plataforma, Caida, Sobrecarga, Cruce, Contrapunto, Redoble, ReboteDeBorde, AcordePartido }
    internal Patron PatronActual { get; private set; }
    internal int AtaquesCompletados { get; private set; }
    internal bool Expuesto => Time.time < expuestoHasta;
    internal bool Protegido => escudo.Activo && !Expuesto;
    internal int AmenazasSimultaneas { get; private set; }
    internal int MaximoAmenazas { get; private set; }
    internal Vector2 RefugioCruce { get; private set; }
    private ParlanteFlotante[] plataformas;
    private PlayerParry parryJugador;
    private Patron ultimoPatron = (Patron)(-1);
    private readonly int[] antiguedad = new int[(int)Patron.AcordePartido + 1];
    private int introduccion, desdeCruce = 3, devoluciones, cruces, contrapuntos;
    private float expuestoHasta, permanenciaAltura;
    private bool estabaElevado;
    private static readonly Patron[] Aprendizaje = { Patron.Rafaga, Patron.Baja, Patron.Abanico, Patron.Alta,
        Patron.Caida, Patron.Plataforma, Patron.Sobrecarga };

    private void Awake()
    {
        voces = VocesCombateJefe.Asegurar(gameObject, "VocesJefes/VocesPadrePasta");
        vida = GetComponent<Health>();
        cuerpo = GetComponent<SpriteRenderer>();
        pose = reposo;
        colorInicial = cuerpo.color;
        posicionParlanteVertical = parlanteVertical.transform.localPosition;
        posicionParlanteHorizontal = parlanteHorizontal.transform.localPosition;
        PrepararSegundaBarra();
    }

    private void OnEnable() => vida.OnDanioRecibido += Reaccionar;

    private void Start()
    {
        GameObject mateo = GameObject.FindGameObjectWithTag("Player");
        if (mateo == null || !mateo.TryGetComponent(out jugador) || !mateo.TryGetComponent(out cuerpoJugador))
            return;
        movimientoJugador = mateo.GetComponent<PlayerMovement>();
        parryJugador = mateo.GetComponent<PlayerParry>();
        if (parryJugador != null) parryJugador.ProyectilDevuelto += AlDevolverNota;
        plataformas = System.Array.FindAll(FindObjectsByType<ParlanteFlotante>(FindObjectsSortMode.None),
            p => p.gameObject.scene == gameObject.scene);
        System.Array.Sort(plataformas, (a, b) => string.CompareOrdinal(a.name, b.name));
        jugador.GetComponent<ReaparicionMateo>()?.ConfigurarRetiradaPlataformas(plataformas);

        materialLineas = new Material(Shader.Find("Sprites/Default"));
        efectos = new GameObject("Ataques de Padre Pasta").transform;
        efectos.SetParent(transform, false);
        visual = new GameObject("Energía de Padre Pasta").AddComponent<VisualCombatePadrePasta>();
        visual.transform.SetParent(efectos, false);
        visual.Configurar(this, cuerpo, materialLineas, mateo.GetComponent<PlayerParry>(), retrocesoVisual, particulasImpacto);
        cable = new GameObject("Cable del parlante").AddComponent<LineRenderer>();
        cable.transform.SetParent(efectos, false);
        cable.sharedMaterial = cuerpo.sharedMaterial;
        cable.sortingOrder = 10;
        cable.positionCount = 2;
        cable.widthMultiplier = 0.065f;
        cable.startColor = cable.endColor = new Color32(38, 24, 54, 255);
        cable.enabled = false;
        visualParlantes = new GameObject("Mecánica visible de los parlantes").AddComponent<VisualParlantesPadrePasta>();
        visualParlantes.transform.SetParent(efectos, false);
        visualParlantes.Configurar(parlanteHorizontal, parlanteVertical, materialLineas, limitesMuelle, alturaMuelle);
        camara = Camera.main;
        if (camara != null) semialtoArena = camara.orthographicSize;
        escudoVisual.sprite = FeedbackCombate.Aro;
        MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
        MostrarAviso(senalesVerticales, parlanteVertical, false);
        parlanteVertical.enabled = false;
        parlanteHorizontal.transform.position = new Vector2(limitesMuelle.x + 0.43f, alturaMuelle);
        aura = new GameObject("Aura de segunda fase").AddComponent<SpriteRenderer>();
        aura.transform.SetParent(efectos, false);
        aura.sprite = FeedbackCombate.Aro;
        aura.sortingOrder = cuerpo.sortingOrder - 1;
        aura.enabled = false;
        brilloMicrofono = new GameObject("Brillo del micrófono").AddComponent<SpriteRenderer>();
        brilloMicrofono.transform.SetParent(efectos, false);
        brilloMicrofono.sprite = FeedbackCombate.Aro;
        brilloMicrofono.sortingOrder = 23;
        brilloMicrofono.enabled = false;
        audioAtaques = gameObject.AddComponent<AudioSource>();
        audioAtaques.playOnAwake = false;
        audioAtaques.spatialBlend = 0f;

        audioMusica = gameObject.AddComponent<AudioSource>();
        audioMusica.playOnAwake = false;
        audioMusica.loop = true;
        AudioClip tema = restaurarProcesion && musicaPredicador != null ? musicaPredicador : musicaCombate;
        CambiarTema(tema != null ? tema : BancoAudioTorneo.MusicaPadrePasta(), volumenMusica);
        if (restaurarProcesion) EntrarEnProcesion(true);
        else StartCoroutine(Combate());
    }

    private void CambiarTema(AudioClip tema, float volumenInicial)
    {
        if (tema == null || audioMusica.clip == tema) return;
        audioMusica.Stop();
        audioMusica.clip = tema;
        audioMusica.volume = volumenInicial;
        if (!SesionJuego.EnPausa && Time.timeScale > 0f) audioMusica.Play();
    }

    private void Update()
    {
        bool pausa = SesionJuego.EnPausa || Time.timeScale <= 0f;
        if (audioAtaques != null && pausa != ataquesPausados)
        {
            ataquesPausados = pausa;
            if (pausa) audioAtaques.Pause();
            else audioAtaques.UnPause();
        }
        if (audioMusica != null)
        {
            if (pausa)
            {
                if (audioMusica.isPlaying) audioMusica.Pause();
            }
            else if (!audioMusica.isPlaying && vida.VidaActual > 0)
            {
                audioMusica.UnPause();
                if (!audioMusica.isPlaying && audioMusica.clip != null) audioMusica.Play();
            }
            if (!pausa)
            {
                float objetivo = procesionAlcanzada && EnTransicion && !SegundaFaseActiva ? volumenMusica * .35f : volumenMusica;
                audioMusica.volume = Mathf.MoveTowards(audioMusica.volume, objetivo, Time.deltaTime * .45f);
            }
        }
        if (jugador == null || !jugador.gameObject.activeInHierarchy || jugador.VidaActual <= 0)
        {
            Health activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
            if (activo != null && activo != jugador)
            {
                jugador = activo;
                cuerpoJugador = jugador.GetComponent<Collider2D>();
                movimientoJugador = jugador.GetComponent<PlayerMovement>();
            }
        }
        if (cuerpoJugador != null && !SesionJuego.EnPausa && Time.timeScale > 0f)
        {
            bool elevado = cuerpoJugador.bounds.min.y > alturaMuelle + .8f;
            permanenciaAltura = elevado == estabaElevado ? permanenciaAltura + Time.deltaTime : 0f;
            estabaElevado = elevado;
        }
        if (habilitarContratiempo && !SegundaFaseActiva && !EnTransicion && efectos != null && vida.VidaActual > 0 &&
            vida.VidaActual <= vida.VidaMaxima * umbralContratiempo)
        {
            StopAllCoroutines();
            LimpiarAtaques();
            StartCoroutine(Enfurecer());
        }
    }

    internal void RestaurarFase()
    {
        if (ProcesionAlcanzada) return;
        // Una vida de reserva conserva la fase del jefe sin repetir su entrada.
        SegundaFaseActiva = habilitarContratiempo && vida.VidaActual <= vida.VidaMaxima * umbralContratiempo;
        cuerpo.color = SegundaFaseActiva ? colorSegundaFase : colorInicial;
    }

    private IEnumerator Enfurecer()
    {
        EnTransicion = true;
        SegundaFaseActiva = true;
        FeedbackCombate.Emitir(this, colorSegundaFase, 8, 2f, vibracionTransicion);
        for (float t = 0f; t < duracionEnfurecimiento; t += Time.deltaTime)
        {
            pose = Mathf.Sin(t * 22f) > 0f ? carga : danio;
            cuerpo.color = Color.Lerp(colorInicial, colorSegundaFase, Mathf.PingPong(t * 4f, 1f));
            yield return null;
        }
        cuerpo.color = colorSegundaFase;
        pose = disparo;
        FeedbackCombate.Emitir(bocaMicrofono, RosadoParry, 5, 1.4f);
        yield return new WaitForSeconds(descansoTransicion);
        pose = reposo;
        EnTransicion = false;
        yield return Combate();
    }

    private void LimpiarAtaques()
    {
        audioAtaques?.Stop();
        siguienteNota = 0f;
        AmenazasSimultaneas = 0;
        if (presentacionProcesion != null)
            foreach (Transform n in presentacionProcesion.Notas) { n.gameObject.SetActive(false); Destroy(n.gameObject); }
        if (plataformas != null)
            foreach (var plataforma in plataformas)
                if (plataforma != null)
                {
                    plataforma.MostrarSobrecarga(false);
                    plataforma.DestacarRefugio(0f);
                }
        if (efectos == null) return;
        foreach (Transform hijo in efectos)
        {
            if (hijo == cable.transform || (aura != null && hijo == aura.transform) ||
                (visualParlantes != null && hijo == visualParlantes.transform) ||
                (visual != null && hijo == visual.transform) ||
                (brilloMicrofono != null && hijo == brilloMicrofono.transform)) continue;
            hijo.gameObject.SetActive(false);
            Destroy(hijo.gameObject);
        }
        MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
        MostrarAviso(senalesVerticales, parlanteVertical, false);
        parlanteVertical.enabled = cable.enabled = false;
        destelloHasta = 0f;
    }

    private void LateUpdate()
    {
        cuerpo.sprite = !FinalizandoPredicador && (Time.time < reaccionHasta || Expuesto) ? danio : pose;
        if (visualParlantes != null && visualParlantes.Listo) cable.enabled = false;
        cuerpo.color = vestidoPredicador ? new Color(1, 1, 1, opacidadCambio) : Expuesto ? new Color(1f, .9f, .6f, opacidadCambio) : new Color(colorInicial.r, colorInicial.g, colorInicial.b, opacidadCambio);
        escudoVisual.enabled = Protegido;
        escudoVisual.transform.position = cuerpo.bounds.center;
        escudoVisual.transform.localScale = new Vector3(2.2f, 2.7f, 1f);
        escudoVisual.color = new Color(.3f, .75f, 1f, .4f + .1f * Mathf.Sin(Time.time * 8f));
        if (brilloMicrofono != null)
        {
            bool disparando = Time.time < destelloHasta;
            brilloMicrofono.enabled = !EnTransicion && (pose == carga || disparando);
            brilloMicrofono.transform.position = bocaMicrofono.position;
            brilloMicrofono.transform.localScale = Vector3.one * (disparando ? .48f : .28f + .04f * Mathf.Sin(Time.time * 14f));
            brilloMicrofono.color = new Color(.4f, .9f, 1f, disparando ? .65f : .32f);
        }
        if (aura != null)
        {
            aura.enabled = ContratiempoActivo;
            aura.transform.position = cuerpo.bounds.center;
            aura.transform.localScale = Vector3.one * (2.4f + Mathf.Sin(Time.time * 4f) * .12f);
            aura.color = new Color(colorSegundaFase.r, colorSegundaFase.g, colorSegundaFase.b, .24f);
        }
        if (camara != null)
            camara.orthographicSize = Mathf.Max(semialtoArena, semialtoArena * (16f / 9f) / camara.aspect);
    }

    private void OnDisable()
    {
        voces?.Detener();
        audioAtaques?.Stop();
        CerrarProcesion();
        AvisoPatron?.Invoke("");
        vida.OnDanioRecibido -= Reaccionar;
        if (audioMusica != null && audioMusica.isPlaying) audioMusica.Stop();
        StopAllCoroutines();
        if (parryJugador != null) parryJugador.ProyectilDevuelto -= AlDevolverNota;
        AmenazasSimultaneas = 0;
        if (plataformas != null)
            foreach (var plataforma in plataformas) if (plataforma != null) plataforma.DetenerCombate();
        EnTransicion = false;
        cuerpo.color = colorInicial;
        escudo.Reiniciar();
        escudoVisual.enabled = false;
        cuerpo.sprite = vida.VidaActual == 0 ? danio : reposo;
        MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
        MostrarAviso(senalesVerticales, parlanteVertical, false);
        parlanteVertical.enabled = false;
        parlanteVertical.transform.localPosition = posicionParlanteVertical;
        parlanteHorizontal.transform.localPosition = posicionParlanteHorizontal;
        if (efectos != null)
        {
            efectos.gameObject.SetActive(false);
            Destroy(efectos.gameObject);
        }
        if (materialLineas != null) Destroy(materialLineas);
    }

    internal bool RecibirDisparo(int cantidad)
    {
        if (cantidad <= 0 || vida.VidaActual <= 0 || vida.EsInvulnerable) return false;
        if (!Expuesto) escudo.Registrar(disparosParaEscudo, ventanaDisparos, duracionEscudo, recargaEscudo);
        return vida.RecibirDanio(Expuesto ? cantidad : escudo.AjustarDanio(cantidad, reduccionDanioEscudo));
    }

    private void Reaccionar() => reaccionHasta = Time.time + 0.11f;

    private void AlDevolverNota(Bullet nota)
    {
        if (!NotaPropia(nota)) return;
        devoluciones++;
        escudo.Reiniciar();
        expuestoHasta = Time.time + recuperacionParry;
        AvisoPatron?.Invoke("<b>¡INTERRUMPIDO!</b>\nPadre Pasta queda expuesto. ¡Dispara!");
        visual.Impacto(bocaMicrofono.position, new Color(1f, .85f, .3f));
        voces?.Reproducir(MomentoVozJefe.Parry);
        if (ProcesionAlcanzada) AlParryPredicador();
    }

    private IEnumerator Combate()
    {
        voces.Reproducir(MomentoVozJefe.Entrada);
        if (!SegundaFaseActiva) yield return new WaitForSeconds(.85f);
        while (vida.VidaActual > 0)
        {
            yield return EsperarArenaLibre();
            while (Expuesto) yield return null;
            PatronActual = ElegirPatron();
            AmenazasSimultaneas = PatronActual is Patron.Cruce or Patron.AcordePartido ? 2 : 1;
            MaximoAmenazas = Mathf.Max(MaximoAmenazas, AmenazasSimultaneas);
            switch (PatronActual)
            {
                case Patron.Rafaga: rafagas = 0; yield return RafagaMicrofono(false); break;
                case Patron.Abanico: rafagas = 1; yield return RafagaMicrofono(false); break;
                case Patron.Baja: yield return NotaHorizontal(false); break;
                case Patron.Alta: yield return NotaHorizontal(true); break;
                case Patron.Plataforma: yield return NotaEnPlataforma(); break;
                case Patron.Caida: yield return CaidaParlante(); break;
                case Patron.Sobrecarga: yield return Sobrecargar(); break;
                case Patron.Cruce: yield return Cruce(); break;
                case Patron.Contrapunto: yield return Contrapunto(); break;
                case Patron.Redoble: yield return RedobleMicrofono(); break;
                case Patron.ReboteDeBorde: yield return ReboteDeBorde(); break;
                case Patron.AcordePartido: yield return AcordePartido(); break;
            }
            yield return EsperarArenaLibre();
            AmenazasSimultaneas = 0;
            AtaquesCompletados++;
            desdeCruce = PatronActual == Patron.Cruce ? 0 : desdeCruce + 1;
            ultimoPatron = PatronActual;
            for (int i = 0; i < antiguedad.Length; i++) antiguedad[i]++;
            antiguedad[(int)ultimoPatron] = 0;
            pose = reposo;
            while (Expuesto) yield return null;
            AvisoPatron?.Invoke("");
            yield return new WaitForSeconds(descansoEntrePatrones);
        }
    }

    private Patron ElegirPatron()
    {
        // Primero se presenta cada respuesta por separado, incluso si el jugador hace mucho daño.
        if (introduccion < Aprendizaje.Length) return Aprendizaje[introduccion++];
        if (ultimoPatron != Patron.Sobrecarga && System.Array.Exists(plataformas, p => p != null && p.SolicitaSobrecarga))
            return Patron.Sobrecarga;
        if (contrapuntos == 0 && vida.VidaActual <= vida.VidaMaxima * .8f) return Patron.Contrapunto;
        if (cruces == 0 && desdeCruce >= 2 && vida.VidaActual <= vida.VidaMaxima * umbralCombinaciones) return Patron.Cruce;
        if (permanenciaAltura > 4f && estabaElevado && antiguedad[(int)Patron.Plataforma] >= 3 &&
            ultimoPatron != Patron.Plataforma && PlataformaCercana() != null) return Patron.Plataforma;
        if (permanenciaAltura > 4f && !estabaElevado && antiguedad[(int)Patron.Baja] >= 3 &&
            ultimoPatron != Patron.Baja) return Patron.Baja;
        if (!acordePresentado) return Patron.AcordePartido;
        if (!redoblePresentado && ultimoPatron != Patron.Redoble) return Patron.Redoble;
        if (!rebotePresentado && ultimoPatron != Patron.ReboteDeBorde) return Patron.ReboteDeBorde;
        Patron elegido = Patron.Rafaga;
        float total = 0f;
        for (int i = 0; i < antiguedad.Length; i++)
        {
            Patron p = (Patron)i;
            float peso = PesoPatron(p);
            if (peso <= 0f) continue;
            total += peso;
            if (Random.value * total < peso) elegido = p;
        }
        return elegido;
    }

    private float PesoPatron(Patron patron)
    {
        if (patron == ultimoPatron) return 0f;
        bool elevado = cuerpoJugador.bounds.min.y > alturaMuelle + .8f;
        bool apoyos = PlataformaCercana() != null;
        if ((patron == Patron.Plataforma || patron == Patron.Sobrecarga || patron == Patron.Cruce) && !apoyos) return 0f;
        if (patron == Patron.Contrapunto && (introduccion < Aprendizaje.Length || vida.VidaActual > vida.VidaMaxima * .8f)) return 0f;
        if (patron == Patron.Cruce && (introduccion < Aprendizaje.Length || desdeCruce < 2 ||
            vida.VidaActual > vida.VidaMaxima * umbralCombinaciones)) return 0f;
        float peso = patron == Patron.Cruce ? (vida.VidaActual < vida.VidaMaxima * .3f ? 2.2f : 1.3f) : 1f;
        if (elevado && (patron == Patron.Plataforma || patron == Patron.Caida)) peso *= 2f;
        if (!elevado && (patron == Patron.Baja || patron == Patron.Cruce)) peso *= 2f;
        if (permanenciaAltura > 3f && (elevado ? patron == Patron.Plataforma || patron == Patron.Caida : patron == Patron.Baja)) peso *= 1.5f;
        if (patron == Patron.Redoble && elevado) peso *= 1.45f;
        if (patron == Patron.ReboteDeBorde && !elevado) peso *= 1.35f;
        return peso * (1f + Mathf.Min(antiguedad[(int)patron], 8) * .15f);
    }

    private IEnumerator EsperarArenaLibre()
    {
        while (HayNotasEnemigas()) yield return null;
    }

    private bool HayNotasEnemigas()
    {
        foreach (var bala in Bullet.Activas)
            if (NotaPropia(bala) && bala.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")) return true;
        return false;
    }

    private ParlanteFlotante ApoyoJugador()
    {
        if (!movimientoJugador.EnSueloVisual) return null;
        foreach (var p in plataformas)
            if (p != null && p.Disponible && Mathf.Abs(cuerpoJugador.bounds.min.y - p.Superficie.max.y) < .15f &&
                cuerpoJugador.bounds.max.x > p.Superficie.min.x && cuerpoJugador.bounds.min.x < p.Superficie.max.x) return p;
        return null;
    }

    private ParlanteFlotante PlataformaCercana()
    {
        ParlanteFlotante elegida = null;
        float distancia = float.PositiveInfinity;
        foreach (var p in plataformas)
        {
            if (p == null || !p.Disponible) continue;
            float d = Mathf.Abs(p.transform.position.x - cuerpoJugador.bounds.center.x);
            if (d < distancia) { distancia = d; elegida = p; }
        }
        return elegida;
    }

    private IEnumerator PrepararSiguiente(float avisoSiguiente)
    {
        float restante = 0f;
        foreach (Bullet bala in Bullet.Activas)
            if (bala != null && bala.gameObject.layer == LayerMask.NameToLayer("EnemyBullet") &&
                bala.transform.IsChildOf(efectos)) restante = Mathf.Max(restante, bala.SegundosRestantes);
        // El aviso puede solaparse con el viaje anterior, pero la siguiente descarga espera
        // a despejar la arena para no exigir saltar y agacharse simultáneamente.
        yield return new WaitForSeconds(Mathf.Max((SegundaFaseActiva ? descansoFinal : descanso) * factorIntervalos,
            restante - avisoSiguiente + .12f));
    }

    // La primera fase alterna ráfagas celestes y abanicos de tres notas.
    // La segunda dirige ambos patrones y amplía el abanico, conservando el centro rosado.
    private IEnumerator RafagaMicrofono(bool alta)
    {
        bool abanico = rafagas++ % 2 == 1;
        int version = devoluciones;
        for (int repeticion = 0; repeticion < (abanico ? repeticionesAbanico : 1); repeticion++)
        {
            if (version != devoluciones) yield break;
            // Cada salva fija un blanco nuevo; después del aviso nunca vuelve a seguir a Mateo.
            Vector2 origen = bocaMicrofono.position;
            Vector2 blanco = cuerpoJugador.bounds.center;
            Vector2 rumbo = abanico || alta ? (blanco - origen).normalized
                : new Vector2(Mathf.Min(-.8f, blanco.x - origen.x), Mathf.Min(0f, blanco.y - origen.y)).normalized;
            if (rumbo.x > -.2f) rumbo = new Vector2(-.2f, rumbo.y).normalized;
            int lados = abanico ? (SegundaFaseActiva ? ladosAbanicoSegundaFase : 1) : 0;
            Vector2[] rumbos = new Vector2[lados * 2 + 1];
            for (int i = 0; i < rumbos.Length; i++) rumbos[i] = Rotar(rumbo, (i - lados) * aperturaAbanico);
            pose = carga;
            AvisoPatron?.Invoke(abanico ? "<b>ABANICO · DOS LLAMADOS</b>\nEl centro rosado se puede devolver." : "<b>RÁFAGA CELESTE</b>\nCambia de altura o esquiva la trayectoria.");
            GameObject aviso = new GameObject("Trayectoria del micrófono");
            aviso.transform.SetParent(efectos, false);
            foreach (Vector2 r in rumbos)
                DibujarFlechas(aviso.transform, origen, r, Alcance(origen, r), (abanico && r == rumbo) || (SegundaFaseActiva && !abanico), Advertencia(avisoMicrofono));
            for (float t = 0f; t < Advertencia(avisoMicrofono) && version == devoluciones; t += Time.deltaTime)
            {
                visual.Cargar(origen, t / Advertencia(avisoMicrofono));
                yield return null;
            }
            aviso.SetActive(false);
            Destroy(aviso);
            if (version != devoluciones) yield break;

            float duracion = 0f;
            float rapidez = Rapidez(velocidadFrontal);
            if (abanico)
            {
                pose = disparo;
                if (repeticion == 0) voces?.Reproducir(MomentoVozJefe.AtaquePotente);
                foreach (Vector2 r in rumbos)
                {
                    float viaje = Alcance(origen, r) / rapidez;
                    duracion = Mathf.Max(duracion, viaje);
                    Bullet nota = Lanzar(notaCeleste, origen, r, rapidez, danioFrontal, viaje);
                    bool rosada = r == rumbo;
                    nota.PermiteParry = rosada;
                    if (rosada) PintarRosada(nota);
                }
                FeedbackCombate.Emitir(bocaMicrofono, RosadoParry, 5, 1.6f, vibracionAtaquePotente);
                visual.Disparo(origen, rumbo, RosadoParry);
                yield return new WaitForSeconds(Intervalo);
            }
            else
            {
                duracion = Alcance(origen, rumbo) / rapidez;
                for (int i = 0; i < (SegundaFaseActiva ? notasSegundaFase : notasPorRafaga); i++)
                {
                    if (version != devoluciones) yield break;
                    pose = disparo;
                    Bullet nota = Lanzar(notaCeleste, origen, rumbo, rapidez, danioFrontal, duracion);
                    nota.PermiteParry = SegundaFaseActiva;
                    if (nota.PermiteParry) PintarRosada(nota);
                    FeedbackCombate.Emitir(bocaMicrofono, new Color32(88, 240, 255, 255), 3, 1.2f);
                    visual.Disparo(origen, rumbo, new Color(.35f, .85f, 1f));
                    yield return new WaitForSeconds(Intervalo * 0.6f);
                    pose = carga;
                    yield return new WaitForSeconds(Intervalo * 0.4f);
                }
            }

            pose = reposo;
            yield return new WaitForSeconds(SegundaFaseActiva ? duracion : Mathf.Min(duracion, recuperacionMicrofono));
        }
    }

    private IEnumerator Cargar(Vector2 origen, float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            visual.Cargar(origen, Mathf.Clamp01(t / duracion));
            yield return null;
        }
    }

    // Distancia que recorre una nota hasta salir por la izquierda del muelle o tocar el suelo.
    private float Alcance(Vector2 origen, Vector2 rumbo)
    {
        float horizontal = rumbo.x < -0.01f ? (origen.x - limitesMuelle.x + 1f) / -rumbo.x : 30f;
        float vertical = rumbo.y < -0.01f ? (alturaMuelle - origen.y) / rumbo.y : float.PositiveInfinity;
        if (rumbo.y > .01f && camara != null)
            vertical = (camara.transform.position.y + camara.orthographicSize + .5f - origen.y) / rumbo.y;
        return Mathf.Min(horizontal, vertical, 30f);
    }

    private void DibujarFlechas(Transform padre, Vector2 origen, Vector2 rumbo, float alcance, bool rosada, float duracion)
    {
        var linea = new GameObject(rosada ? "Trayectoria parry" : "Trayectoria esquivar").AddComponent<LineRenderer>();
        linea.transform.SetParent(padre, false);
        linea.sharedMaterial = materialLineas;
        linea.sortingOrder = 12;
        linea.positionCount = 2;
        linea.widthMultiplier = anchoTrayectoria;
        Color color = rosada ? RosadoParry : new Color(1f, .7f, .25f);
        color.a = opacidadTrayectoria;
        linea.startColor = linea.endColor = color;
        linea.SetPosition(0, origen);
        linea.SetPosition(1, origen + rumbo.normalized * alcance);
        linea.gameObject.AddComponent<AvisoDisparoPadrePasta>().Configurar(linea, duracion, particulasPorLinea);
    }

    private void PintarRosada(Bullet nota)
    {
        var imagen = nota.GetComponent<SpriteRenderer>();
        if (notaRosada != null) imagen.sprite = notaRosada;
        else imagen.color = RosadoParry;
    }

    private static Vector2 Rotar(Vector2 v, float grados) => Quaternion.Euler(0f, 0f, grados) * v;

    private IEnumerator CaidaParlante()
    {
        pose = avisoVertical;
        ParlanteFlotante plataforma = ApoyoJugador();
        float piso = plataforma != null ? plataforma.Superficie.max.y : alturaMuelle;
        float elevacionOndas = plataforma != null ? .65f : .3f;
        if (plataforma != null) plataforma.Fijar(Advertencia(avisoCaida) + duracionCaida + .5f);
        AvisoPatron?.Invoke(plataforma != null ? "<b>CAÍDA SOBRE TU PARLANTE</b>\nBaja y agáchate o cambia de apoyo." : "<b>MUÉVETE · CAÍDA</b>\nDespués, salta las ondas del suelo.");
        float x = Mathf.Clamp(cuerpoJugador.bounds.center.x, limitesMuelle.x + 1.1f, limitesMuelle.y - 1.1f);
        Vector3 origen = new Vector3(x, 3.22f, 0f);
        Transform soporte = parlanteVertical.transform;
        soporte.position = origen;
        parlanteVertical.enabled = true;
        visualParlantes?.PrepararSuspendido(Advertencia(avisoCaida));
        senalesVerticales.transform.position = new Vector3(x, piso, 0f);
        MostrarAviso(senalesVerticales, parlanteVertical, true);
        cable.enabled = true;
        ActualizarCable();
        GameObject ondas = new GameObject("Trayectorias del aterrizaje");
        ondas.transform.SetParent(efectos, false);
        if (ondasAlAterrizar)
            foreach (float lado in new[] { -1f, 1f })
                DibujarFlechas(ondas.transform, new Vector2(x, piso + elevacionOndas), Vector2.right * lado,
                    Mathf.Abs((lado < 0 ? limitesMuelle.x - .5f : limitesMuelle.y + .5f) - x), false,
                    Advertencia(avisoCaida) + duracionCaida);
        yield return Cargar(origen, Advertencia(avisoCaida));

        bool golpeado = false;
        for (float t = 0f; t < duracionCaida;)
        {
            yield return new WaitForFixedUpdate();
            t += Time.fixedDeltaTime;
            float avance = Mathf.Clamp01(t / duracionCaida);
            Bounds recorrido = parlanteVertical.bounds;
            soporte.position = new Vector3(x, Mathf.Lerp(origen.y, piso, avance * avance), 0f);
            ActualizarCable();
            recorrido.Encapsulate(parlanteVertical.bounds);
            recorrido.Expand(new Vector3(-0.24f, -0.08f, 0f));
            if (!golpeado && recorrido.Intersects(cuerpoJugador.bounds))
                golpeado = jugador.RecibirDanio(danioCaida);
        }

        voces.Reproducir(MomentoVozJefe.AtaquePotente);
        SonarGolpeParlante();
        FeedbackCombate.Emitir(soporte, new Color32(255, 174, 74, 255), 6, 2f, vibracionAtaquePotente);
        visual.Impacto(soporte.position, new Color(1f, .7f, .25f));
        visualParlantes?.ImpactarSuspendido();
        ondas.SetActive(false);
        Destroy(ondas);
        if (ondasAlAterrizar) LanzarOndasDesde(x, piso, elevacionOndas);
        MostrarAviso(senalesVerticales, parlanteVertical, false);
        for (float t = 0f; t < 0.46f;)
        {
            yield return null;
            t += Time.deltaTime;
            soporte.position = Vector3.Lerp(new Vector3(x, piso, 0f), origen, Mathf.SmoothStep(0f, 1f, t / 0.46f));
            ActualizarCable();
        }
        parlanteVertical.enabled = false;
        cable.enabled = false;
    }

    // Dos notas pequeñas salen por el suelo desde donde cayó el parlante: hay que saltarlas.
    private void LanzarOndas(float x)
    {
        LanzarOndasDesde(x, alturaMuelle);
    }

    private void LanzarOndasDesde(float x, float piso, float elevacion = .3f)
    {
        Vector2 origen = new Vector2(x, piso + elevacion);
        foreach (float lado in new[] { -1f, 1f })
        {
            float borde = lado < 0f ? limitesMuelle.x - 0.5f : limitesMuelle.y + 0.5f;
            float viaje = Mathf.Abs(borde - x) / Rapidez(velocidadOndas);
            if (viaje < 0.05f) continue;
            Bullet onda = Lanzar(notaNaranja, origen, new Vector2(lado, 0f), Rapidez(velocidadOndas), danioCaida, viaje);
            onda.PermiteParry = false;
            AjustarNota(onda, .19f * escalaOndas);
            onda.GetComponent<SpriteRenderer>().flipX = lado > 0f;
        }
    }

    private void ActualizarCable()
    {
        Vector3 punta = parlanteVertical.bounds.center;
        punta.y = parlanteVertical.bounds.max.y - 0.06f;
        cable.SetPosition(0, new Vector3(punta.x, 5.16f, 0f));
        cable.SetPosition(1, punta);
    }

    private IEnumerator NotaDelBorde()
    {
        // Primero baja (se salta) y la siguiente alta (se esquiva agachado), y así sucesivamente.
        bool alta = alternarNotaAlta && notasDelBorde++ % 2 == 1;
        yield return NotaHorizontal(alta);
    }

    private IEnumerator NotaHorizontal(bool alta)
    {
        yield return NotaCarril(alta ? AlturaNotaAlta() : alturaMuelle + .36f,
            alta ? FranjaEsquiva.RadioAlto(movimientoJugador) : .22f,
            alta ? "<b>AGÁCHATE</b>\nLa nota alta pasa sobre tu cabeza." : "<b>SALTA O SUBE</b>\nLa nota baja recorre el muelle.");
    }

    private IEnumerator NotaEnPlataforma()
    {
        var plataforma = ApoyoJugador() ?? PlataformaCercana();
        if (plataforma == null) { yield return NotaHorizontal(false); yield break; }
        float altura = plataforma.Superficie.max.y + movimientoJugador.AlturaVulnerableDePie * .5f;
        yield return NotaCarril(altura, .22f, "<b>CAMBIA DE ALTURA</b>\nLa nota naranja mantiene el carril anunciado.");
    }

    private IEnumerator NotaCarril(float altura, float radio, string mensaje, bool? bordeDerecho = null)
    {
        pose = avisoHorizontal;
        AvisoPatron?.Invoke(mensaje);
        // Si Mateo está junto al parlante, usa el borde opuesto: nunca aparece dentro de su hitbox
        // ni lo alcanza al aterrizar antes de que pueda agacharse después de una ráfaga.
        bool desdeDerecha = bordeDerecho ?? (Mathf.Abs(jugador.transform.position.x - (limitesMuelle.x + .85f)) < 2.5f);
        Vector2 rumbo = desdeDerecha ? Vector2.left : Vector2.right;
        Vector2 origen = new Vector2(desdeDerecha ? limitesMuelle.y - .85f : limitesMuelle.x + .85f,
            altura);
        parlanteHorizontal.transform.position = new Vector2(desdeDerecha ? limitesMuelle.y - .43f : limitesMuelle.x + .43f,
            Mathf.Max(alturaMuelle, altura - .36f));
        parlanteHorizontal.flipX = desdeDerecha;
        senalesHorizontales.transform.position = origen;
        MostrarAviso(senalesHorizontales, parlanteHorizontal, true);
        GameObject aviso = new GameObject("Trayectoria del borde");
        aviso.transform.SetParent(efectos, false);
        float recorrido = desdeDerecha ? origen.x - limitesMuelle.x + .5f : limitesMuelle.y - origen.x + .5f;
        DibujarFlechas(aviso.transform, origen, rumbo, recorrido, false, Advertencia(avisoBorde));
        visualParlantes?.PrepararHorizontal(origen, Advertencia(avisoBorde));
        yield return Cargar(origen, Advertencia(avisoBorde));
        aviso.SetActive(false);
        Destroy(aviso);

        MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
        pose = disparo;
        float viaje = recorrido / Rapidez(velocidadBorde);
        Bullet nota = Lanzar(notaNaranja, origen, rumbo, Rapidez(velocidadBorde), danioBorde, viaje);
        visualParlantes?.DispararHorizontal(origen);
        nota.PermiteParry = false;
        AjustarNota(nota, radio);
        nota.GetComponent<SpriteRenderer>().flipX = !desdeDerecha;
        FeedbackCombate.Emitir(parlanteHorizontal, new Color32(255, 174, 74, 255), 4);
        visual.Disparo(origen, rumbo, new Color(1f, .7f, .25f), false);
        yield return new WaitForSeconds(0.25f);
        pose = reposo;
        yield return new WaitForSeconds(Mathf.Min(recuperacionBorde, Mathf.Max(0f, viaje - .25f)));
    }

    private IEnumerator Contrapunto()
    {
        contrapuntos++;
        bool desdeDerecha = cuerpoJugador.bounds.center.x < (limitesMuelle.x + limitesMuelle.y) * .5f;
        Vector2 rumbo = desdeDerecha ? Vector2.left : Vector2.right;
        float x = desdeDerecha ? limitesMuelle.y - .85f : limitesMuelle.x + .85f;
        float recorrido = desdeDerecha ? x - limitesMuelle.x + .5f : limitesMuelle.y - x + .5f;
        AvisoPatron?.Invoke("<b>SÍNCOPA · BAJA, ALTA, BAJA</b>\nUn salto corto, agáchate y salta.");
        for (int i = 0; i < 3; i++)
        {
            bool alta = i == 1;
            Vector2 origen = new Vector2(x, alta ? AlturaNotaAlta() : alturaMuelle + .36f);
            float aviso = i == 0 ? avisoBorde : intervaloContrapunto;
            parlanteHorizontal.transform.position = new Vector2(desdeDerecha ? limitesMuelle.y - .43f : limitesMuelle.x + .43f,
                Mathf.Max(alturaMuelle, origen.y - .36f));
            parlanteHorizontal.flipX = desdeDerecha;
            senalesHorizontales.transform.position = origen;
            MostrarAviso(senalesHorizontales, parlanteHorizontal, true);
            var guia = new GameObject("Trayectoria de síncopa " + (i + 1));
            guia.transform.SetParent(efectos, false);
            DibujarFlechas(guia.transform, origen, rumbo, recorrido, false, aviso);
            visualParlantes?.PrepararHorizontal(origen, aviso);
            pose = avisoHorizontal;
            yield return Cargar(origen, aviso);
            guia.SetActive(false); Destroy(guia);
            MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
            Bullet nota = Lanzar(notaNaranja, origen, rumbo, velocidadBorde, danioBorde, recorrido / velocidadBorde);
            nota.PermiteParry = false;
            AjustarNota(nota, alta ? FranjaEsquiva.RadioAlto(movimientoJugador) : .22f);
            nota.GetComponent<SpriteRenderer>().flipX = !desdeDerecha;
            visualParlantes?.DispararHorizontal(origen);
            visual.Disparo(origen, rumbo, new Color(1f,.7f,.25f), false);
            pose = disparo;
        }
    }

    private IEnumerator Sobrecargar()
    {
        var plataforma = System.Array.Find(plataformas, p => p != null && p.Disponible && p.Rol == ParlanteFlotante.Funcion.Sobrecarga);
        if (plataforma == null) { yield return NotaHorizontal(false); yield break; }
        plataforma.Fijar(avisoSobrecarga + .2f);
        pose = avisoHorizontal;
        AvisoPatron?.Invoke("<b>PARLANTE SOBRECARGADO</b>\nSalta las ondas o baja y agáchate.");
        Vector2 origen = new Vector2(plataforma.Superficie.center.x, plataforma.Superficie.max.y + .55f);
        var aviso = new GameObject("Trayectorias de sobrecarga");
        aviso.transform.SetParent(efectos, false);
        foreach (float lado in new[] { -1f, 1f })
            DibujarFlechas(aviso.transform, origen, Vector2.right * lado,
                Mathf.Abs((lado < 0f ? limitesMuelle.x - .5f : limitesMuelle.y + .5f) - origen.x), false, avisoSobrecarga);
        for (float t = 0f; t < avisoSobrecarga; t += Time.deltaTime)
        {
            plataforma.MostrarSobrecarga(true, t / avisoSobrecarga);
            visual.Cargar(origen, t / avisoSobrecarga);
            yield return null;
        }
        plataforma.MostrarSobrecarga(false);
        aviso.SetActive(false);
        Destroy(aviso);
        voces.Reproducir(MomentoVozJefe.AtaquePotente);
        SonarGolpeParlante();
        LanzarOndasDesde(origen.x, plataforma.Superficie.max.y, .55f);
        visual.Impacto(origen, new Color(1f, .55f, .1f));
        pose = reposo;
    }

    private IEnumerator Cruce()
    {
        // El apoyo se fija durante la descarga. Según su altura se alcanza con salto o doble salto.
        // Las notas pasan por debajo: la salida no exige parry ni dash.
        ParlanteFlotante refugio = null;
        float distancia = float.PositiveInfinity;
        foreach (var p in plataformas)
        {
            if (p == null || !p.Disponible || p.Rol == ParlanteFlotante.Funcion.Movil) continue;
            float d = Mathf.Abs(p.Superficie.center.x - cuerpoJugador.bounds.center.x);
            if (d < distancia) { distancia = d; refugio = p; }
        }
        if (refugio == null) { yield return NotaHorizontal(false); yield break; }
        refugio.Fijar(avisoCruce + 3.5f);
        RefugioCruce = new Vector2(refugio.Superficie.center.x, refugio.Superficie.max.y);
        Vector2 origen = bocaMicrofono.position;
        bool abanico = cruces++ % 2 == 0;
        Vector2 superior = (RefugioCruce + Vector2.down * .75f - origen).normalized;
        Vector2 rumbo = abanico ? Rotar(superior, aperturaAbanico) : superior;
        Vector2[] rumbos = abanico ? new[] { superior, rumbo, Rotar(rumbo, aperturaAbanico) } : new[] { rumbo };
        bool desdeDerecha = cuerpoJugador.bounds.center.x < (limitesMuelle.x + limitesMuelle.y) * .5f;
        Vector2 borde = new Vector2(desdeDerecha ? limitesMuelle.y - .85f : limitesMuelle.x + .85f, alturaMuelle + .36f);
        Vector2 direccionBorde = desdeDerecha ? Vector2.left : Vector2.right;
        float recorrido = desdeDerecha ? borde.x - limitesMuelle.x + .5f : limitesMuelle.y - borde.x + .5f;
        var aviso = new GameObject("Trayectorias del cruce");
        aviso.transform.SetParent(efectos, false);
        foreach (var r in rumbos) DibujarFlechas(aviso.transform, origen, r, Alcance(origen, r), abanico && r == rumbo, avisoCruce);
        DibujarFlechas(aviso.transform, borde, direccionBorde, recorrido, false, avisoCruce);
        var salida = new GameObject("Apoyo seguro del cruce").AddComponent<SpriteRenderer>();
        salida.transform.SetParent(aviso.transform, false);
        salida.sprite = FeedbackCombate.Aro;
        salida.sharedMaterial = materialLineas;
        salida.sortingOrder = 13;
        salida.transform.position = RefugioCruce;
        salida.transform.localScale = new Vector3(2.3f, .3f, 1f);
        salida.color = new Color(.25f, 1f, .55f, .85f);
        parlanteHorizontal.transform.position = new Vector2(desdeDerecha ? limitesMuelle.y - .43f : limitesMuelle.x + .43f, alturaMuelle);
        parlanteHorizontal.flipX = desdeDerecha;
        MostrarAviso(senalesHorizontales, parlanteHorizontal, true);
        senalesHorizontales.transform.position = borde;
        visualParlantes?.PrepararHorizontal(borde, avisoCruce);
        pose = carga;
        AvisoPatron?.Invoke(abanico ? "<b>CRUCE · SUBE AL APOYO VERDE</b>\nEl abanico y la nota baja pasan por debajo." :
            "<b>CRUCE · SUBE AL APOYO VERDE</b>\nLa ráfaga y la nota baja pasan por debajo.");
        yield return Cargar(origen, avisoCruce);
        aviso.SetActive(false);
        Destroy(aviso);
        MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
        pose = disparo;
        voces?.Reproducir(MomentoVozJefe.AtaquePotente);
        Bullet baja = Lanzar(notaNaranja, borde, direccionBorde, velocidadBorde, danioBorde, recorrido / velocidadBorde);
        visualParlantes?.DispararHorizontal(borde);
        baja.PermiteParry = false;
        AjustarNota(baja, .22f);
        baja.GetComponent<SpriteRenderer>().flipX = !desdeDerecha;
        for (int salva = 0; salva < (abanico ? 1 : notasPorRafaga); salva++)
        {
            foreach (var r in rumbos)
            {
                Bullet nota = Lanzar(notaCeleste, origen, r, velocidadFrontal, danioFrontal, Alcance(origen, r) / velocidadFrontal);
                nota.PermiteParry = abanico && r == rumbo;
                if (nota.PermiteParry) PintarRosada(nota);
            }
            visual.Disparo(origen, rumbo, abanico ? RosadoParry : new Color(.35f, .85f, 1f));
            if (!abanico) yield return new WaitForSeconds(Intervalo);
        }
    }

    // Altura de pie de Mateo, aunque en este momento esté agachado.
    private float AlturaDePie()
    {
        float alto = cuerpoJugador.bounds.size.y;
        return movimientoJugador != null && movimientoJugador.Agachado ? alto / PlayerMovement.AlturaAgachado : alto;
    }

    // Entre la cabeza de Mateo agachado y la cabeza de Mateo de pie.
    private float AlturaNotaAlta()
    {
        return FranjaEsquiva.AlturaAlta(alturaMuelle, movimientoJugador);
    }

    private static void MostrarAviso(GameObject senales, SpriteRenderer parlante, bool activo)
    {
        senales.SetActive(activo);
        parlante.color = activo ? Color.white : ParlanteEnEspera;
    }

    private Bullet Lanzar(Sprite nota, Vector2 origen, Vector2 direccion, float rapidez, int impacto, float duracion)
    {
        Bullet proyectil = Instantiate(notaPrefab, origen, Quaternion.identity, presentacionProcesion != null ? presentacionProcesion.Notas : efectos);
        proyectil.DispararNota(nota, direccion, rapidez, impacto, duracion);
        if (ProcesionAlcanzada && plataformas != null)
            foreach (var apoyo in plataformas) apoyo.ConfigurarPasoNota(proyectil, nota == notaCeleste);
        AjustarNota(proyectil, .19f);
        if (((Vector2)bocaMicrofono.position - origen).sqrMagnitude < .01f) destelloHasta = Time.time + .1f;
        Color tono = nota == notaRosada && notaRosada != null ? RosadoParry :
            nota == notaNaranja ? new Color(1f, .7f, .25f) : new Color(.35f, .85f, 1f);
        proyectil.gameObject.AddComponent<VisualNotaPadrePasta>().Configurar(materialLineas, duracionEstela, visual, particulasViajePorSegundo, tono);
        SonarNota(nota == notaNaranja);
        return proyectil;
    }

    private void SonarNota(bool grave)
    {
        // Un abanico o una fila de notas produce un solo acento de salida.
        if (audioAtaques == null || Time.time < siguienteNota || SesionJuego.EnPausa || Time.timeScale <= 0f) return;
        siguienteNota = Time.time + .09f;
        audioAtaques.pitch = grave ? .8f : 1f;
        audioAtaques.PlayOneShot(BancoAudioTorneo.NotaLanzamiento, volumenAtaques);
        if (grave && ProcesionAlcanzada && voces?.Reproducir(MomentoVozJefe.AtaquePotente) == true) return;
        voces?.Reproducir(MomentoVozJefe.Ataque);
    }

    private void SonarGolpeParlante()
    {
        if (audioAtaques == null || SesionJuego.EnPausa || Time.timeScale <= 0f) return;
        audioAtaques.pitch = .72f;
        audioAtaques.PlayOneShot(BancoAudioTorneo.GolpeJefe, volumenAtaques);
    }

    private void AjustarNota(Bullet nota, float radio) => FranjaEsquiva.AjustarProyectil(nota, radio * escalaNotas);
}
