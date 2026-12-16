using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(100)]
public class DirectorOleadas : MonoBehaviour
{
    public enum EstadoOleadas { Preparacion, Combate, Descanso, EntradaJefe, Jefe, Detenido }

    [Serializable]
    private class Aparicion
    {
        public EnemigoMenor prefab;
        public RecogibleCombate recompensa;
        [Range(0f, 1f)] public float probabilidadRecompensa;
    }

    [Serializable]
    private class Oleada
    {
        public string nombre;
        [Min(1)] public int enemigos = 2;
        public Aparicion[] secuencia;
        [Min(1)] public int maximoSimultaneos = 2;
        [Min(1)] public int tamanioGrupo = 1;
        [Min(0f)] public float intervaloAparicion = 0.9f;
    }

    [Header("Combate")]
    [SerializeField] private Health jugador;
    [SerializeField] private Health jefe;
    [SerializeField] private BossController controladorJefe;
    [SerializeField] private SeguirCamaraX movimientoJefe;
    [SerializeField] private SpriteRenderer imagenJefe;
    [SerializeField] private Collider2D colisionJefe;
    [SerializeField] private EnemigoMenor enemigoPrefab;
    [SerializeField] private RecompensasCombate recompensas;

    [Header("Oleadas")]
    [SerializeField] private Oleada[] oleadas = { new Oleada(), new Oleada(), new Oleada() };
    [SerializeField, Min(0f)] private float esperaInicial = 1.5f;
    [SerializeField, Min(0f)] private float esperaEntreOleadas = 3f;
    [SerializeField, Min(0f)] private float esperaAntesJefe = 4f;
    [SerializeField, Min(0.1f)] private float avisoAparicion = 0.8f;
    [SerializeField, Min(1f)] private float distanciaSeguraJugador = 4f;
    [SerializeField] private Collider2D sueloArena;
    [SerializeField] private float distanciaAparicion = 10.8f;
    [SerializeField] private float alturaAparicion = -2.7f;
    [Tooltip("Cuánto más arriba que los demás aparecen los Cell Junior voladores.")]
    [SerializeField, Min(1f)] private float alturaVoladores = 4.5f;
    [SerializeField, Tooltip("Límite superior del área de vuelo, en coordenadas del escenario.")]
    private float techoVuelo = 4.5f;

    internal Rect AreaVuelo
    {
        get
        {
            Limites(out float izquierda, out float derecha);
            float piso = sueloArena != null ? sueloArena.bounds.max.y : alturaAparicion - 1f;
            return Rect.MinMaxRect(izquierda, piso, derecha, Mathf.Max(piso + 2f, techoVuelo));
        }
    }

    [Header("Indicadores")]
    [SerializeField] private GameObject barraJefe;
    [SerializeField] private TMP_Text textoOleadas;

    private readonly HashSet<EnemigoMenor> activos = new HashSet<EnemigoMenor>();
    private int indiceOleada;
    private int porAparecer;
    private bool jefeActivo;
    private bool detenido;
    private readonly HashSet<GameObject> avisos = new HashSet<GameObject>();
    private int entradasEnCurso;
    private PlayerShooting disparo;
    private CinematicaRenato cinematica;
    private EfectosRenatoFinal efectosRenato;
    internal bool EnCinematica => cinematica != null && cinematica.EnCurso;
    public int EntradasEnCurso => entradasEnCurso;
    public int CupoActual => oleadas[Mathf.Clamp(indiceOleada, 0, oleadas.Length - 1)].maximoSimultaneos;
    public EstadoOleadas Estado { get; private set; }
    public int IndiceOleada => indiceOleada;
    public int EnemigosActivos => activos.Count;
    public int EnemigosPorAparecer => porAparecer;
    public bool JefeActivo => jefeActivo;
    public bool FaseJefeAlcanzada => jefeActivo || (oleadas != null && oleadas.Length > 0 &&
        SesionJuego.ProgresoOleadas(gameObject.scene.name) >= oleadas.Length);
    public event Action<int> OleadaSuperada;
    public event Action JefeHabilitado;

