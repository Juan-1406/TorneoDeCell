using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    private readonly Ataque[] aperturaFase1 = { Ataque.Rafaga, Ataque.Flotador, Ataque.Ola };
    private int pasoApertura1;
    private int transicionesCuradas;

    private void RecuperarCorazonTransicion(int faseSuperada)
    {
        if (faseSuperada < 1 || faseSuperada > 2) return;
        int marcaTransicion = 1 << (faseSuperada - 1);
        if ((transicionesCuradas & marcaTransicion) != 0) return;
        // Cada transición se consume una vez, incluso si ya se alcanzó el máximo.
        transicionesCuradas |= marcaTransicion;
        var beneficiados = new List<string>();
        foreach (var salud in FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!salud.CompareTag("Player") || salud.gameObject.scene != gameObject.scene ||
                salud.VidaActual <= 0 && !salud.MuerteTemporal) continue;
            int indice = salud.GetComponent<PlayerMovement>().IndiceJugador;
            if (SesionJuego.ConcederVidaExtra(indice))
                beneficiados.Add(indice == 1 ? IdentidadJugadores.Cooperativo : IdentidadJugadores.Principal);
        }
        if (beneficiados.Count == 0) return;
        FindFirstObjectByType<LevelManager>()?.ActualizarTextoVidas();
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.VidaExtra, .55f, 1f, 1f);
        string premio = !ConfiguracionCooperativo.EsCooperativo ? "¡VIDA EXTRA +1!" :
            beneficiados.Count == 2 ? "+1 VIDA EXTRA PARA AMBOS" : "+1 VIDA EXTRA · " + beneficiados[0].ToUpperInvariant();
        vistaMejoras?.Avisar("FASE " + faseSuperada + " · " + premio, EstiloTorneo.Energia, 2.2f);
    }
    private bool accionAvisada1;
    private bool aturdidoPorFlotador1, comboFase2, presentandoCabina3, cabinaRevelada3;
    private readonly float[] focosApagadosHasta2 = new float[4];
    private readonly HashSet<int> refugiosCombo2 = new HashSet<int>();
    private Health ultimoObjetivoFoto2;
    private VistaMejorasDiddy vistaMejoras;
    private EscudoCabinaDiddy escudoCabina3;
    private GuiaAscensoDiddy guiaAscenso3;
    private AudioClip sonidoPreparacion, sonidoAccion;
    private bool fotografiaEnCurso2;
    private float dronesSuspendidosHasta2;
    internal bool DronesEnEspera2 => comboFase2 || fotografiaEnCurso2 || Time.time < dronesSuspendidosHasta2;
    internal bool AturdidoPorFlotador => aturdidoPorFlotador1;
    internal bool PresentandoCabina => presentandoCabina3;
    internal int PasoApertura => pasoApertura1;
    internal int PasoJackpot { get; private set; } = -1;
    internal Health JugadorFase2Actual => jugador;

    private void PrepararMejoras()
    {
        var hud = FindFirstObjectByType<HudCombate>();
        if (hud != null) vistaMejoras = VistaMejorasDiddy.Crear(hud);
        sonidoPreparacion = CrearTonoAviso(440, .08f);
        sonidoAccion = CrearTonoAviso(880, .12f);
    }

    private static AudioClip CrearTonoAviso(float frecuencia, float duracion)
    {
        const int hz = 22050;
        var muestras = new float[Mathf.CeilToInt(hz * duracion)];
        for (int i = 0; i < muestras.Length; i++)
        {
            float t = (float)i / hz;
            float envolvente = Mathf.Min(1, t / .01f) * Mathf.Clamp01((duracion - t) / .035f);
            muestras[i] = Mathf.Sin(t * frecuencia * 2 * Mathf.PI) * .18f * envolvente;
        }
        var clip = AudioClip.Create("Aviso Diddy " + frecuencia, muestras.Length, 1, hz, false);
        clip.SetData(muestras, 0);
        return clip;
    }

    private void SenalFase1(string texto, int tipo, float duracion)
    {
        if (tipo == 0) accionAvisada1 = false;
        else if (tipo == 1) accionAvisada1 = true;
        if (tipo < 2 && audioEfectos != null)
        {
            AudioClip clip = tipo == 0 ? texto.Contains("FLOTADOR") ? BancoAudioTorneo.DiddyAvisoFlotador :
                texto.Contains("OLA") ? BancoAudioTorneo.DiddyAvisoOla :
                texto.Contains("FLASHES") ? BancoAudioTorneo.DiddyAvisoFlashes : sonidoPreparacion : sonidoAccion;
            audioEfectos.PlayOneShot(clip, .60f);
        }
    }

    private void LimpiarAmenazasSinDisparosDelJugador()
    {
        foreach (var bala in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            if (bala.gameObject.scene == gameObject.scene && bala.gameObject.layer == LayerMask.NameToLayer("EnemyBullet"))
                bala.Terminar(false);
        foreach (var olaActiva in olasActivas) if (olaActiva != null) Destroy(olaActiva.gameObject);
        olasActivas.Clear();
    }

    private void AlParryFlotador(Bullet bala, bool perfecto)
    {
        if (!perfecto || !isActiveAndEnabled || !Fase1Activa || terminando || aturdidoPorFlotador1) return;
        StopAllCoroutines();
        LimpiarAmenazasSinDisparosDelJugador();
        marca.enabled = false; OcultarReticula();
        accionFase1EnCurso = false;
        aturdidoPorFlotador1 = true;
        IniciarVisualFase1("Danio", .45f);
        Mensaje("¡PARRY PERFECTO!\nDiddy quedó aturdido: aprovecha para disparar.");
        SenalFase1("PARRY PERFECTO · DIDDY ATURDIDO", 2, 1f);
        StartCoroutine(RecuperarAturdimiento1());
    }

    private IEnumerator RecuperarAturdimiento1()
    {
        yield return new WaitForSeconds(1f);
        aturdidoPorFlotador1 = false;
        if (!Fase1Activa || terminando || vida.VidaActual <= 0) yield break;
        IniciarVisualFase1("Idle");
        StartCoroutine(Combate());
    }

    internal bool FocoDisponible2(int indice) => indice >= 0 && indice < 4 && Time.time >= focosApagadosHasta2[indice];
    internal float TiempoFocoApagado2(int indice) => indice >= 0 && indice < 4 ? Mathf.Max(0, focosApagadosHasta2[indice] - Time.time) : 0;

    internal void CamaraDestruida2(Vector2 posicion)
    {
        if (!Fase2Activa || Fase3Activa || terminando) return;
        int foco = Mathf.Clamp(Mathf.RoundToInt((posicion.x + 9f) / 6f), 0, 3);
        focosApagadosHasta2[foco] = Time.time + 6f;
        vistaMejoras?.Avisar("CÁMARA DESTRUIDA · FOCO " + (foco + 1) + " APAGADO 6 s", EstiloTorneo.Energia, 3f);
    }

    private IEnumerator ComboLucesEmbestida2()
    {
        comboFase2 = true;
        refugiosCombo2.Clear();
        foreach (var salud in Jugadores2())
            refugiosCombo2.Add(Mathf.Clamp(Mathf.RoundToInt((salud.transform.position.x + 9f) / 6f), 0, 3));
        LimpiarAmenazasSinDisparosDelJugador();
        var refugiosVisibles = new List<SpriteRenderer>();
        foreach (int indice in refugiosCombo2)
        {
            var refugio = CrearVisual2("Refugio del combo", DibujosFase2("Amarillo")[0], new Vector2(-9 + indice * 6, suelo + 5.5f), 1, 17);
            AjustarHaz2(refugio, "Amarillo", .1f);
            refugio.color = new Color(.35f, 1f, .65f, .24f);
            efectosFase2.Add(refugio); refugiosVisibles.Add(refugio);
        }
        Mensaje("COMBO: LUCES → EMBESTIDA\nPrimero el refugio; después salta o usa dash.");
        vistaMejoras?.Avisar("COMBO · LUCES → EMBESTIDA", EstiloTorneo.Oro, 2.6f);
        yield return new WaitForSeconds(.85f);
        yield return Focos2();
        foreach (var refugio in refugiosVisibles) RetirarEfecto2(refugio);
        vistaMejoras?.Avisar("SIGUE LA EMBESTIDA · SALTA O USA DASH", EstiloTorneo.Coral, 2f);
        yield return new WaitForSeconds(.7f);
        yield return Embestida2();
        comboFase2 = false; refugiosCombo2.Clear();
        vistaMejoras?.Avisar("FIN DEL COMBO · RECUPERACIÓN", EstiloTorneo.Energia, 1.3f);
        yield return new WaitForSeconds(1.3f);
    }

    private Health ElegirObjetivoFoto2()
    {
        Health primero = null, siguiente = null;
        foreach (var salud in Jugadores2())
        {
            if (!salud.gameObject.activeInHierarchy) continue;
            if (primero == null || IndiceParticipante(salud) < IndiceParticipante(primero)) primero = salud;
            if (salud != ultimoObjetivoFoto2) siguiente = salud;
        }
        var elegido = ultimoObjetivoFoto2 == null ? primero : siguiente != null ? siguiente : primero;
        ultimoObjetivoFoto2 = elegido;
        return elegido;
    }

    private static int IndiceParticipante(Health salud) => salud.TryGetComponent(out PlayerMovement movimiento) ? movimiento.IndiceJugador : 0;

    private void BuscarParticipanteActivo()
    {
        if (jugador != null && jugador.VidaActual > 0 && jugador.gameObject.activeInHierarchy) return;
        Health activo = ConfiguracionCooperativo.ObtenerSaludActiva(jugador);
        if (activo == null || activo == jugador || activo.VidaActual <= 0) return;
        if (jugador != null) jugador.OnMuerte -= Detener;
        jugador = activo; jugador.OnMuerte += Detener;
        colisionJugador = jugador.GetComponent<Collider2D>();
        impulso = jugador.GetComponent<Unity.Cinemachine.CinemachineImpulseSource>();
    }

    private void PrepararPanelRobot3() => vistaMejoras?.PrepararRobot(partesRobot3);
    internal void RebotarCabina3(PuntoDebilRobotDiddy cabina)
    {
        if (!Fase3Activa || CambiandoDeFase || terminando || !cabina.Salud.EsInvulnerable) return;
        if (escudoCabina3 == null) escudoCabina3 = EscudoCabinaDiddy.Crear(cabina.transform, material, aviso.font);
        if (escudoCabina3.Rebotar()) audioEfectos?.PlayOneShot(BancoAudioTorneo.DiddyEscudo, .5f);
    }
    private void MostrarPasoJackpot(int paso, string ultimo)
    {
        PasoJackpot = paso;
        vistaMejoras?.Jackpot(paso, ultimo);
    }

    private void RevelarCabina3()
    {
        if (cabinaRevelada3 || terminando) return;
        cabinaRevelada3 = true;
        StopAllCoroutines(); LimpiarPeligrosRobot3();
        enAtaqueRobot3 = false; presentandoCabina3 = true;
        finReaccionRobot3 = 0;
        MostrarPasoJackpot(-1, "");
        partesRobot3[3].Salud.Invulnerable = false;
        if (escudoCabina3 != null) escudoCabina3.Ocultar();
        partesRobot3[3].name = "Cabina vulnerable";
        vistaMejoras?.ActualizarCabina();
        guiaAscenso3 = GuiaAscensoDiddy.Crear(azotea3, material, aviso.font);
        StartCoroutine(PresentarCabina3());
    }

    private IEnumerator PresentarCabina3()
    {
        EstadoRobot3 = "Cabina expuesta";
        Mensaje("¡LA CABINA ESTÁ EXPUESTA!\nAscenso seguro: sube y prepara el ataque final.");
        vistaMejoras?.Avisar("CABINA EXPUESTA · PREPARA EL ASCENSO", EstiloTorneo.Energia, 2.6f);
        Pose3("Danio", .8f);
        Fx3("Chispas", partesRobot3[3].transform.position, 2f);
        impulso?.GenerateImpulse(.04f);
        yield return new WaitForSeconds(.8f);
        Pose3(IdleRobot3);
        yield return new WaitForSeconds(.8f);
        presentandoCabina3 = false;
        if (!terminando && vida.VidaActual > 0) StartCoroutine(CombateRobot3());
    }

    private void ActualizarMejoras()
    {
        if (!Fase2Activa || Fase3Activa) return;
        for (int i = 0; i < focosFase2.Count && i < 4; i++)
            if (focosFase2[i] != null) focosFase2[i].color = FocoDisponible2(i) ? Color.white : new Color(.25f, .45f, .6f, .55f);
    }

    private void CerrarMejoras()
    {
        aturdidoPorFlotador1 = comboFase2 = presentandoCabina3 = false;
        refugiosCombo2.Clear();
        if (vistaMejoras != null) Destroy(vistaMejoras.gameObject);
    }

    private void DestruirSonidosAviso()
    {
        if (sonidoPreparacion != null) Destroy(sonidoPreparacion);
        if (sonidoAccion != null) Destroy(sonidoAccion);
    }
}
