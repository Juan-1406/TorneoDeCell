using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelManager : MonoBehaviour
{
    [SerializeField] private Health jugador;
    [SerializeField] private TMP_Text textoVidas;
    [SerializeField] private GameObject panelGameOver;
    [SerializeField] private GameObject reintentarDerrota;
    [SerializeField] private float retardo = 1.5f;
    [Header("Victoria")]
    [SerializeField] private Health jefe;
    [SerializeField] private int idJefe = 0;
    [SerializeField] private string nombreJefeResultados;
    [SerializeField] private Sprite poseVictoriaMateo;
    [SerializeField] private PuntuacionNivel puntuacion = new PuntuacionNivel();

    private bool combateFinalizado;
    private bool cambiandoEscena;
    private bool victoria;
    internal bool NuevoRecordPersonal { get; private set; }
    internal bool PermiteReaparicionJugador => !combateFinalizado && !cambiandoEscena;
    internal bool VictoriaFinalDiddy => victoria && jefe != null && jefe.TryGetComponent(out DiddyGonzalez diddy) && diddy.Fase3Activa;
    // Preserve the live statistics through Editor assembly reloads; Awake still
    // obtains the current attempt's data normally when a scene starts.
    [SerializeField, HideInInspector] private EstadisticasNivel estadisticas;
    private PlayerParry parry;
    private SegundaFaseRenato faseRenato;
    private PadrePasta fasePadre;
    private DiddyGonzalez faseDiddy;
    private GameObject resultados;
    private double ultimoInstante;
    private bool relojIniciado;
    private DirectorOleadas directorOleadas;
    private ReaparicionMateo reaparicion;
    private Health jugador2;
    private PlayerParry parry2;

    private void Awake()
    {
        BancoAudioTorneo.DetenerMusicaMenu();
        if (jugador != null)
        {
            jugador.PermiteReaparicion = true;
            reaparicion = jugador.GetComponent<ReaparicionMateo>();
            if (reaparicion == null) reaparicion = jugador.gameObject.AddComponent<ReaparicionMateo>();
        }
        directorOleadas = FindFirstObjectByType<DirectorOleadas>();
        estadisticas = SesionJuego.RestaurarEstadisticas(gameObject.scene.name);
        if (jugador != null) parry = jugador.GetComponent<PlayerParry>();
        if (jefe != null) faseRenato = jefe.GetComponent<SegundaFaseRenato>();
        if (jefe != null) fasePadre = jefe.GetComponent<PadrePasta>();
        if (jefe != null) faseDiddy = jefe.GetComponent<DiddyGonzalez>();
    }

    private void OnEnable()
    {
        if (jugador != null)
        {
            jugador.OnMuerte += AlMorirJugador;
            jugador.DanioAplicado += ContarDanio;
            jugador.OnDanioRecibido += AlRecibirGolpeJugador;
        }
        if (jefe != null) jefe.OnMuerte += AlVencerJefe;
        if (parry != null) parry.BloqueoConfirmado += ContarParryPerfecto;
    }

    private void OnDisable()
    {
        if (jugador != null)
        {
            jugador.OnMuerte -= AlMorirJugador;
            jugador.DanioAplicado -= ContarDanio;
            jugador.OnDanioRecibido -= AlRecibirGolpeJugador;
        }
        if (jugador2 != null)
        {
            jugador2.OnMuerte -= AlMorirJugador2;
            jugador2.DanioAplicado -= ContarDanio2;
            jugador2.OnDanioRecibido -= AlRecibirGolpeJugador;
        }
        if (jefe != null) jefe.OnMuerte -= AlVencerJefe;
        if (parry != null) parry.BloqueoConfirmado -= ContarParryPerfecto;
        if (parry2 != null) parry2.BloqueoConfirmado -= ContarParryPerfecto2;
    }

    private bool Registrando => !combateFinalizado && !cambiandoEscena && !SesionJuego.EnReaparicion;

    private void ContarParryPerfecto(Vector2 contacto, bool perfecto)
    {
        RegistrarParry(0, perfecto);
    }
    private void ContarParryPerfecto2(Vector2 contacto, bool perfecto) => RegistrarParry(1, perfecto);
    private void RegistrarParry(int indice, bool perfecto)
    {
        if (!Registrando || !perfecto) return;
        estadisticas.ParrysPerfectos++;
        estadisticas.Jugador(indice).ParrysPerfectos++;
    }

    private void AlRecibirGolpeJugador()
    {
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.GolpeJugador, .55f);
    }

    private void ContarDanio(int cantidad)
    {
        RegistrarDanio(0, cantidad);
    }
    private void ContarDanio2(int cantidad) => RegistrarDanio(1, cantidad);
    private void RegistrarDanio(int indice, int cantidad)
    {
        if (!Registrando) return;
        estadisticas.DanioRecibido += cantidad;
        estadisticas.Jugador(indice).DanioRecibido += cantidad;
    }

    private void Update()
    {
        ActualizarReloj();
        relojIniciado = true;
    }

    internal void ActualizarReloj()
    {
        double ahora = Time.realtimeSinceStartupAsDouble;
        if (relojIniciado && Registrando && !SesionJuego.EnPausa && Time.timeScale > 0f &&
            (directorOleadas == null || !directorOleadas.EnCinematica) &&
            (faseRenato == null || !faseRenato.EnDialogo) && (fasePadre == null || !fasePadre.EnTransicion) &&
            (faseDiddy == null || !faseDiddy.CambiandoDeFase))
            estadisticas.Segundos += (float)System.Math.Max(0, ahora - ultimoInstante);
        ultimoInstante = ahora;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        ultimoInstante = Time.realtimeSinceStartupAsDouble;
        relojIniciado = false;
        if (!ProgresoJuego.PuedeCargarEscena(gameObject.scene.name))
        {
            VolverASeleccion();
            return;
        }

        if (panelGameOver != null)
        {
            panelGameOver.SetActive(false);
            Button[] opciones = panelGameOver.GetComponentsInChildren<Button>(true);
            if (opciones.Length > 0)
                panelGameOver.AddComponent<VistaMenuCombate>().Componer(opciones,
                    reintentarDerrota != null ? reintentarDerrota : opciones[0].gameObject, true);
        }
        ActualizarTexto();

        if (reaparicion != null && !reaparicion.ValidarAparicionInicial()) return;

        if (ConfiguracionCooperativo.EsCooperativo && jugador != null)
            IniciarMateo2();

        if (jefe != null && SesionJuego.IntentarRestaurarVidaJefe(gameObject.scene.name, out int vidaJefe, out int etapaJefe))
        {
            if (fasePadre != null && etapaJefe == 2) fasePadre.RestaurarProcesion(vidaJefe);
            else
            {
                jefe.RestaurarVida(vidaJefe);
                if (fasePadre != null) fasePadre.RestaurarFase();
            }
        }
    }

    private void IniciarMateo2()
    {
        ConfiguracionCooperativo.ActualizarLucesMandos();
        var copia = Instantiate(jugador.gameObject, jugador.transform.position + Vector3.right * 1.15f, Quaternion.identity);
        copia.name = IdentidadJugadores.Cooperativo;
        jugador2 = copia.GetComponent<Health>();
        jugador2.PermiteReaparicion = true;
        if (copia.TryGetComponent(out PlayerMovement mov2)) mov2.IndiceJugador = 1;
        if (copia.TryGetComponent(out MateoSpriteAnimator anim2))
            anim2.AplicarAspectoCooperativo();
        parry2 = copia.GetComponent<PlayerParry>();
        jugador2.OnMuerte += AlMorirJugador2;
        jugador2.DanioAplicado += ContarDanio2;
        jugador2.OnDanioRecibido += AlRecibirGolpeJugador;
        if (parry2 != null) parry2.BloqueoConfirmado += ContarParryPerfecto2;
        FindFirstObjectByType<HudCombate>()?.ActivarModoCooperativo(jugador2);
        SeguimientoCamaraCooperativo.Iniciar(jugador, jugador2);
    }

    private void AlMorirJugador()
    {
        if (combateFinalizado || cambiandoEscena || SesionJuego.EnReaparicion) return;
        if (jugador2 != null)
        {
            AlMorirEnCooperativo(jugador, jugador2);
            return;
        }
        ActualizarReloj();
        if (jugador.MuerteTemporal) estadisticas.Jugador(0).VidasExtraUsadas++;
        SesionJuego.VidasExtra--;
        ActualizarTexto();
        if (jugador.MuerteTemporal) StartCoroutine(reaparicion.Ejecutar(retardo));
        else
        {
            FinalizarCombate();
            SesionJuego.LimpiarPuntoControlRenato();
            Invoke(nameof(MostrarGameOver), retardo);
        }
    }

    private void AlMorirJugador2()
    {
        if (combateFinalizado || cambiandoEscena || SesionJuego.EnReaparicion) return;
        AlMorirEnCooperativo(jugador2, jugador);
    }

    private void AlMorirEnCooperativo(Health caido, Health companero)
    {
        ActualizarReloj();
        bool puedeVolver = SesionJuego.GastarVidaExtra(caido.GetComponent<PlayerMovement>().IndiceJugador);
        if (puedeVolver) estadisticas.Jugador(caido.GetComponent<PlayerMovement>().IndiceJugador).VidasExtraUsadas++;
        ActualizarTexto();
        bool companeroVivo = companero != null && companero.gameObject.activeInHierarchy && companero.VidaActual > 0;
        if (puedeVolver)
        {
            if (companeroVivo) StartCoroutine(ReaparecerJuntoACompanero(caido, companero));
            else StartCoroutine(caido.GetComponent<ReaparicionMateo>().Ejecutar(retardo));
        }
        else
        {
            caido.gameObject.SetActive(false);
            if (companeroVivo) return;
            if (companero != null && companero.MuerteTemporal)
                StartCoroutine(companero.GetComponent<ReaparicionMateo>().Ejecutar(retardo));
            else
            {
                FinalizarCombate();
                SesionJuego.LimpiarPuntoControlRenato();
                Invoke(nameof(MostrarGameOver), retardo);
            }
        }
    }

    private System.Collections.IEnumerator ReaparecerJuntoACompanero(Health caido, Health companero)
    {
        if (faseDiddy != null)
        {
            yield return caido.GetComponent<ReaparicionMateo>().EjecutarRegresoCooperativoDiddy(companero, retardo);
            yield break;
        }
        caido.gameObject.SetActive(false);
        yield return new WaitForSeconds(retardo);
        if (combateFinalizado || caido == null) yield break;
        Vector3 destino = companero != null && companero.gameObject.activeInHierarchy
            ? companero.transform.position + Vector3.up * .4f
            : caido.transform.position;
        caido.transform.position = destino;
        caido.GetComponent<DerrotaMateoRenato>()?.Restaurar();
        caido.gameObject.SetActive(true);
        caido.RestaurarVida(caido.VidaMaxima);
        caido.DarInvulnerabilidad(2f);
    }

    private void MostrarGameOver()
    {
        if (panelGameOver != null) panelGameOver.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ReintentarJuego()
    {
        if (cambiandoEscena) return;
        SesionJuego.ReiniciarIntento();
        SesionJuego.SoltarEntradaDeMenu = true;
        RecargarNivel();
    }

    public void ReintentarVictoria()
    {
        if (!victoria || cambiandoEscena) return;
        SesionJuego.HabilitarRepeticion(gameObject.scene.name);
        ReintentarJuego();
    }

    private void RecargarNivel()
    {
        if (cambiandoEscena) return;
        if (!ProgresoJuego.PuedeCargarEscena(gameObject.scene.name))
        {
            VolverASeleccion();
            return;
        }

        cambiandoEscena = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

#if UNITY_EDITOR
    // Only the editor shortcut calls this; the normal life/respawn flow is unchanged.
    internal bool RestaurarMateoPruebasDiddy(bool restaurarSalud, int vidas)
    {
        if (SesionJuego.EnReaparicion || combateFinalizado || cambiandoEscena ||
            jugador == null || jugador.VidaActual <= 0 ||
            (jugador2 != null && (!jugador2.gameObject.activeInHierarchy || jugador2.VidaActual <= 0))) return false;
        SesionJuego.VidasExtra = Mathf.Max(1, vidas);
        SesionJuego.VidasExtraLucas = Mathf.Max(1, vidas);
        if (restaurarSalud)
        {
            jugador.Curar(jugador.VidaMaxima);
            if (jugador2 != null) jugador2.Curar(jugador2.VidaMaxima);
        }
        ActualizarTexto();
        return true;
    }
#endif

    internal void ActualizarTextoVidas() => ActualizarTexto();

    private void ActualizarTexto()
    {
        if (textoVidas == null) return;
        var hud = textoVidas.GetComponentInParent<HudCombate>();
        if (hud != null) hud.MostrarVidasExtra(SesionJuego.VidasExtra);
        else textoVidas.text = "Vidas extra: " + SesionJuego.VidasExtra;
    }

    private void AlVencerJefe()
    {
        // Un proyectil ya en contacto puede vencer al jefe en el mismo frame de la baja.
        if (SesionJuego.EnReaparicion)
        {
            StartCoroutine(VictoriaTrasReaparicion());
            return;
        }
        if (!FinalizarCombate()) return;

        victoria = true;
        SesionJuego.LimpiarPuntoControlRenato();
        bool padrePasta = idJefe == 1 && jefe.TryGetComponent<PadrePasta>(out _);
        if (padrePasta)
        {
            if (!ProgresoJuego.PadrePastaFaseUnoSuperada) ProgresoJuego.MarcarPadrePastaFaseUnoSuperada();
        }
        if (!ProgresoJuego.JefeDerrotado(idJefe)) ProgresoJuego.MarcarDerrotado(idJefe);

        ResultadoNivel puntuacionFinal = puntuacion.Calcular(estadisticas);
        NuevoRecordPersonal = !ConfiguracionCooperativo.EsCooperativo &&
            puntuacionFinal.Total > ProgresoJuego.RecordNivel(gameObject.scene.name);
        int record = ConfiguracionCooperativo.EsCooperativo
            ? ProgresoJuego.GuardarRecordCooperativo(gameObject.scene.name, puntuacionFinal.Total)
            : ProgresoJuego.GuardarRecordNivel(gameObject.scene.name, puntuacionFinal.Total);
        Canvas canvas = textoVidas != null ? textoVidas.GetComponentInParent<Canvas>() : null;
        if (canvas == null || jugador == null)
        {
            VolverASeleccion();
            return;
        }
        string nombre = fasePadre != null && fasePadre.ProcesionAlcanzada ? "Padre Pasta / Padre Predicador" :
            !string.IsNullOrWhiteSpace(nombreJefeResultados) ? nombreJefeResultados :
            padrePasta ? "Padre Pasta" : "Renato Puente";
        resultados = ResultadosCombate.Mostrar(canvas, textoVidas.font, poseVictoriaMateo, nombre,
            VictoriaFinalDiddy ? "Torneo superado" : "Combate superado", estadisticas, puntuacionFinal,
            record, puntuacion.Clasificar(puntuacionFinal.Total), this);
    }

    private System.Collections.IEnumerator VictoriaTrasReaparicion()
    {
        while (SesionJuego.EnReaparicion) yield return null;
        AlVencerJefe();
    }

    private bool FinalizarCombate()
    {
        // El primer resultado cierra la ronda; se ignoran impactos posteriores.
        if (combateFinalizado) return false;
        ActualizarReloj();
        combateFinalizado = true;
        if (reaparicion != null) reaparicion.enabled = false;

        foreach (Health objetivoJugador in new[] { jugador, jugador2 })
        {
            if (objetivoJugador == null) continue;
            DetenerComponente(objetivoJugador.GetComponent<PlayerMovement>());
            DetenerComponente(objetivoJugador.GetComponent<PlayerShooting>());
            DetenerComponente(objetivoJugador.GetComponent<PlayerParry>());
            objetivoJugador.Invulnerable = true;

            if (objetivoJugador.TryGetComponent(out Rigidbody2D cuerpo))
            {
                cuerpo.linearVelocity = Vector2.zero;
                cuerpo.simulated = false;
            }
        }

        if (jefe != null) jefe.Invulnerable = true;
        if (jefe != null && jefe.TryGetComponent(out PadrePasta padrePasta))
            DetenerComponente(padrePasta);

        // Tambien cubre escenas de pruebas sin un jefe asignado al LevelManager.
        foreach (BossController controlador in FindObjectsByType<BossController>(FindObjectsSortMode.None))
        {
            if (controlador.gameObject.scene == gameObject.scene)
                DetenerComponente(controlador);
        }

        foreach (Bullet bala in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
        {
            if (bala.gameObject.scene != gameObject.scene) continue;

            // Destroy se aplica al final del frame: desactivar evita mas colisiones ahora.
            bala.gameObject.SetActive(false);
            Destroy(bala.gameObject);
        }

        // La pausa no debe congelar la espera hacia el reintento o la seleccion.
        foreach (PauseManager pausa in FindObjectsByType<PauseManager>(FindObjectsSortMode.None))
        {
            if (pausa.gameObject.scene == gameObject.scene)
                pausa.enabled = false;
        }

        return true;
    }

    private static void DetenerComponente(MonoBehaviour componente)
    {
        if (componente == null) return;

        // Deshabilitar un MonoBehaviour por si solo no cancela sus corutinas.
        componente.StopAllCoroutines();
        componente.enabled = false;
    }

    public void VolverASeleccion()
    {
        if (cambiandoEscena) return;
        cambiandoEscena = true;
        if (resultados != null) resultados.SetActive(false);
        Time.timeScale = 1f;
        SesionJuego.Reiniciar();
        SceneManager.LoadScene("LevelSelect");
    }

    public void VolverAlMenuPrincipal()
    {
        if (cambiandoEscena) return;
        cambiandoEscena = true;
        if (resultados != null) resultados.SetActive(false);
        Time.timeScale = 1f;
        SesionJuego.Reiniciar();
        SceneManager.LoadScene("MainMenu");
    }
}