    private void Awake()
    {
        if (controladorJefe != null) controladorJefe.enabled = false;
        if (movimientoJefe != null) movimientoJefe.enabled = false;
        if (imagenJefe != null) imagenJefe.enabled = false;
        if (colisionJefe != null) colisionJefe.enabled = false;
        if (jefe != null) jefe.Invulnerable = true;
        if (barraJefe != null) barraJefe.SetActive(false);
        if (jugador != null) disparo = jugador.GetComponent<PlayerShooting>();
        if (jefe != null) cinematica = jefe.GetComponent<CinematicaRenato>();
        if (jefe != null) efectosRenato = jefe.GetComponent<EfectosRenatoFinal>();
        if (cinematica != null) cinematica.Vincular(jugador, textoOleadas != null ? textoOleadas.font : null);
        if (jefe != null && jefe.TryGetComponent(out SegundaFaseRenato segundaFase))
            segundaFase.Vincular(this, jugador, textoOleadas != null ? textoOleadas.font : null);
        CambiarEstado(EstadoOleadas.Preparacion);
    }

    private void OnEnable()
    {
        if (jugador != null) jugador.OnMuerte += AlMorirJugador;
        if (jefe != null) jefe.OnMuerte += AlVencerJefe;
    }

    private void OnDisable()
    {
        if (jugador != null) jugador.OnMuerte -= AlMorirJugador;
        if (jefe != null) jefe.OnMuerte -= AlVencerJefe;
        Detener();
        foreach (var enemigo in activos)
            if (enemigo != null)
            {
                enemigo.Eliminado -= AlEliminarEnemigo;
                enemigo.Retirado -= AlEliminarEnemigo;
            }
        activos.Clear();
    }

    private void Start()
    {
        if (jugador == null || jefe == null || controladorJefe == null ||
            oleadas == null || oleadas.Length == 0 || !OleadasConfiguradas())
        {
            Debug.LogError("La fase de oleadas necesita jugador, jefe y enemigos configurados.", this);
            Detener();
            return;
        }
        indiceOleada = Mathf.Clamp(SesionJuego.ProgresoOleadas(gameObject.scene.name), 0, oleadas.Length);
        if (SesionJuego.TienePuntoControlRenato(gameObject.scene.name))
        {
            indiceOleada = oleadas.Length;
            ActivarJefe();
            return;
        }
        if (indiceOleada == oleadas.Length) StartCoroutine(EntrarJefe());
        else StartCoroutine(EjecutarOleadas());
    }

    private bool OleadasConfiguradas()
    {
        foreach (var ronda in oleadas)
        {
            if (ronda == null) return false;
            if (ronda.secuencia == null || ronda.secuencia.Length == 0)
            {
                if (enemigoPrefab == null) return false;
                continue;
            }
            foreach (var entrada in ronda.secuencia)
                if (entrada == null || entrada.prefab == null) return false;
        }
        return true;
    }

    private IEnumerator EjecutarOleadas()
    {
        if (indiceOleada == 0 && cinematica != null)
        {
            OcultarObjetivo();
            yield return cinematica.PresentarInicial();
        }
        yield return Esperar(esperaInicial, EstadoOleadas.Preparacion);
        for (; indiceOleada < oleadas.Length && !detenido; indiceOleada++)
        {
            var ronda = oleadas[indiceOleada];
            int cantidad = ronda.secuencia != null && ronda.secuencia.Length > 0
                ? ronda.secuencia.Length : Mathf.Max(1, ronda.enemigos);
            porAparecer = cantidad;
            CambiarEstado(EstadoOleadas.Combate);
            efectosRenato?.AvisarOleada(false);
            ActualizarTexto();

            int lanzadas = 0;
            while ((lanzadas < cantidad || entradasEnCurso > 0) && !detenido)
            {
                int espacio = Mathf.Max(1, ronda.maximoSimultaneos) - activos.Count - entradasEnCurso;
                int grupo = Mathf.Min(Mathf.Max(1, ronda.tamanioGrupo), espacio, cantidad - lanzadas);
                if (grupo <= 0) { yield return null; continue; }
                for (int n = 0; n < grupo; n++)
                {
                    var entrada = ronda.secuencia != null && ronda.secuencia.Length > 0 ? ronda.secuencia[lanzadas] : null;
                    entradasEnCurso++;
                    StartCoroutine(AnunciarYCrear(entrada, lanzadas++));
                }
                yield return new WaitForSeconds(Mathf.Max(0.05f, ronda.intervaloAparicion));
            }

            while (activos.Count > 0 && !detenido) yield return null;
            if (detenido) yield break;
            LimpiarProyectiles();
            efectosRenato?.AvisarOleada(true);
            SesionJuego.GuardarProgresoOleadas(gameObject.scene.name, indiceOleada + 1);
            OleadaSuperada?.Invoke(indiceOleada + 1);
            if (indiceOleada < oleadas.Length - 1)
                yield return Esperar(esperaEntreOleadas, EstadoOleadas.Descanso);
        }
        if (!detenido) yield return EntrarJefe();
    }

