using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Health), typeof(SpriteRenderer))]
public sealed class PadrePasta : MonoBehaviour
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
    [SerializeField, Min(0.7f)] private float avisoCaida = 1.1f;
    [SerializeField, Min(0.2f)] private float duracionCaida = 0.42f;
    [SerializeField, Min(1)] private int danioCaida = 1;
    [Tooltip("Al aterrizar, el parlante suelta una nota por el suelo hacia cada lado.")]
    [SerializeField] private bool ondasAlAterrizar = true;
    [SerializeField, Min(1f)] private float velocidadOndas = 6f;
    [SerializeField, Range(0.5f, 2f)] private float escalaOndas = 1.2f;

    [Header("Parlante del borde")]
    [SerializeField, Min(0.7f)] private float avisoBorde = 1.05f;
    [SerializeField, Min(4f)] private float velocidadBorde = 8f;
    [SerializeField, Min(1)] private int danioBorde = 1;
    [Tooltip("Alterna notas bajas (se saltan) y altas (se esquivan agachado).")]
    [SerializeField] private bool alternarNotaAlta = true;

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
    [SerializeField, Range(.02f, .15f)] private float anchoTrayectoria = .055f;
    [SerializeField, Range(.05f, .5f)] private float opacidadTrayectoria = .24f;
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

    private float Rapidez(float valor) => valor * (SegundaFaseActiva ? Mathf.Max(1f, multiplicadorVelocidad) : 1f);
    private float Advertencia(float valor) => SegundaFaseActiva
        ? Mathf.Max(avisoMinimo, valor * multiplicadorAviso) : valor;
    private float Intervalo => Mathf.Max(.04f, intervaloRafaga) * Mathf.Clamp(factorIntervalos, .4f, 1f) /
        (SegundaFaseActiva ? Mathf.Max(1f, multiplicadorCadencia) : 1f);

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
    private PlayerMovement movimientoJugador;
    private int notasDelBorde;
    private int rafagas;

    private void Awake()
    {
        vida = GetComponent<Health>();
        cuerpo = GetComponent<SpriteRenderer>();
        pose = reposo;
        colorInicial = cuerpo.color;
        posicionParlanteVertical = parlanteVertical.transform.localPosition;
        posicionParlanteHorizontal = parlanteHorizontal.transform.localPosition;
    }

    private void OnEnable() => vida.OnDanioRecibido += Reaccionar;

    private void Start()
    {
        GameObject mateo = GameObject.FindGameObjectWithTag("Player");
        if (mateo == null || !mateo.TryGetComponent(out jugador) || !mateo.TryGetComponent(out cuerpoJugador))
            return;
        movimientoJugador = mateo.GetComponent<PlayerMovement>();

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
        StartCoroutine(Combate());
    }

    private void Update()
    {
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
        foreach (Transform hijo in efectos)
        {
            if (hijo == cable.transform || (aura != null && hijo == aura.transform) ||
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
        cuerpo.sprite = pose;
        escudoVisual.enabled = false; // El escudo conserva su reducción de daño, sin aro alrededor del cuerpo.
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
            aura.enabled = SegundaFaseActiva;
            aura.transform.position = cuerpo.bounds.center;
            aura.transform.localScale = Vector3.one * (2.4f + Mathf.Sin(Time.time * 4f) * .12f);
            aura.color = new Color(colorSegundaFase.r, colorSegundaFase.g, colorSegundaFase.b, .24f);
        }
        if (camara != null)
            camara.orthographicSize = Mathf.Max(semialtoArena, semialtoArena * (16f / 9f) / camara.aspect);
    }

    private void OnDisable()
    {
        AvisoPatron?.Invoke("");
        vida.OnDanioRecibido -= Reaccionar;
        StopAllCoroutines();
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
        escudo.Registrar(disparosParaEscudo, ventanaDisparos, duracionEscudo, recargaEscudo);
        return vida.RecibirDanio(escudo.AjustarDanio(cantidad, reduccionDanioEscudo));
    }

    private void Reaccionar() => reaccionHasta = Time.time + 0.11f;

    private IEnumerator Combate()
    {
        if (!SegundaFaseActiva) yield return new WaitForSeconds(.85f);
        while (vida.VidaActual > 0)
        {
            yield return RafagaMicrofono(SegundaFaseActiva);
            yield return PrepararSiguiente(Advertencia(avisoBorde));
            yield return NotaHorizontal(alternarNotaAlta);
            yield return PrepararSiguiente(Advertencia(avisoCaida));
            pose = avisoVertical;
            yield return CaidaParlante();
            pose = reposo;
            yield return PrepararSiguiente(Advertencia(avisoBorde));
            yield return NotaHorizontal(false);
            yield return PrepararSiguiente(Advertencia(avisoMicrofono));
        }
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
        Vector2 origen = bocaMicrofono.position;
        Vector2 blanco = cuerpoJugador.bounds.center;
        bool abanico = rafagas++ % 2 == 1;
        Vector2 rumbo = abanico || alta
            ? (blanco - origen).normalized
            : new Vector2(Mathf.Min(-0.8f, blanco.x - origen.x), Mathf.Min(0f, blanco.y - origen.y)).normalized;
        if (rumbo.x > -0.2f) rumbo = new Vector2(-0.2f, rumbo.y).normalized;

        int lados = abanico ? (SegundaFaseActiva ? ladosAbanicoSegundaFase : 1) : 0;
        Vector2[] rumbos = new Vector2[lados * 2 + 1];
        for (int i = 0; i < rumbos.Length; i++)
            rumbos[i] = Rotar(rumbo, (i - lados) * aperturaAbanico);

        for (int repeticion = 0; repeticion < (abanico ? repeticionesAbanico : 1); repeticion++)
        {
            pose = carga;
            GameObject aviso = new GameObject("Trayectoria del micrófono");
            aviso.transform.SetParent(efectos, false);
            foreach (Vector2 r in rumbos)
                DibujarFlechas(aviso.transform, origen, r, Alcance(origen, r), (abanico && r == rumbo) || (SegundaFaseActiva && !abanico), Advertencia(avisoMicrofono));
            yield return Cargar(origen, Advertencia(avisoMicrofono));
            aviso.SetActive(false);
            Destroy(aviso);

            float duracion = 0f;
            float rapidez = Rapidez(velocidadFrontal);
            if (abanico)
            {
                pose = disparo;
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
        AvisoPatron?.Invoke("<b>MUÉVETE · CAÍDA</b>\nDespués, salta las ondas del suelo.");
        float x = Mathf.Clamp(cuerpoJugador.bounds.center.x, limitesMuelle.x + 1.1f, limitesMuelle.y - 1.1f);
        Vector3 origen = new Vector3(x, 3.22f, 0f);
        Transform soporte = parlanteVertical.transform;
        soporte.position = origen;
        parlanteVertical.enabled = true;
        senalesVerticales.transform.position = new Vector3(x, alturaMuelle, 0f);
        MostrarAviso(senalesVerticales, parlanteVertical, true);
        cable.enabled = true;
        ActualizarCable();
        GameObject ondas = new GameObject("Trayectorias del aterrizaje");
        ondas.transform.SetParent(efectos, false);
        if (ondasAlAterrizar)
            foreach (float lado in new[] { -1f, 1f })
                DibujarFlechas(ondas.transform, new Vector2(x, alturaMuelle + .3f), Vector2.right * lado,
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
            soporte.position = new Vector3(x, Mathf.Lerp(origen.y, alturaMuelle, avance * avance), 0f);
            ActualizarCable();
            recorrido.Encapsulate(parlanteVertical.bounds);
            recorrido.Expand(new Vector3(-0.24f, -0.08f, 0f));
            if (!golpeado && recorrido.Intersects(cuerpoJugador.bounds))
                golpeado = jugador.RecibirDanio(danioCaida);
        }

        FeedbackCombate.Emitir(soporte, new Color32(245, 91, 207, 255), 6, 2f, vibracionAtaquePotente);
        visual.Impacto(soporte.position, new Color(1f, .7f, .25f));
        ondas.SetActive(false);
        Destroy(ondas);
        if (ondasAlAterrizar) LanzarOndas(x);
        MostrarAviso(senalesVerticales, parlanteVertical, false);
        for (float t = 0f; t < 0.46f;)
        {
            yield return null;
            t += Time.deltaTime;
            soporte.position = Vector3.Lerp(new Vector3(x, alturaMuelle, 0f), origen, Mathf.SmoothStep(0f, 1f, t / 0.46f));
            ActualizarCable();
        }
        parlanteVertical.enabled = false;
        cable.enabled = false;
    }

    // Dos notas pequeñas salen por el suelo desde donde cayó el parlante: hay que saltarlas.
    private void LanzarOndas(float x)
    {
        Vector2 origen = new Vector2(x, alturaMuelle + 0.3f);
        foreach (float lado in new[] { -1f, 1f })
        {
            float borde = lado < 0f ? limitesMuelle.x - 0.5f : limitesMuelle.y + 0.5f;
            float viaje = Mathf.Abs(borde - x) / Rapidez(velocidadOndas);
            if (viaje < 0.05f) continue;
            Bullet onda = Lanzar(notaNaranja, origen, new Vector2(lado, 0f), Rapidez(velocidadOndas), danioCaida, viaje);
            onda.PermiteParry = false;
            FranjaEsquiva.AjustarProyectil(onda, .19f * escalaOndas);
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
        pose = avisoHorizontal;
        AvisoPatron?.Invoke(alta ? "<b>AGÁCHATE</b>\nLa nota alta pasa sobre tu cabeza." : "<b>SALTA O MUÉVETE</b>\nLa nota baja recorre el muelle.");
        // Si Mateo está junto al parlante, usa el borde opuesto: nunca aparece dentro de su hitbox
        // ni lo alcanza al aterrizar antes de que pueda agacharse después de una ráfaga.
        bool desdeDerecha = Mathf.Abs(jugador.transform.position.x - (limitesMuelle.x + .85f)) < 2.5f;
        Vector2 rumbo = desdeDerecha ? Vector2.left : Vector2.right;
        Vector2 origen = new Vector2(desdeDerecha ? limitesMuelle.y - .85f : limitesMuelle.x + .85f,
            alta ? AlturaNotaAlta() : alturaMuelle + .36f);
        parlanteHorizontal.transform.position = new Vector2(desdeDerecha ? limitesMuelle.y - .43f : limitesMuelle.x + .43f, alturaMuelle);
        parlanteHorizontal.flipX = desdeDerecha;
        senalesHorizontales.transform.position = origen;
        MostrarAviso(senalesHorizontales, parlanteHorizontal, true);
        GameObject aviso = new GameObject("Trayectoria del borde");
        aviso.transform.SetParent(efectos, false);
        float recorrido = desdeDerecha ? origen.x - limitesMuelle.x + .5f : limitesMuelle.y - origen.x + .5f;
        DibujarFlechas(aviso.transform, origen, rumbo, recorrido, false, Advertencia(avisoBorde));
        yield return Cargar(origen, Advertencia(avisoBorde));
        aviso.SetActive(false);
        Destroy(aviso);

        MostrarAviso(senalesHorizontales, parlanteHorizontal, false);
        pose = disparo;
        float viaje = recorrido / Rapidez(velocidadBorde);
        Bullet nota = Lanzar(notaNaranja, origen, rumbo, Rapidez(velocidadBorde), danioBorde, viaje);
        nota.PermiteParry = false;
        FranjaEsquiva.AjustarProyectil(nota, alta ? FranjaEsquiva.RadioAlto(movimientoJugador) : .22f);
        nota.GetComponent<SpriteRenderer>().flipX = !desdeDerecha;
        FeedbackCombate.Emitir(parlanteHorizontal, new Color32(255, 174, 74, 255), 4);
        visual.Disparo(origen, rumbo, new Color(1f, .7f, .25f), false);
        yield return new WaitForSeconds(0.25f);
        pose = reposo;
        yield return new WaitForSeconds(Mathf.Min(recuperacionBorde, Mathf.Max(0f, viaje - .25f)));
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
        Bullet proyectil = Instantiate(notaPrefab, origen, Quaternion.identity, efectos);
        proyectil.DispararNota(nota, direccion, rapidez, impacto, duracion);
        FranjaEsquiva.AjustarProyectil(proyectil, .19f);
        if (((Vector2)bocaMicrofono.position - origen).sqrMagnitude < .01f) destelloHasta = Time.time + .1f;
        Color tono = nota == notaNaranja ? new Color(1f, .7f, .25f) : new Color(.35f, .85f, 1f);
        proyectil.gameObject.AddComponent<VisualNotaPadrePasta>().Configurar(materialLineas, duracionEstela, visual, particulasViajePorSegundo, tono);
        return proyectil;
    }
}
