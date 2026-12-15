using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed partial class DiddyGonzalez : MonoBehaviour
{
    public enum Ataque { Rafaga, Abanico, Encuadre, Corte, Flotador, Ola, Cortina, Rueda, Eliminacion, Catapulta, Huevos, Almohada, Algoritmo, Productor, Produccion }
    [Header("Referencias")]
    [SerializeField] private Health jugador;
    [SerializeField] private Animator animador;
    [SerializeField] private SpriteRenderer cuerpo;
    [SerializeField] private Bullet flashPrefab;
    [SerializeField] private Sprite flash;
    [SerializeField] private TMP_Text aviso;
    [SerializeField] private AudioClip obturador, musica;
    [SerializeField] private Sprite[] flotador, ola;
    [SerializeField] private AudioClip salpicadura;
    [Header("Secreto en el Lago")]
    [SerializeField] private Sprite[] posesStrike, posesSobre, posesPato, posesHuevo, posesPluma, posesRed, posesDirector;
    [SerializeField] private Sprite[] utileria;
    [System.Serializable]
    private sealed class Produccion
    {
        public string nombre;
        public int categoria;
        public Sprite[] actores;
        public Sprite[] objetos;
    }
    [SerializeField] private Produccion[] producciones;
    [SerializeField, Range(8f,18f)] private float cuadrosPorSegundo = 12f;
    [SerializeField, Min(.45f)] private float advertenciaProduccion = .7f;
    private readonly List<int> bolsaProducciones = new List<int>();
    private int numeroProduccion;
    private Vector3 escalaOriginal;
    private Sprite poseDelSet;
    [SerializeField, Min(.7f)] private float avisoPuerta = 1f;
    [SerializeField, Min(.7f)] private float vueloObjetos = 1.35f;
    private float reaccionHasta;
    [Header("Rodaje")]
    [SerializeField, Min(.4f)] private float preparacion = .7f;
    [SerializeField, Min(.3f)] private float descanso = .4f;
    [SerializeField, Min(1f)] private float rapidezFlash = 8f;
    [SerializeField, Range(.15f,.8f)] private float intervaloRafaga = .17f;
    [SerializeField, Range(.2f,.7f)] private float umbralSegundaToma = .65f;
    [SerializeField, Range(1f,1.6f)] private float multiplicadorCadencia = 1.25f;
    [SerializeField, Range(1f,3f)] private float anchoEncuadre = 2f;
    [SerializeField, Min(1)] private int danio = 1;
    [SerializeField, Range(0f,1f)] private float volumen = .35f;
    [Header("Presión de disparos · actos I / II / III")]
    [SerializeField] private Vector3Int tirosRafaga = new Vector3Int(7, 10, 12);
    [SerializeField] private Vector3Int tirosAbanico = new Vector3Int(7, 9, 11);
    [SerializeField] private Vector3Int salvasAbanico = new Vector3Int(2, 3, 4);
    [SerializeField, Range(60f,150f)] private float aperturaAbanico = 100f;
    [SerializeField, Min(.25f)] private float intervaloSalvas = .4f;
    [SerializeField, Range(12,64)] private int maximoProyectiles = 40;
    [SerializeField, Range(2f,6f)] private float vidaFlash = 4.5f;
    [Header("Cortina de flashes")]
    [SerializeField, Range(7,15)] private int columnasCortina = 11;
    [SerializeField] private Vector3Int filasCortina = new Vector3Int(3, 4, 5);
    [SerializeField, Range(3.6f,6f)] private float anchoRefugio = 4.4f;
    [SerializeField, Range(3f,5f)] private float desplazamientoRefugio = 3.6f;
    [SerializeField, Min(.35f)] private float intervaloCortina = .42f;
    [SerializeField, Range(3f,7f)] private float rapidezCortina = 4.8f;
    [Header("Carrete giratorio")]
    [SerializeField] private Vector3Int salvasRueda = new Vector3Int(3, 4, 5);
    [SerializeField, Range(24f,50f)] private float huecoRueda = 32f;
    [Header("Piscinazo")]
    [SerializeField, Min(1f)] private float rapidezOla = 5.5f;
    [SerializeField, Range(.8f,1.5f)] private float alturaOla = 1.1f;
    [SerializeField, Min(.7f)] private float avisoOla = 1.05f;
    [SerializeField, Range(.1f,.35f)] private float umbralUltimoClip = .25f;
    private readonly List<OlaPiscinaDiddy> olasActivas = new List<OlaPiscinaDiddy>();
    private Health vida;
    private Collider2D hurtbox, colisionJugador;
    private Material material;
    private LineRenderer marca, marcaInterior;
    private SpriteRenderer rellenoMarca;
    private AudioSource audioEfectos, audioMusica;
    private CinemachineImpulseSource impulso;
    private Ataque ultimo;
    private bool tieneUltimo, terminando;
    private float suelo, siguienteDestello;
    private int disparos;
    private bool ultimoClip, audioPausado;
    public bool SegundaToma { get; private set; }
    public Ataque AtaqueActual { get; private set; }
    public int AtaquesCompletados { get; private set; }
    public int ProyectilesEmitidos => disparos;
    public int ActoActual => ultimoClip ? 3 : SegundaToma ? 2 : 1;
    public int MaximoProyectilesObservados { get; private set; }
    public float CentroRefugio { get; private set; }
    private int PorActo(Vector3Int cantidad) => Mathf.Clamp(ActoActual == 1 ? cantidad.x : ActoActual == 2 ? cantidad.y : cantidad.z, 1, 24);
    private int FlashesEnVuelo()
    {
        int cantidad = 0;
        foreach (var bala in Bullet.Activas)
            if (bala.gameObject.scene == gameObject.scene && bala.gameObject.layer == LayerMask.NameToLayer("EnemyBullet")) cantidad++;
        return cantidad;
    }
    public Vector2 Origen => cuerpo.transform.TransformPoint(new Vector3(cuerpo.flipX ? -.95f : .95f, Fase1Activa ? 2.4f : 1.5f));

    private void Awake()
    {
        escalaOriginal = cuerpo.transform.localScale;
        vida = GetComponent<Health>();
        if (jugador == null) jugador = GameObject.FindGameObjectWithTag("Player").GetComponent<Health>();
        hurtbox = GetComponent<Collider2D>();
        colisionJugador = jugador.GetComponent<Collider2D>();
        suelo = GameObject.Find("Ground").GetComponent<Collider2D>().bounds.max.y;
        PrepararVisualFase1();
        material = new Material(Shader.Find("Sprites/Default"));
        marca = new GameObject("Encuadre anunciado").AddComponent<LineRenderer>();
        marca.transform.SetParent(transform, false);
        marca.sharedMaterial = material;
        marca.positionCount = 5;
        marca.widthMultiplier = .085f;
        marca.sortingOrder = 24;
        marca.enabled = false;
        marcaInterior = new GameObject("Marco interior").AddComponent<LineRenderer>();
        marcaInterior.transform.SetParent(marca.transform, false);
        marcaInterior.sharedMaterial = material;
        marcaInterior.positionCount = 5;
        marcaInterior.widthMultiplier = .03f;
        marcaInterior.sortingOrder = 25;
        rellenoMarca = new GameObject("Relleno anunciado").AddComponent<SpriteRenderer>();
        rellenoMarca.transform.SetParent(marca.transform, false);
        rellenoMarca.sprite = FeedbackCombate.Punto;
        rellenoMarca.sortingOrder = 23;
        if (musica == null) musica = BancoAudioTorneo.MusicaDiddy(false);
        audioEfectos = gameObject.AddComponent<AudioSource>();
        audioEfectos.playOnAwake = false;
        audioEfectos.volume = volumen;
        audioMusica = gameObject.AddComponent<AudioSource>();
        audioMusica.playOnAwake = false;
        audioMusica.clip = musica;
        audioMusica.loop = true;
        audioMusica.volume = volumen * .4f;
        impulso = jugador.GetComponent<CinemachineImpulseSource>();
        vida.AplazarMuerte = Despedida;
    }

    private void OnEnable() { jugador.OnMuerte += Detener; vida.OnDanioRecibido += Reaccionar; }
    private void Start()
    {
        PrepararMejoras();
#if UNITY_EDITOR
        if (PrepararDepuracionEditor()) return;
#endif
        StartCoroutine(Combate());
    }
    private void OnDisable()
    {
        jugador.OnMuerte -= Detener;
        vida.OnDanioRecibido -= Reaccionar;
        poseDelSet = null;
        StopAllCoroutines();
        if (marca != null)
        {
            marca.enabled = false;
            if (rellenoMarca != null) rellenoMarca.enabled = false;
            if (marcaInterior != null) marcaInterior.enabled = false;
            foreach (Transform panel in marca.transform)
                if (rellenoMarca == null || panel != rellenoMarca.transform)
                    if (marcaInterior == null || panel != marcaInterior.transform)
                        Destroy(panel.gameObject);
        }
        CancelarRobot3();
        LimpiarFase2();
        CancelarCambioDeFase();
        LimpiarFlashes();
        if (audioMusica != null) audioMusica.Stop();
        foreach (var activa in olasActivas) if (activa != null) Destroy(activa.gameObject);
        if (vida != null) vida.AplazarMuerte = null;
        CerrarMejoras();
    }
    private void OnDestroy()
    {
        if (material != null) Destroy(material);
        DestruirSonidosAviso();
        if (sonidoCambio2 != null) Destroy(sonidoCambio2);
        if (sonidoCambio3 != null) Destroy(sonidoCambio3);
    }
    private void Detener()
    {
        if (ConfiguracionCooperativo.HayOtroJugadorVivo(jugador)) { BuscarParticipanteActivo(); return; }
        if (Fase3Activa && jugador.MuerteTemporal) { ReanudarRobot3(); return; }
        if (Fase2Activa && jugador.MuerteTemporal) { ReanudarFase2TrasMuerte(); return; }
        if (!jugador.MuerteTemporal && !ConfiguracionCooperativo.HayOtroJugadorVivo(jugador)) enabled = false;
    }
    private void Mensaje(string texto) { if (aviso != null) HudCombate.MostrarIndicador(aviso, texto); }
    private void Pose(string estado) { if (PoseFase1(estado)) return; poseDelSet = null; cuerpo.transform.localScale = escalaOriginal; animador.speed = 1f; animador.Play(estado, 0, 0f); }
    private void Reaccionar() { reaccionHasta = Time.time + .09f; ReaccionFase1(); }
    private void LateUpdate()
    {
        if (Fase1Activa) ActualizarVisualFase1();
        else if (poseDelSet != null) cuerpo.sprite = poseDelSet;
        cuerpo.color = Time.time < reaccionHasta ? new Color(1f,.72f,.68f) : Color.white;
        if (Fase3Activa) ActualizarPuntosRobot3();
        ActualizarMejoras();
    }
    private void Update()
    {
        bool pausa = SesionJuego.EnPausa || Time.timeScale == 0f;
        if (pausa == audioPausado) return;
        audioPausado = pausa;
        if (pausa) { audioMusica.Pause(); audioEfectos.Pause(); }
        else { audioMusica.UnPause(); audioEfectos.UnPause(); }
    }

    private IEnumerator Combate()
    {
        vida.Invulnerable = true;
        audioMusica.Play();
        if (!SesionJuego.CinematicaVista(gameObject.scene.name, "diddy.introduccion"))
        {
            SesionJuego.RegistrarCinematica(gameObject.scene.name, "diddy.introduccion");
            Pose("Selfie");
            Mensaje($"SECRETO EN EL LAGO\nYa po, {IdentidadJugadores.Principal}, saluda a la cámara.");
            yield return new WaitForSeconds(2f);
        }
        vida.Invulnerable = false;
        while (vida.VidaActual > 0 && (jugador.VidaActual > 0 || jugador.MuerteTemporal || ConfiguracionCooperativo.HayOtroJugadorVivo(jugador)))
        {
            if (jugador == null || !jugador.gameObject.activeInHierarchy || jugador.VidaActual <= 0)
            {
                Health activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
                if (activo != null && activo != jugador)
                {
                    jugador = activo;
                    colisionJugador = jugador.GetComponent<Collider2D>();
                }
            }
            bool estrenoFinal = false, estrenoSegundo = false;
            if (!Fase2Preparada && !SegundaToma && vida.VidaActual <= vida.VidaMaxima * umbralSegundaToma)
            {
                SegundaToma = true;
                OcultarReticula();
                bolsaProducciones.Clear();
                estrenoSegundo = true;
                vida.Invulnerable = true;
                LimpiarFlashes();
                audioMusica.pitch = 1.08f;
                if (!SesionJuego.CinematicaVista(gameObject.scene.name, "diddy.acto2"))
                {
                    SesionJuego.RegistrarCinematica(gameObject.scene.name, "diddy.acto2");
                    Pose("Mojado");
                    Mensaje("ACTO II · SE PRENDIÓ EL SHOW\n¡Oye, la cámara no se moja, po!");
                    impulso?.GenerateImpulse(.04f);
                    yield return new WaitForSeconds(1.6f);
                }
                vida.Invulnerable = false;
            }
            if (!Fase2Preparada && !ultimoClip && vida.VidaActual <= vida.VidaMaxima * umbralUltimoClip)
            {
                ultimoClip = true;
                estrenoFinal = true;
                vida.Invulnerable = true;
                LimpiarFlashes();
                if (!SesionJuego.CinematicaVista(gameObject.scene.name, "diddy.ultimo"))
                {
                    SesionJuego.RegistrarCinematica(gameObject.scene.name, "diddy.ultimo");
                    Pose("Celebrar");
                    Mensaje("ÚLTIMO CLIP\n¡Esta toma va pa las redes!");
                    yield return new WaitForSeconds(1.2f);
                }
                vida.Invulnerable = false;
            }
            var siguiente = Fase1Activa && pasoApertura1 < aperturaFase1.Length ? aperturaFase1[pasoApertura1++]
                : estrenoFinal ? Ataque.Ola : estrenoSegundo ? Ataque.Rueda : !tieneUltimo ? Ataque.Rafaga : Elegir();
            AtaqueActual = siguiente;
            tieneUltimo = true;
            ultimo = siguiente;
            accionFase1EnCurso = Fase1Activa;
            cuerpo.flipX = !Fase1Activa && jugador.transform.position.x < transform.position.x;
            switch (siguiente)
            {
                case Ataque.Produccion: yield return Producir(); break;
                case Ataque.Eliminacion: yield return Eliminacion(); break;
                case Ataque.Catapulta: case Ataque.Huevos: case Ataque.Almohada:
                case Ataque.Algoritmo: case Ataque.Productor: yield return NumerosDelSet(siguiente); break;
                case Ataque.Encuadre: yield return Encuadre(); break;
                case Ataque.Corte: yield return Corte(); break;
                case Ataque.Flotador: yield return Flotador(); break;
                case Ataque.Ola: yield return Piscinazo(); break;
                case Ataque.Cortina: yield return Cortina(); break;
                case Ataque.Rueda: yield return Rueda(); break;
                default: yield return Flashes(siguiente == Ataque.Abanico); break;
            }
            AtaquesCompletados++;
            if (Fase1Activa) yield return TerminarVisualFase1();
            accionFase1EnCurso = false;
            Pose("Reposo");
            if (Fase1Activa) SenalFase1("RECUPERACIÓN", 2, descanso);
            if (siguiente == Ataque.Flotador)
                Mensaje("DIDDY\n¡Devuélvelo con estilo, po!");
            yield return new WaitForSeconds(descanso / (SegundaToma ? multiplicadorCadencia : 1f));
            if (siguiente == Ataque.Corte || siguiente == Ataque.Encuadre) yield return Trasladar();
        }
    }

    private Ataque Elegir()
    {
        // Bolsa ponderada según distancia y posición. Ningún patrón se repite inmediatamente.
        Ataque elegido = Ataque.Rafaga;
        float acumulado = 0f;
        bool elevado = colisionJugador.bounds.min.y > suelo + 1f;
        olasActivas.RemoveAll(o=>o==null);
        bool olaEnCurso = olasActivas.Count > 0;
        for (int i = 0; i <= (int)Ataque.Productor; i++)
        {
            var tipo = (Ataque)i;
            if (tieneUltimo && tipo == ultimo) continue;
            if ((tipo == Ataque.Algoritmo || tipo == Ataque.Productor) && !SegundaToma) continue;
            if (tipo == Ataque.Eliminacion && FlashesEnVuelo() > 3) continue;
            if (tipo == Ataque.Ola && (!SegundaToma || olaEnCurso)) continue;
            // Una ola obliga a saltar: solo se superpone con tiros dirigidos o flotadores rosas.
            if (olaEnCurso && tipo != Ataque.Rafaga && tipo != Ataque.Flotador) continue;
            if ((tipo == Ataque.Cortina || tipo == Ataque.Ola) && FlashesEnVuelo() > 6) continue;
            float peso = tipo == Ataque.Corte ? (elevado ? .25f : .5f) : tipo == Ataque.Encuadre ? .6f : 1.3f;
            acumulado += peso;
            if (Random.value * acumulado <= peso) elegido = tipo;
        }
        if (producciones != null && producciones.Length > 0 && !olaEnCurso &&
            (ultimo != Ataque.Produccion || Random.value < .8f))
            return Ataque.Produccion;
        return elegido;
    }

    private IEnumerator Cargar(string texto)
    {
        Mensaje(texto);
        Pose("Preparar");
        if (Fase1Activa) SenalFase1("PREPARA · FLASHES", 0, preparacion + .6f);
        yield return new WaitForSeconds(preparacion / (SegundaToma ? multiplicadorCadencia : 1f));
    }

    private IEnumerator Apuntar(Vector2 blanco)
    {
        if (Fase1Activa && fotoFase1Sostenida)
        {
            RecuperarFotoFase1();
            yield return new WaitForSeconds(.3f);
        }
        Pose("Apuntar");
        marca.enabled = true;
        Vector3 desde = Origen, hasta = desde + ((Vector3)blanco-desde).normalized*27f;
        marca.SetPositions(new[]{desde,hasta,hasta,hasta,hasta});
        marca.startColor = marca.endColor = new Color(1f,.65f,.3f,.5f);
        if (Fase1Activa) AnunciarTrayectoriaFase1(Origen, blanco, aperturaAvisoFase1, huecoAvisoFase1, .5f);
        yield return new WaitForSeconds(Fase1Activa ? .5f : .24f);
        if (Fase1Activa) SostenerFotoFase1();
        if (Fase1Activa) SenalFase1("¡ESQUIVA! · FLASHES", 1, 1.2f);
        marca.enabled = false;
        OcultarReticula();
    }

    private IEnumerator Flashes(bool abanico)
    {
        yield return Cargar(abanico ? "FOTO DE GRUPO\nSalvas ámbar: esquiva. Rosa: parry." : "PAL FEED\nTres tiros por encuadre. ¡No te quedís quieto!");
        Vector2 blanco = colisionJugador.bounds.center;
        aperturaAvisoFase1 = abanico ? aperturaAbanico * .5f : 0f;
        huecoAvisoFase1 = 0f;
        yield return Apuntar(blanco);
        Vector2 direccion = (blanco - Origen).normalized;
        Pose("Disparar");
        if (abanico)
        {
            int cantidad = Mathf.Max(2,PorActo(tirosAbanico)), salvas = PorActo(salvasAbanico);
            float paso = aperturaAbanico / (cantidad-1);
            for (int ronda=0; ronda<salvas; ronda++)
            {
                // El desplazamiento alternado de media separación mueve los huecos entre salvas.
                for (int i=0; i<cantidad; i++)
                {
                    float angulo = -aperturaAbanico*.5f+i*paso+(ronda%2==0 ? 0f : paso*.5f);
                    Emitir(Quaternion.Euler(0,0,angulo)*direccion, (i+ronda)%4==1);
                }
                yield return new WaitForSeconds(intervaloSalvas);
            }
        }
        else
        {
            int cantidad = PorActo(tirosRafaga);
            for (int i=0; i<cantidad; i++)
            {
                if (i>0 && i%3==0)
                {
                    blanco = colisionJugador.bounds.center;
                    yield return Apuntar(blanco);
                    direccion = (blanco-Origen).normalized;
                    Pose("Disparar");
                }
                Emitir(direccion, true);
                yield return new WaitForSeconds(intervaloRafaga);
            }
        }
        Pose("Recuperar");
        yield return new WaitForSeconds(.22f);
    }

    private Bullet EmitirDesde(Vector2 salida, Vector2 rumbo, float rapidez, bool parry)
    {
        if (FlashesEnVuelo() >= maximoProyectiles) return null;
        if (Fase1Activa && !accionAvisada1) SenalFase1("¡ESQUIVA! · PROYECTILES", 1, 1.4f);
        var bala = Instantiate(flashPrefab, salida, Quaternion.identity);
        bala.DispararNota(flash, rumbo, rapidez, danio, vidaFlash);
        bala.PermiteParry = parry;
        var visual = bala.gameObject.AddComponent<VisualFlashDiddy>();
        if (Fase1Activa)
        {
            visual.AnimarAdjunto(fase1FlashFX, null, anchoEstrellasFase1);
            bala.GetComponent<CircleCollider2D>().radius = anchoEstrellasFase1 * .21f / Mathf.Abs(bala.transform.lossyScale.x);
        }
        disparos++;
        MaximoProyectilesObservados = Mathf.Max(MaximoProyectilesObservados, FlashesEnVuelo());
        return bala;
    }
    private void Emitir(Vector2 rumbo, bool parry = true)
    {
        if (EmitirDesde(Origen,rumbo,rapidezFlash,parry)==null) return;
        if (Time.time >= siguienteDestello)
        {
            siguienteDestello = Time.time + .1f;
            if (obturador != null) audioEfectos.PlayOneShot(obturador);
            DestelloDiddy.Emitir(Origen, new Color(1f,.75f,.35f), 5);
            DestelloFase1();
        }
    }

    private IEnumerator Cortina()
    {
        var pendientes = new List<Bullet>(Bullet.Activas);
        foreach (var bala in pendientes)
            if (bala.gameObject.scene==gameObject.scene && bala.gameObject.layer==LayerMask.NameToLayer("EnemyBullet"))
                bala.Terminar(false);
        Mensaje("STRIKE DE YOUTUBE\n¡Métete al marco verde!");
        if (Fase1Activa) SenalFase1("PREPARA · BUSCA EL REFUGIO", 0, Mathf.Max(.8f, preparacion));
        Pose("Dirigir");
        poseDelSet = posesStrike[1];
        float lado = jugador.transform.position.x > 0 ? -1f : 1f;
        CentroRefugio = Mathf.Clamp(jugador.transform.position.x+lado*desplazamientoRefugio,-8f,8f);
        var refugio = new Bounds(new Vector3(CentroRefugio,suelo+4.5f),new Vector3(anchoRefugio,9f,1f));
        marca.enabled = true;
        DibujarZona(refugio,new Color(.3f,1f,.55f,.75f));
        if (Fase1Activa) yield return PrepararFotografiaFase1(Mathf.Max(.8f,preparacion));
        else yield return new WaitForSeconds(Mathf.Max(.8f,preparacion));
        if (Fase1Activa) SostenerFotoFase1();
        Pose("Disparar");
        poseDelSet = posesStrike[2];
        int columnas = Mathf.Clamp(columnasCortina,7,15);
        for (int fila=0; fila<PorActo(filasCortina); fila++)
        {
            for (int col=0; col<columnas; col++)
            {
                float x = Mathf.Lerp(-12f,12f,(float)col/(columnas-1));
                // Siempre la misma abertura durante toda la lluvia, incluso en el último acto.
                if (Mathf.Abs(x-CentroRefugio) < anchoRefugio*.5f+.3f) continue;
                Objeto(new Vector2(x,suelo+9f), Vector2.down*rapidezCortina, 0, (col+fila)%5==0, 0f, .58f);
            }
            yield return new WaitForSeconds(intervaloCortina);
        }
        // El marco permanece hasta que la última fila alcanza el suelo.
        yield return new WaitForSeconds(9f/rapidezCortina);
        marca.enabled = false;
        Pose("Recuperar");
    }

    private Bullet Objeto(Vector2 origen, Vector2 velocidad, int dibujo, bool rosa, float gravedad, float ancho)
    {
        var bala = EmitirDesde(origen, velocidad.normalized, velocidad.magnitude, rosa);
        if (bala == null) return null;
        var sprite = Fase1Activa ? fase1AguaFX[0] : utileria[dibujo];
        float escala = ancho / sprite.bounds.size.x;
        bala.transform.localScale = Vector3.one * escala;
        bala.GetComponent<CircleCollider2D>().radius = ancho * .38f / escala;
        bala.GetComponent<Rigidbody2D>().gravityScale = gravedad / Mathf.Max(.01f, Mathf.Abs(Physics2D.gravity.y));
        if (Fase1Activa) bala.GetComponent<VisualFlashDiddy>().AnimarAdjunto(fase1AguaFX, fase1SalpicaduraFX, ancho);
        else bala.GetComponent<VisualFlashDiddy>().Vestir(sprite, dibujo == 3 ? utileria[7] : null);
        return bala;
    }

    private IEnumerator Eliminacion()
    {
        Mensaje("¡ESTÁS ELIMINADO!\nSal del panel antes de que cierre.");
        if (Fase1Activa) SenalFase1("PREPARA · SAL DEL ENCUADRE", 0, avisoPuerta);
        Vector2 centro = colisionJugador.bounds.center;
        var zona = new Bounds(new Vector3(Mathf.Clamp(centro.x,-10f,10f), suelo+2f), new Vector3(2.4f,4f,1));
        var panel = new GameObject("Puerta de eliminación").AddComponent<SpriteRenderer>();
        panel.transform.SetParent(marca.transform,false);
        panel.transform.position = zona.center;
        panel.sortingOrder = 8;
        panel.sprite = Fase1Activa ? fase1ReticulaFX[0] : utileria[1];
        poseDelSet = posesSobre[1];
        marca.enabled = true;
        for (float t=0; t<avisoPuerta; t+=Time.deltaTime)
        {
            if (Fase1Activa && t >= avisoPuerta-.5f && estadoFase1 == "Idle") IniciarVisualFase1("Fotografia");
            float u=t/avisoPuerta;
            poseDelSet = posesSobre[Mathf.Min(3,(int)(u*4))];
            panel.color = new Color(1,1,1,.13f+u*.32f);
            panel.transform.localScale = new Vector3(zona.size.x/panel.sprite.bounds.size.x, zona.size.y/panel.sprite.bounds.size.y,1);
            DibujarZona(zona,new Color(1,.32f,.2f,.6f+u*.4f));
            yield return null;
        }
        Impactar(zona);
        poseDelSet = posesSobre[3];
        panel.color = Color.white;
        yield return new WaitForSeconds(.16f);
        Destroy(panel.gameObject);
        marca.enabled = false;
    }

    private void DibujarActor(Produccion produccion, int cuadro)
    {
        if (Fase1Activa) return;
        animador.speed = 0f;
        poseDelSet = produccion.actores[Mathf.Clamp(cuadro,0,produccion.actores.Length-1)];
        // Uniform size preserves the drawing's proportions and keeps the feet planted.
        cuerpo.transform.localScale = Vector3.one * (5.5f / poseDelSet.bounds.size.y);
    }

    private IEnumerator AnimarActor(Produccion produccion, int desde, int hasta)
    {
        for (int cuadro=desde; cuadro<=hasta; cuadro++)
        {
            DibujarActor(produccion,cuadro);
            yield return new WaitForSeconds(1f/cuadrosPorSegundo);
        }
    }

    private int SacarProduccion()
    {
        int variantes = SegundaToma ? 3 : 1;
        if (bolsaProducciones.Count == 0)
        {
            for (int i=0;i<producciones.Length*variantes;i++) bolsaProducciones.Add(i);
        }
        int indice = Random.Range(0,bolsaProducciones.Count);
        int numero = bolsaProducciones[indice];
        bolsaProducciones.RemoveAt(indice);
        return numero;
    }

    private IEnumerator Producir()
    {
        if (Fase1Activa) SenalFase1("PREPARA · SIGUIENTE TOMA", 0, 1.2f);
        numeroProduccion = SacarProduccion();
        var produccion = producciones[numeroProduccion % producciones.Length];
        int variante = numeroProduccion / producciones.Length;
        Mensaje(produccion.nombre.ToUpperInvariant() +
            (variante == 0 ? "\n¡Atento a la preparación!" : variante == 1 ? "\n¡Va en abanico!" : "\n¡Doble toma!"));
        yield return AnimarActor(produccion,0,2);
        Vector2 blanco = colisionJugador.bounds.center;
        Vector2 origen = Fase1Activa ? SalidaAguaFase1 : Origen;
        Vector2 direccion = (blanco-origen).normalized;
        bool puerta = produccion.categoria == 1 || produccion.categoria == 8;
        if (produccion.categoria == 0)
        {
            origen = new Vector2(Mathf.Clamp(blanco.x,-11f,11f),suelo+9f);
            direccion = Vector2.down;
        }
        Bounds zona = new Bounds(new Vector3(Mathf.Clamp(blanco.x,-10f,10f),suelo+2f),
            new Vector3(variante == 0 ? 2.2f : 3f,4f,1f));
        marca.enabled = true;
        if (Fase1Activa && !puerta)
        {
            Vector2 origenAviso = origen, destinoAviso = blanco;
            if (produccion.categoria == 0) destinoAviso.x = origen.x;
            if (produccion.categoria == 10)
            {
                origenAviso.y = suelo + .45f;
                destinoAviso.y = origenAviso.y;
            }
            AnunciarTrayectoriaFase1(origenAviso, destinoAviso, variante == 1 ? 38f : variante == 2 ? 25f : 0f, 0f, advertenciaProduccion);
            if (produccion.categoria == 2 || produccion.categoria == 3)
                avisoDisparoFase1.Curva((blanco - origen) / vueloObjetos + Vector2.up * (3f * vueloObjetos), 6f, vueloObjetos);
        }
        for (float t=0;t<advertenciaProduccion;t+=Time.deltaTime)
        {
            if (Fase1Activa && t >= advertenciaProduccion-.5f+(puerta ? fase1ReticulaFX.Length/2*.07f : 0f) && estadoFase1 == "Idle")
                IniciarVisualFase1(produccion.categoria == 2 || produccion.categoria == 3 ? "Balde" : "Fotografia");
            float intensidad=.25f+.65f*t/advertenciaProduccion;
            if (puerta) DibujarZona(zona,new Color(1f,.3f,.5f,intensidad));
            else
            {
                Vector3 hasta = origen+direccion*28f;
                marca.SetPositions(new[]{(Vector3)origen,hasta,hasta,hasta,hasta});
                marca.startColor=marca.endColor=Fase1Activa ? Color.clear : new Color(1f,.7f,.25f,intensidad);
            }
            yield return null;
        }
        marca.enabled = false;
        DibujarActor(produccion,3);
        if (puerta)
        {
            var panel = new GameObject(produccion.nombre).AddComponent<SpriteRenderer>();
            panel.transform.SetParent(marca.transform,false);
            panel.transform.position=zona.center;
            panel.sortingOrder=9;
            // Animated panels share the exact marked damage area.
            var dibujosPanel = Fase1Activa ? fase1ReticulaFX : produccion.objetos;
            for (int i=0;i<dibujosPanel.Length;i++)
            {
                panel.sprite=dibujosPanel[i];
                panel.transform.localScale=Vector3.one*(zona.size.y/panel.sprite.bounds.size.y);
                if (i==dibujosPanel.Length/2)
                {
                    DestelloFase1();
                    DibujarActor(produccion,4);
                    if (zona.Intersects(colisionJugador.bounds)) jugador.RecibirDanio(danio);
                    impulso?.GenerateImpulse(.025f);
                }
                yield return new WaitForSeconds(.07f);
            }
            Destroy(panel.gameObject);
        }
        else
        {
            int salvas=variante==2 ? 3 : 2;
            int cantidad=variante==1 ? 5 : variante==2 ? 3 : 1;
            for (int ronda=0;ronda<salvas;ronda++)
            {
                DibujarActor(produccion,3+ronda%2);
                for (int j=0;j<cantidad;j++)
                {
                    float angulo=(j-(cantidad-1)*.5f)*(variante==1 ? 19f : 25f);
                    Vector2 rumbo=Quaternion.Euler(0,0,angulo)*direccion;
                    Vector2 salida=origen;
                    float gravedad = produccion.categoria==2 || produccion.categoria==3 ? 6f : 0f;
                    Vector2 velocidad=rumbo*(produccion.categoria==4 ? 5f : rapidezFlash*.85f);
                    if (gravedad>0f)
                    {
                        Vector2 destino=blanco+Vector2.right*(j-(cantidad-1)*.5f)*1.6f;
                        velocidad=(destino-salida)/vueloObjetos+Vector2.up*(gravedad*vueloObjetos*.5f);
                    }
                    if (produccion.categoria == 10)
                    {
                        salida = new Vector2(origen.x,suelo+.45f);
                        velocidad = Vector2.right * Mathf.Sign(blanco.x-origen.x)*rapidezOla;
                    }
                    // Strike drops from above after its target is fixed.
                    if (produccion.categoria==0)
                    {
                        salida=new Vector2(Mathf.Clamp(blanco.x+(j-(cantidad-1)*.5f)*2.3f,-11f,11f),suelo+9f);
                        velocidad=Vector2.down*rapidezCortina;
                        gravedad=0f;
                    }
                    var bala=Objeto(salida,velocidad,Mathf.Min(produccion.categoria,6),
                        (j+ronda)%3==0,gravedad,produccion.categoria==2 ? .95f : .65f);
                    if (bala!=null)
                        if (!Fase1Activa) bala.GetComponent<VisualFlashDiddy>().Secuencia(produccion.objetos,cuadrosPorSegundo);
                }
                if (produccion.categoria == 11) impulso?.GenerateImpulse(.035f);
                DestelloDiddy.Emitir(origen,new Color(1f,.7f,.3f),5);
                yield return new WaitForSeconds(Mathf.Max(.3f,intervaloSalvas));
            }
        }
        yield return AnimarActor(produccion,4,5);
        Pose("Recuperar");
        yield return new WaitForSeconds(.2f);
    }

    private IEnumerator NumerosDelSet(Ataque tipo)
    {
        Sprite[] poses;
        string avisoAtaque;
        int objeto;
        switch (tipo)
        {
            case Ataque.Catapulta: poses=posesPato; objeto=2; avisoAtaque="CATAPULTA DEL LAGO\n¡Patos al agua!"; break;
            case Ataque.Huevos: poses=posesHuevo; objeto=3; avisoAtaque="GUERRA DE HUEVOS\nMuévete cuando levante la mano."; break;
            case Ataque.Almohada: poses=posesPluma; objeto=4; avisoAtaque="ALMOHADAZO\nCruza entre las plumas."; break;
            case Ataque.Algoritmo: poses=posesRed; objeto=5; avisoAtaque="EL ALGORITMO\n¡Ahí vienen los likes!"; break;
            default: poses=posesDirector; objeto=6; avisoAtaque="PRODUCTOR FINAL\n¡Silencio en el set!"; break;
        }
        Mensaje(avisoAtaque);
        if (Fase1Activa) SenalFase1("PREPARA · OBJETOS EN CAMINO", 0, .85f);
        poseDelSet=poses[0];
        yield return new WaitForSeconds(.32f);
        poseDelSet=poses[1];
        int tandas = tipo == Ataque.Productor ? 4 : SegundaToma ? 3 : 2;
        for (int i=0; i<tandas; i++)
        {
            Vector2 blanco=colisionJugador.bounds.center;
            Vector2 origen=Fase1Activa ? SalidaAguaFase1 : Origen;
            Vector2 direccion=(blanco-origen).normalized;
            poseDelSet=poses[2];
            if (Fase1Activa) IniciarVisualFase1("Balde");
            yield return new WaitForSeconds(Fase1Activa ? .5f : i==0 ? .4f : .23f);
            poseDelSet=poses[3];
            if (tipo==Ataque.Catapulta || tipo==Ataque.Huevos)
            {
                float gravedad=tipo==Ataque.Huevos ? 8f : 5f;
                Vector2 velocidad=(blanco-origen)/vueloObjetos + Vector2.up*(gravedad*vueloObjetos*.5f);
                Objeto(origen,velocidad,objeto,i%2==0,gravedad,tipo==Ataque.Huevos ? .62f : .98f);
            }
            else
            {
                int cuenta=tipo==Ataque.Almohada ? 5 : 3;
                for (int j=0;j<cuenta;j++)
                {
                    float angulo=(j-(cuenta-1)*.5f)*20f+(i%2)*7f;
                    Vector2 rumbo=Quaternion.Euler(0,0,angulo)*direccion;
                    Objeto(origen,rumbo*(tipo==Ataque.Productor ? 8f : 6f),objeto,j==1,0f,.63f);
                }
            }
            yield return new WaitForSeconds(tipo==Ataque.Huevos ? .28f : .48f);
        }
        Pose("Recuperar");
        yield return new WaitForSeconds(.32f);
    }

    private IEnumerator Rueda()
    {
        yield return Cargar("CARRETE SIN CORTE\nBusca el hueco entre los flashes.");
        Vector2 blanco = colisionJugador.bounds.center;
        Vector2 direccion = (blanco-Origen).normalized;
        float distancia = Vector2.Distance(blanco,Origen);
        // Amplía el pasillo angular a corta distancia para que quepa el collider de Mateo.
        float margen = colisionJugador.bounds.extents.magnitude+.35f;
        float medioHueco = Mathf.Max(huecoRueda*.5f,Mathf.Atan2(margen,Mathf.Max(.1f,distancia))*Mathf.Rad2Deg);
        aperturaAvisoFase1 = 88f; huecoAvisoFase1 = medioHueco;
        yield return Apuntar(blanco);
        Pose("Disparar");
        int cantidad = PorActo(tirosAbanico)+5;
        int salvas = PorActo(salvasRueda);
        for (int ronda=0; ronda<salvas; ronda++)
        {
            for(int i=0;i<cantidad;i++)
            {
                float angulo = Mathf.Lerp(-85f,85f,(float)i/(cantidad-1))+(ronda%2==0 ? -3f : 3f);
                if(Mathf.Abs(angulo)<medioHueco)continue;
                Emitir(Quaternion.Euler(0,0,angulo)*direccion,(i+ronda)%5==0);
            }
            yield return new WaitForSeconds(intervaloSalvas);
        }
        Pose("Recuperar");
        yield return new WaitForSeconds(.2f);
    }

    private IEnumerator Encuadre()
    {
        int cantidad = SegundaToma ? 3 : 2;
        for (int i = 0; i < cantidad; i++)
        {
            float x = Mathf.Clamp(jugador.transform.position.x,-10f,10f);
            var zona = new Bounds(new Vector3(x,suelo+1.7f),new Vector3(anchoEncuadre,3.4f,1));
            yield return Anunciar(zona,"ENCUADRE FIJO\nSal de la marca antes del flash.");
            Impactar(zona);
            yield return new WaitForSeconds(.3f);
            marca.enabled = false;
            yield return new WaitForSeconds(.25f);
        }
        Pose("Recuperar");
    }

    private IEnumerator Corte()
    {
        var zona = new Bounds(new Vector3(0,suelo+.35f),new Vector3(25f,.7f,1));
        yield return Anunciar(zona,"PLANO BAJO\nSalta sobre la franja ámbar del escenario.");
        Impactar(zona);
        yield return new WaitForSeconds(.18f);
        marca.enabled = false;
        Pose("Recuperar");
        yield return new WaitForSeconds(.4f);
    }

    private IEnumerator Anunciar(Bounds zona, string mensaje)
    {
        Pose("Dirigir");
        Mensaje(mensaje);
        if (Fase1Activa) SenalFase1("PREPARA · ENCUADRE", 0, preparacion * 1.2f);
        marca.enabled = true;
        float duracion = preparacion * (SegundaToma ? .85f : 1.2f);
        for (float t = 0; t < duracion; t += Time.deltaTime)
        {
            if (Fase1Activa && t >= duracion-.5f && estadoFase1 == "Idle") IniciarVisualFase1("Fotografia");
            if (Fase1Activa) MostrarReticula(zona);
            float u = Mathf.Clamp01(t/duracion);
            DibujarZona(zona, new Color(1f,.55f,.12f,.3f+.6f*u));
            yield return null;
        }
    }
    private void DibujarZona(Bounds b, Color color)
    {
        if (marca == null) return;
        bool oculto = color.a <= .01f;
        marca.SetPositions(new[]{new Vector3(b.min.x,b.min.y),new Vector3(b.min.x,b.max.y),
            new Vector3(b.max.x,b.max.y),new Vector3(b.max.x,b.min.y),new Vector3(b.min.x,b.min.y)});
        marca.startColor = marca.endColor = color;
        if (marcaInterior != null)
        {
            marcaInterior.enabled = !oculto;
            if (!oculto)
            {
                Vector3 margen = new Vector3(Mathf.Min(.12f, b.extents.x * .2f), Mathf.Min(.12f, b.extents.y * .2f), 0f);
                marcaInterior.SetPositions(new[]{
                    new Vector3(b.min.x + margen.x, b.min.y + margen.y),
                    new Vector3(b.min.x + margen.x, b.max.y - margen.y),
                    new Vector3(b.max.x - margen.x, b.max.y - margen.y),
                    new Vector3(b.max.x - margen.x, b.min.y + margen.y),
                    new Vector3(b.min.x + margen.x, b.min.y + margen.y)
                });
                marcaInterior.startColor = marcaInterior.endColor = Color.Lerp(color, Color.white, .45f);
            }
        }
        if (rellenoMarca != null)
        {
            rellenoMarca.enabled = !oculto;
            if (!oculto)
            {
                rellenoMarca.transform.position = b.center;
                Vector2 tam = rellenoMarca.sprite != null ? (Vector2)rellenoMarca.sprite.bounds.size : Vector2.one;
                rellenoMarca.transform.localScale = new Vector3(
                    b.size.x / Mathf.Max(.01f, tam.x),
                    b.size.y / Mathf.Max(.01f, tam.y), 1f);
                rellenoMarca.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(color.a * .26f));
            }
        }
    }
    private void Impactar(Bounds zona)
    {
        if (Fase1Activa) SenalFase1("¡ESQUIVA! · FOTOGRAFÍA", 1, .5f);
        Pose("Disparar");
        OcultarReticula();
        DestelloFase1();
        DibujarZona(zona,Color.white);
        impulso?.GenerateImpulse(.035f);
        if (obturador != null) audioEfectos.PlayOneShot(obturador);
        // El flash instantáneo daña una sola vez y coincide con su encuadre anunciado.
        if (zona.Intersects(colisionJugador.bounds)) jugador.RecibirDanio(danio);
    }
    private IEnumerator Trasladar()
    {
        if (Fase1Activa) yield break;
        Mensaje("CAMBIO DE LADO\n¡Acá está mi mejor perfil!");
        Pose("Recuperar");
        Vector3 inicio = transform.position;
        Vector3 fin = new Vector3(inicio.x > 0 ? -8f : 8f,inicio.y,inicio.z);
        for (float t=0; t<1f; t+=Time.deltaTime)
        {
            transform.position = Vector3.Lerp(inicio,fin,Mathf.SmoothStep(0,1,t));
            yield return null;
        }
        transform.position = fin;
    }
    private bool Despedida()
    {
        if (Fase2Activa && !Fase3Activa && Fase3Preparada) { ComenzarFase3(); return true; }
        if (Fase3Activa) { DestruirRobot3(); return true; }
        if (!Fase2Activa && Fase2Preparada) { ComenzarFase2(); return true; }
        if (terminando) return true;
        terminando = true;
        StopAllCoroutines();
        LimpiarFase2();
        marca.enabled = false;
        foreach (Transform panel in marca.transform) Destroy(panel.gameObject);
        hurtbox.enabled = false;
        LimpiarFlashes();
        if (Fase2Activa) Pose2("Idle"); else Pose("Derrota");
        Mensaje("¡YA, CORTA EL VIDEO!\nEsa parte no la subai, po…");
        StartCoroutine(Terminar());
        return true;
    }
    private IEnumerator Terminar()
    {
        yield return new WaitForSeconds(1.6f);
        vida.ConfirmarMuerte();
        enabled = false;
    }
    private void LimpiarFlashes()
    {
        foreach (var activa in olasActivas) if (activa != null) Destroy(activa.gameObject);
        olasActivas.Clear();
        foreach (var bala in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            if (bala.gameObject.scene == gameObject.scene) bala.Terminar(false);
    }

    private IEnumerator Flotador()
    {
        Mensaje("FLOTADOR PAL INVITADO\nEl rosa se puede devolver con parry.");
        Pose("LanzarFlotador");
        if (Fase1Activa) SenalFase1("PREPARA · FLOTADOR", 0, 5f / 12f);
        Vector2 salida = new Vector2(transform.position.x + (cuerpo.flipX ? -2f : 2f), suelo + 2.4f);
        Vector2 blanco = colisionJugador.bounds.center;
        yield return new WaitForSeconds(Fase1Activa ? 5f/12f : .65f);
        float vuelo = Mathf.Max(.8f,Vector2.Distance(salida,blanco)/6.5f);
        const float gravedad = 2.5f;
        Vector2 velocidad = (blanco-salida)/vuelo + Vector2.up * (.5f*gravedad*vuelo);
        if (FlashesEnVuelo() >= maximoProyectiles) yield break;
        var bala = Instantiate(flashPrefab,salida,Quaternion.identity);
        var dibujosFlotador = Fase1Activa ? fase1FlotadorFX : flotador;
        bala.DispararNota(dibujosFlotador[0],velocidad,velocidad.magnitude,danio,6f);
        if (Fase1Activa)
        {
            bala.ParryConfirmado += AlParryFlotador;
            SenalFase1("¡PARRY! · FLOTADOR ROSA", 1, 1.6f);
        }
        float escala = 1.05f/dibujosFlotador[0].bounds.size.x;
        bala.transform.localScale = Vector3.one * escala;
        bala.GetComponent<CircleCollider2D>().radius = .41f/escala;
        bala.GetComponent<Rigidbody2D>().gravityScale = gravedad/Mathf.Abs(Physics2D.gravity.y);
        bala.gameObject.AddComponent<VisualFlashDiddy>().AnimarFlotador(dibujosFlotador);
        disparos++;
        MaximoProyectilesObservados = Mathf.Max(MaximoProyectilesObservados,FlashesEnVuelo());
        if (salpicadura != null) audioEfectos.PlayOneShot(salpicadura,.5f);
        yield return new WaitForSeconds(.12f);
        Pose("Celebrar");
        yield return new WaitForSeconds(.43f);
        Pose("Recuperar");
        yield return new WaitForSeconds(.4f);
    }

    private IEnumerator Piscinazo()
    {
        Mensaje("¡AL AGUA, PO!\nSalta la ola azul; el flotador rosa se devuelve.");
        if (Fase1Activa) SenalFase1("PREPARA · OLA", 0, avisoOla);
        if (!Fase1Activa) Pose("Cubetazo");
        float sentido = transform.position.x > 0 ? -1f : 1f;
        var zona = new Bounds(new Vector3(transform.position.x + sentido*2f,suelo+.2f),new Vector3(2f,.4f,1f));
        marca.enabled = true;
        for(float t=0;t<avisoOla;t+=Time.deltaTime)
        {
            if (Fase1Activa && t >= avisoOla-.4f && estadoFase1 == "Idle") IniciarVisualFase1("InvocarOla");
            DibujarZona(zona,new Color(.1f,.8f,1f,.3f+.6f*t/avisoOla));
            yield return null;
        }
        marca.enabled = false;
        var go = new GameObject("Ola de la piscina");
        if (Fase1Activa) SenalFase1("¡SALTA! · OLA AZUL", 1, 1.4f);
        var efecto = go.AddComponent<OlaPiscinaDiddy>();
        efecto.Iniciar(this,jugador,Fase1Activa ? fase1OlaFX : ola,new Vector2(transform.position.x+sentido*2f,suelo),
            sentido*rapidezOla,alturaOla,danio);
        olasActivas.Add(efecto);
        if(salpicadura!=null)audioEfectos.PlayOneShot(salpicadura);
        impulso?.GenerateImpulse(.035f);
        yield return new WaitForSeconds(.5f);
        if (ultimoClip) yield return Flotador();
        else { Pose("Mojado"); yield return new WaitForSeconds(.7f); }
    }
}