    private IEnumerator EntrarJefe()
    {
        jefe.Invulnerable = true;
        LimpiarProyectiles();
        if (cinematica == null) yield return Esperar(esperaAntesJefe, EstadoOleadas.EntradaJefe);
        else CambiarEstado(EstadoOleadas.EntradaJefe);
        if (!detenido && cinematica != null)
        {
            OcultarObjetivo();
            yield return cinematica.PresentarTrasOleadas();
        }
        if (!detenido) ActivarJefe();
    }

    private IEnumerator Esperar(float segundos, EstadoOleadas estado)
    {
        CambiarEstado(estado);
        string oleada = $"OLEADA {indiceOleada + 1}/{oleadas.Length}";
        (string titulo, string mensaje) = estado switch
        {
            EstadoOleadas.EntradaJefe => ("RENATO PUENTE", "Llega en "),
            EstadoOleadas.Descanso => ($"{oleada} SUPERADA", "Recoge las recompensas · "),
            _ => (oleada, "Empieza en ")
        };
        int ultimoSegundo = -1;
        float restante = Mathf.Max(0f, segundos);
        while (restante > 0f && !detenido)
        {
            int segundo = Mathf.CeilToInt(restante);
            if (segundo != ultimoSegundo)
            {
                ultimoSegundo = segundo;
                MostrarObjetivo(titulo, $"{mensaje}{segundo} s");
            }
            restante -= Time.deltaTime;
            yield return null;
        }
    }

    private void Limites(out float izquierda, out float derecha)
    {
        izquierda = -Mathf.Abs(distanciaAparicion) - 1f;
        derecha = Mathf.Abs(distanciaAparicion) + 1f;
        if (sueloArena == null) return;
        izquierda = sueloArena.bounds.min.x + 0.8f;
        derecha = sueloArena.bounds.max.x - 0.8f;
    }

    private bool EsSeguro(Vector2 punto, GameObject ignorar = null)
    {
        if (jugador == null || Mathf.Abs(punto.x - jugador.transform.position.x) < distanciaSeguraJugador) return false;
        foreach (var otro in activos)
            if (otro != null && Vector2.Distance(punto, otro.transform.position) < 1.7f) return false;
        foreach (var marca in avisos)
            if (marca != null && marca != ignorar && Vector2.Distance(punto, marca.transform.position) < 1.7f) return false;
        var obstaculo = Physics2D.OverlapCircle(punto, 0.6f, LayerMask.GetMask("Ground"));
        return obstaculo == null || obstaculo.isTrigger;
    }

    private bool BuscarPosicion(int numero, EnemigoMenor.TipoAtaque tipo, out Vector2 posicion)
    {
        Limites(out float izquierda, out float derecha);
        bool desdeIzquierda = (numero + indiceOleada) % 2 == 0;
        bool cercano = tipo == EnemigoMenor.TipoAtaque.Cercano;
        if (tipo == EnemigoMenor.TipoAtaque.Volador)
        {
            // Los voladores aparecen arriba, en las esquinas, y bajan en diagonal.
            for (int lado = 0; lado < 2; lado++)
            {
                bool izquierdo = desdeIzquierda == (lado == 0);
                posicion = new Vector2(izquierdo ? izquierda + 0.6f : derecha - 0.6f, alturaAparicion + alturaVoladores);
                if (EsSeguro(posicion)) return true;
            }
        }
        if (cercano)
        {
            // Anunciar en el flanco de la oleada, a una distancia que permita disputar la entrada.
            float distancia = distanciaSeguraJugador + 1.8f;
            for (int lado = 0; lado < 2; lado++)
            {
                float signo = desdeIzquierda == (lado == 0) ? -1f : 1f;
                float x = Mathf.Clamp(jugador.transform.position.x + signo * distancia, izquierda, derecha);
                posicion = new Vector2(x, alturaAparicion);
                if (EsSeguro(posicion)) return true;
            }
        }
        for (int i = 0; i <= 20; i++)
        {
            float t = i / 20f;
            float x = Mathf.Lerp(izquierda + 0.2f, derecha - 0.2f, desdeIzquierda ? t : 1f - t);
            posicion = new Vector2(x, alturaAparicion);
            if (EsSeguro(posicion)) return true;
        }
        posicion = default;
        return false;
    }

    private IEnumerator AnunciarYCrear(Aparicion entrada, int numero, bool refuerzo = false)
    {
        var prefab = entrada != null ? entrada.prefab : enemigoPrefab;
        while (!detenido)
        {
            if (!BuscarPosicion(numero, prefab.Tipo, out Vector2 posicion)) { yield return null; continue; }
            var aviso = new GameObject("Aviso de entrada");
            aviso.transform.SetParent(transform);
            aviso.transform.position = posicion;
            var color = prefab.GetComponent<SpriteRenderer>().color;
            aviso.AddComponent<AvisoEntradaEnemigo>().Configurar(color, avisoAparicion);
            avisos.Add(aviso);
            ActualizarTexto();
            yield return new WaitForSeconds(Mathf.Max(0.1f, avisoAparicion));
            bool seguro = EsSeguro(posicion, aviso);
            avisos.Remove(aviso);
            aviso.SetActive(false); Destroy(aviso);
            // Se vuelve a comprobar: el jugador pudo acercarse durante el aviso.
            if (detenido) yield break;
            if (!seguro)
            {
                ActualizarTexto();
                continue;
            }
            Limites(out float izquierda, out float derecha);
            var enemigo = Instantiate(prefab, posicion, Quaternion.identity, transform);
            if (refuerzo) enemigo.JefeDeRefuerzo = jefe.GetComponent<SegundaFaseRenato>();
            enemigo.Configurar(jugador, izquierda, derecha);
            if (entrada != null && !refuerzo)
                enemigo.ConfigurarRecompensa(entrada.recompensa, entrada.probabilidadRecompensa, recompensas);
            enemigo.Eliminado += AlEliminarEnemigo;
            enemigo.Retirado += AlEliminarEnemigo;
            activos.Add(enemigo);
            entradasEnCurso--;
            if (!refuerzo) porAparecer--;
            ActualizarTexto();
            yield break;
        }
    }

    private void AlEliminarEnemigo(EnemigoMenor enemigo)
    {
        enemigo.Eliminado -= AlEliminarEnemigo;
        enemigo.Retirado -= AlEliminarEnemigo;
        if (activos.Remove(enemigo) && Estado == EstadoOleadas.Combate) ActualizarTexto();
    }

    private void ActualizarTexto()
    {
        if (textoOleadas == null || indiceOleada >= oleadas.Length) return;
        string nombre = oleadas[indiceOleada].nombre;
        if (avisos.Count > 1) nombre = "Llegan varios enemigos";
        else
            foreach (var aviso in avisos)
                nombre = aviso.transform.position.x < jugador.transform.position.x ? "Enemigos por la izquierda" : "Enemigos por la derecha";
        int restantes = activos.Count + porAparecer;
        string enemigos = restantes == 1 ? "ENEMIGO" : "ENEMIGOS";
        MostrarObjetivo($"OLEADA {indiceOleada + 1}/{oleadas.Length}  ·  {restantes} {enemigos}", nombre);
    }

    private void MostrarObjetivo(string titulo, string detalle)
    {
        HudCombate.MostrarIndicador(textoOleadas, $"<b><color=#FAB443>{titulo}</color></b>\n{detalle}");
    }

    internal void OcultarObjetivo() => HudCombate.MostrarIndicador(textoOleadas, "");

    internal void ObjetivoFaseDorada() => MostrarObjetivo("RENATO PUENTE · FASE 2/2", SegundaFaseRenato.InstruccionFaseDorada);

    internal void MostrarAvisoEsquiva(string texto) => MostrarObjetivo("RENATO PUENTE · FASE 1/2", texto);

    internal void RestaurarObjetivoJefe()
    {
        if (detenido || !jefeActivo) return;
        if (jefe.TryGetComponent(out SegundaFaseRenato fase) && fase.FueraDePrimeraFase) return;
        MostrarObjetivo("RENATO PUENTE · FASE 1/2", "Esquiva y dispara.");
    }

    private void CambiarEstado(EstadoOleadas estado)
    {
        Estado = estado;
        bool descanso = estado != EstadoOleadas.Combate && estado != EstadoOleadas.Jefe;
        if (disparo != null) disparo.SuspenderMejora = descanso;
        if (recompensas != null) recompensas.EnDescanso = descanso;
        FeedbackCombate.Presion(gameObject.scene, estado == EstadoOleadas.Combate && indiceOleada == oleadas.Length - 1);
        if (estado == EstadoOleadas.Detenido) OcultarObjetivo();
    }

    private void ActivarJefe()
    {
        if (detenido || jefeActivo || activos.Count != 0 || porAparecer != 0) return;
        LimpiarProyectiles();
        jefeActivo = true;
        CambiarEstado(EstadoOleadas.Jefe);
        SesionJuego.GuardarProgresoOleadas(gameObject.scene.name, oleadas.Length);
        MostrarObjetivo("RENATO PUENTE · FASE 1/2", "Esquiva y dispara.");
        if (barraJefe != null) barraJefe.SetActive(true);
        jefe.Invulnerable = false;
        if (imagenJefe != null) imagenJefe.enabled = true;
        if (colisionJefe != null) colisionJefe.enabled = true;
        if (jefe.TryGetComponent(out SegundaFaseRenato segundaFase) && segundaFase.RestaurarPuntoControl())
        {
            JefeHabilitado?.Invoke();
            return;
        }
        efectosRenato?.MusicaPrimeraFase();
        controladorJefe.enabled = true;
        JefeHabilitado?.Invoke();
    }

    internal void LimpiarProyectiles()
    {
        foreach (var bala in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            if (bala.gameObject.scene == gameObject.scene)
            {
                bala.gameObject.SetActive(false);
                Destroy(bala.gameObject);
            }
    }

    private void RetirarAviso()
    {
        foreach (var aviso in avisos) if (aviso != null) { aviso.SetActive(false); Destroy(aviso); }
        avisos.Clear(); entradasEnCurso = 0;
    }

    private void Detener()
    {
        detenido = true;
        cinematica?.Cancelar();
        StopAllCoroutines();
        RetirarAviso();
        CambiarEstado(EstadoOleadas.Detenido);
        foreach (var enemigo in activos) if (enemigo != null) enemigo.enabled = false;
    }

    private void AlMorirJugador()
    {
        if (!jugador.MuerteTemporal && !ConfiguracionCooperativo.HayOtroJugadorVivo(jugador) &&
            !ConfiguracionCooperativo.HayOtroJugadorReapareciendo(jugador)) Detener();
    }

    private void Update()
    {
        if (detenido || jugador == null || jugador.VidaActual > 0) return;
        var activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
        if (activo == null || activo == jugador || activo.VidaActual <= 0) return;
        jugador.OnMuerte -= AlMorirJugador;
        jugador = activo; jugador.OnMuerte += AlMorirJugador;
        disparo = jugador.GetComponent<PlayerShooting>();
        cinematica?.Vincular(jugador, textoOleadas != null ? textoOleadas.font : null);
    }

    internal bool RefuerzoComprometido
    {
        get
        {
            foreach (var enemigo in activos)
                if (enemigo != null && enemigo.isActiveAndEnabled && (enemigo.PreparandoAtaque ||
                    enemigo.EstadoActual == EnemigoMenor.EstadoEnemigo.Carga ||
                    enemigo.EstadoActual == EnemigoMenor.EstadoEnemigo.Disparando)) return true;
            return false;
        }
    }

    internal void IniciarRefuerzosRenato(int maximo, float intervalo)
    {
        if (!detenido && jefeActivo && maximo > 0) StartCoroutine(RefuerzosRenato(maximo, intervalo));
    }

    internal bool FueraDeArena(Vector2 punto)
    {
        Limites(out float izquierda, out float derecha);
        float piso = sueloArena != null ? sueloArena.bounds.max.y : alturaAparicion - 1f;
        return punto.x < izquierda - 2f || punto.x > derecha + 2f ||
            punto.y < piso - 2f || punto.y > piso + 16f;
    }

    private IEnumerator RefuerzosRenato(int maximo, float intervalo)
    {
        Aparicion[] secuencia = oleadas[oleadas.Length - 1].secuencia;
        int numero = 0;
        var espera = new WaitForSeconds(Mathf.Max(0.2f, intervalo));
        while (!detenido)
        {
            yield return espera;
            if (activos.Count + entradasEnCurso >= maximo) continue;
            Aparicion entrada = secuencia != null && secuencia.Length > 0 ? secuencia[numero % secuencia.Length] : null;
            entradasEnCurso++;
            StartCoroutine(AnunciarYCrear(entrada, numero++, true));
        }
    }

    internal void CerrarCombateRenato()
    {
        Detener();
        LimpiarProyectiles();
        foreach (var enemigo in new List<EnemigoMenor>(activos))
            if (enemigo != null)
            {
                enemigo.gameObject.SetActive(false);
                Destroy(enemigo.gameObject);
            }
    }

    private void AlVencerJefe()
    {
        Detener();
        SesionJuego.LimpiarProgresoOleadas();
    }
}
