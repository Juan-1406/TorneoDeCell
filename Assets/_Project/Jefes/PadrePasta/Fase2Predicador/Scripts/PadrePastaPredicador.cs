using System.Collections;
using UnityEngine;

public sealed partial class PadrePasta
{
    internal const float AlturaPredicador = 1.38f;
    internal const float EscalaPredicador = .69f;
    [Header("Padre Predicador · después de agotar la primera barra")]
    [SerializeField] private bool habilitarProcesion = true;
    [SerializeField, Min(1)] private int vidaPredicador = 600;
    [SerializeField, Min(3f)] private float duracionEntradaPredicador = 4.6f;
    private RecursosPadrePredicador artePredicador;
    private PresentacionPadrePredicador presentacionProcesion;
    private bool procesionAlcanzada, restaurarProcesion, vestidoPredicador, cambiandoApoyos, fraseEnCurso;
    private bool movimientoAntes, disparoAntes, parryAntes, simulacionAntes, invulnerableAntes;
    private bool bloqueoDisparoAntes, suspensionMejoraAntes;
    private float opacidadCambio = 1;
    private int vidaProcesionGuardada, estacionActual = 2, estacionAnterior = 1, frasesPredicador;
    private int ultimoPatronPredicador = -1;
    [Header("Cadencia del Predicador")]
    [SerializeField, Range(.72f, 1f)] private float factorAvisoProcesion = .84f;
    [SerializeField, Range(2, 5)] private int frasesPorTraslado = 3;
    [SerializeField, Range(3, 6)] private int frasesPorDescanso = 4;
    internal bool ProcesionAlcanzada => procesionAlcanzada;
    internal int EtapaParaReserva => procesionAlcanzada ? 2 : 1;
    internal int VidaParaReserva => procesionAlcanzada && vida.VidaActual == 0 ? vidaPredicador : vida.VidaActual;
    internal Sprite RetratoPredicador => artePredicador != null ? artePredicador.retrato : null;
    internal string PatronPredicadorActual { get; private set; }
    internal bool CambiandoApoyos => cambiandoApoyos;
    internal int FrasesPredicador => frasesPredicador;

    private void PrepararSegundaBarra()
    {
        artePredicador = Resources.Load<RecursosPadrePredicador>("PadrePredicador");
        if (habilitarProcesion && artePredicador != null && artePredicador.Listo)
            vida.AplazarMuerte = AplazarPrimeraBarra;
    }

    private bool AplazarPrimeraBarra()
    {
        if (!habilitarProcesion || !isActiveAndEnabled) return false;
        voces?.Detener();
        if (procesionAlcanzada) return ComenzarFinalPredicador();
        procesionAlcanzada = true; EnTransicion = true;
        StopAllCoroutines(); LimpiarAtaques(); escudo.Reiniciar();
        vida.Invulnerable = true; GetComponent<Collider2D>().enabled = false;
        foreach (var p in plataformas) p.Fijar(duracionEntradaPredicador + .2f);
        BloquearDuranteCambio();
        CrearMontajeProcesion();
        StartCoroutine(EntradaPredicador());
        return true;
    }

    private void BloquearDuranteCambio()
    {
        var disparoJugador = jugador.GetComponent<PlayerShooting>();
        movimientoAntes = movimientoJugador.enabled; disparoAntes = disparoJugador.enabled;
        parryAntes = parryJugador != null && parryJugador.enabled;
        bloqueoDisparoAntes = disparoJugador.BloqueadoPorDialogo; suspensionMejoraAntes = disparoJugador.SuspenderMejora;
        var rb = jugador.GetComponent<Rigidbody2D>(); simulacionAntes = rb.simulated;
        movimientoJugador.enabled = false;
        // Desactivar el movimiento termina un dash y devuelve su invulnerabilidad temporal.
        invulnerableAntes = jugador.Invulnerable;
        disparoJugador.BloqueadoPorDialogo = true; disparoJugador.SuspenderMejora = true;
        if (parryJugador != null) parryJugador.enabled = false;
        rb.linearVelocity = Vector2.zero; rb.simulated = false; jugador.Invulnerable = true;
    }

    private void DevolverTrasCambio()
    {
        if (jugador == null || jugador.VidaActual <= 0) return;
        jugador.GetComponent<Rigidbody2D>().simulated = simulacionAntes;
        movimientoJugador.enabled = movimientoAntes;
        jugador.GetComponent<PlayerShooting>().enabled = disparoAntes;
        jugador.GetComponent<PlayerShooting>().BloqueadoPorDialogo = bloqueoDisparoAntes;
        jugador.GetComponent<PlayerShooting>().SuspenderMejora = suspensionMejoraAntes;
        if (parryJugador != null) parryJugador.enabled = parryAntes;
        jugador.Invulnerable = invulnerableAntes;
    }

    private void CrearMontajeProcesion()
    {
        if (presentacionProcesion != null) return;
        presentacionProcesion = new GameObject("Procesión de Padre Predicador").AddComponent<PresentacionPadrePredicador>();
        presentacionProcesion.transform.SetParent(transform.parent, true);
        presentacionProcesion.Configurar(this, artePredicador, materialLineas);
        // Los parlantes del muelle no viajan con el padre ni con sus proyectiles.
        if (visualParlantes != null) visualParlantes.transform.SetParent(presentacionProcesion.transform, true);
    }

    private IEnumerator EntradaPredicador()
    {
        if (SesionJuego.CinematicaVista(gameObject.scene.name, "padre.procesion"))
        {
            EntrarEnProcesion(false);
            DevolverTrasCambio();
            yield break;
        }
        SesionJuego.RegistrarCinematica(gameObject.scene.name, "padre.procesion");
        voces?.ReproducirEscena(MomentoVozJefe.Transformacion);
        AvisoPatron?.Invoke("");
        Vector3 desde = transform.position, hasta = new Vector3(ParadaDerechaPredicador, AlturaPredicador, desde.z);
        FeedbackCombate.Emitir(this, new Color(1, .91f, .72f), 12, 2.5f, .045f);
        for (float t = 0; t < duracionEntradaPredicador; t += Time.deltaTime)
        {
            float p = Mathf.Clamp01(t / duracionEntradaPredicador);
            presentacionProcesion.Transicion(p);
            float salto = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.26f, .7f, p));
            transform.position = Vector3.Lerp(desde, hasta, salto) + Vector3.up * (Mathf.Sin(salto * Mathf.PI) * 1.2f);
            opacidadCambio = p < .4f ? 1 - Mathf.InverseLerp(.18f, .4f, p) : Mathf.InverseLerp(.4f, .6f, p);
            if (p >= .4f && !vestidoPredicador) VestirPredicador();
            pose = vestidoPredicador ? artePredicador.poses[p < .82f ? 1 : 0] : danio;
            yield return null;
        }
        opacidadCambio = 1; transform.position = hasta;
        EntrarEnProcesion(false);
        DevolverTrasCambio();
    }

    internal void RestaurarProcesion(int restante)
    {
        procesionAlcanzada = restaurarProcesion = true; SegundaFaseActiva = true;
        vidaProcesionGuardada = Mathf.Clamp(restante, 1, vidaPredicador);
        vida.IniciarEtapa(vidaPredicador); vida.RestaurarVida(vidaProcesionGuardada);
        if (efectos != null)
        { StopAllCoroutines(); LimpiarAtaques(); EntrarEnProcesion(true); }
    }

    private void VestirPredicador()
    {
        vestidoPredicador = true;
        transform.localScale = Vector3.one * EscalaPredicador;
        reposo = artePredicador.poses[0]; carga = avisoHorizontal = avisoVertical = artePredicador.poses[1];
        disparo = artePredicador.poses[2]; danio = artePredicador.gestos[3];
        var caja = GetComponent<BoxCollider2D>();
        caja.size = new Vector2(1.35f, 3f); caja.offset = new Vector2(0, 1.7f);
        cuerpo.flipX = false; cuerpo.sprite = pose = artePredicador.poses[0];
        bocaMicrofono.localPosition = new Vector3(-.94f, 2.71f);
    }

    private void EntrarEnProcesion(bool reserva)
    {
        procesionAlcanzada = true; restaurarProcesion = false;
        AbrirArenaPredicador(); CrearMontajeProcesion(); VestirPredicador();
        transform.position = new Vector3(ParadaDerechaPredicador, AlturaPredicador, transform.position.z);
        estacionActual = 2; estacionAnterior = 1;
        PrepararEspectaculo(); tramoAnunciado = tramoEnCurso = 0;
        ultimoPatronPredicador = -1;
        coroPresentado = respuestaPresentada = puentePresentado = false;
        EnTransicion = false; SegundaFaseActiva = true; opacidadCambio = 1;
        presentacionProcesion.TerminarTransicion();
        CambiarTema(musicaPredicador, volumenMusica * .35f);
        if (!reserva) vida.IniciarEtapa(vidaPredicador);
        else vida.RestaurarVida(vidaProcesionGuardada);
        vida.Invulnerable = false; GetComponent<Collider2D>().enabled = true;
        for (int i = 0; i < plataformas.Length; i++)
        { plataformas[i].ActivarProcesion(i); plataformas[i].ConfigurarSueloProcesion(PisoProcesion); }
        if (plataformas.Length > 0) StartCoroutine(RelevoPlataformas());
        StartCoroutine(CombatePredicador());
    }

    private IEnumerator RelevoPlataformas()
    {
        int siguiente = 0;
        yield return new WaitForSeconds(6f);
        while (jugador != null && (jugador.VidaActual > 0 || jugador.MuerteTemporal))
        {
            while (fraseEnCurso || Expuesto || HayNotasEnemigas()) yield return null;
            var p = plataformas[siguiente++ % plataformas.Length];
            if (p.Disponible && !p.MovimientoFijado && !p.RefugioMarcado && p != movimientoJugador.PlataformaActual)
            {
                AvisoPatron?.Invoke("<b>CAMBIO DE APOYO</b>\nEl parlante parpadea antes de retirarse.");
                yield return p.RetirarseProcesion(valor => cambiandoApoyos = valor);
            }
            yield return new WaitForSeconds(5.2f);
        }
    }

    private IEnumerator CombatePredicador()
    {
        yield return new WaitForSeconds(1f);
        while (vida.VidaActual > 0 && jugador != null && (jugador.VidaActual > 0 || jugador.MuerteTemporal))
        {
            while (cambiandoApoyos || Expuesto) yield return null;
            fraseEnCurso = true;
            if (TramoPredicador > tramoAnunciado) yield return EsperarArenaLibre();
            yield return AnunciarProgresion();
            RegistrarPermanenciaPredicador();
            if (frasesPredicador > 0 && frasesPredicador % frasesPorTraslado == 0)
            {
                yield return EsperarArenaLibre();
                while (Expuesto) yield return null;
                yield return ViajarPredicador();
            }
            bool elevado = cuerpoJugador.bounds.min.y > alturaMuelle + .8f;
            PatronProcesion patron = ElegirFrasePredicador(elevado);
            PatronPredicadorActual = patron.ToString();
            AmenazasSimultaneas = patron is PatronProcesion.AmenYEco or PatronProcesion.CanonInclinado ? 2 :
                patron == PatronProcesion.CoroDelMuelle || patron == PatronProcesion.PuenteDeSonido ? 3 : 1;
            MaximoAmenazas = Mathf.Max(MaximoAmenazas, AmenazasSimultaneas);
            switch (patron)
            {
                case PatronProcesion.PredicaDoble: yield return PredicaDoble(); break;
                case PatronProcesion.Cortina: yield return DescargaPredicador(true, .95f); break;
                case PatronProcesion.EcosEscalera: yield return EcosEscalera(elevado); break;
                case PatronProcesion.AmenYEco: yield return CombinacionPredicador(elevado); break;
                case PatronProcesion.CoroDelMuelle: yield return CoroDelMuelle(); break;
                case PatronProcesion.LlamadaYRespuesta: yield return LlamadaYRespuesta(); break;
                case PatronProcesion.PuenteDeSonido: yield return PuenteDeSonido(); break;
                case PatronProcesion.CanonInclinado: yield return CanonInclinado(); break;
            }
            AmenazasSimultaneas = 0; frasesPredicador++; AtaquesCompletados++; ultimoPatronPredicador = (int)patron;
            pose = artePredicador.poses[0];
            if (frasesPredicador % frasesPorDescanso == 0)
            {
                yield return EsperarArenaLibre();
                if (!Expuesto) yield return RecuperacionConApoyo();
            }
            fraseEnCurso = false;
            yield return new WaitForSeconds(descansoProcesion * (tramoEnCurso == 2 ? .5f : .75f));
        }
    }

    private IEnumerator ViajarPredicador()
    {
        estacionAnterior = estacionActual;
        estacionActual = (estacionActual + 1 + Random.Range(0, 2)) % 3;
        if (frasesEnSector >= 3)
        {
            int preferida = sectorPermanencia < 0 ? 2 : sectorPermanencia > 0 ? 0 : (estacionAnterior + 1) % 3;
            estacionActual = preferida == estacionAnterior ? 1 : preferida;
        }
        float[] estaciones = { -5.6f, -.5f, ParadaDerechaPredicador };
        Vector3 desde = transform.position, hasta = new Vector3(estaciones[estacionActual], AlturaPredicador, desde.z);
        float duracion = Mathf.Clamp(Mathf.Abs(hasta.x - desde.x) / 9f, .52f, 1.2f);
        pose = artePredicador.poses[0]; AvisoPatron?.Invoke("<b>CAMBIA DE PARADA</b>\nEspera la frenada y mira el aviso.");
        for (float t = 0; t < duracion; t += Time.deltaTime)
        { transform.position = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0, 1, t / duracion)); yield return null; }
        transform.position = hasta;
        cuerpo.flipX = cuerpoJugador.bounds.center.x > transform.position.x;
        bocaMicrofono.localPosition = new Vector3(cuerpo.flipX ? .94f : -.94f, 2.71f);
        yield return new WaitForSeconds(.12f);
    }

    private IEnumerator AmenPredicador()
    { yield return DescargaPredicador(false, .9f); }

    private IEnumerator CombinacionPredicador(bool elevado)
    {
        int version = devoluciones;
        bool cortina = tramoEnCurso == 2 && !elevado && Mathf.Abs(cuerpoJugador.bounds.center.x - transform.position.x) > 6f;
        PatronPredicadorActual = cortina ? "CortinaYEco" : "AmenYEco";
        if (cortina) yield return DescargaPredicador(true, .95f);
        else yield return AmenPredicador();
        if (version == devoluciones) yield return EcoPredicador(version, elevado);
    }

    private IEnumerator PredicaDoble()
    {
        int version = devoluciones;
        yield return DescargaFijadaPredicador(false, .9f, true);
        // El segundo aviso apunta de nuevo; cada trayectoria permanece fijada desde su propio aviso.
        if (version == devoluciones) yield return DescargaFijadaPredicador(false, .8f, true);
    }

    private IEnumerator DescargaPredicador(bool cortina, float aviso)
    { yield return DescargaFijadaPredicador(cortina, aviso, false); }

    private IEnumerator DescargaFijadaPredicador(bool cortina, float aviso, bool doble)
    {
        int version = devoluciones;
        aviso = AvisoEnCadena(aviso);
        if (fraseEnCurso) yield return EsperarAntesDeAviso(aviso, version);
        if (version != devoluciones) yield break;
        pose = artePredicador.gestos[cortina ? 1 : 0];
        cuerpo.flipX = cuerpoJugador.bounds.center.x > transform.position.x;
        bocaMicrofono.localPosition = new Vector3(cuerpo.flipX ? .94f : -.94f, 2.71f);
        Vector2 origen = bocaMicrofono.position;
        Vector2 rumbo = ((Vector2)cuerpoJugador.bounds.center - origen).normalized;
        if (cortina && tramoEnCurso > 0)
        {
            Vector2 blanco = cuerpoJugador.bounds.center;
            Vector2 propuesta = Rotar(rumbo, (frasesPredicador % 2 == 0 ? 1 : -1) * (tramoEnCurso == 1 ? 7f : 11f));
            float x = Mathf.Abs(propuesta.y) > .02f && propuesta.y * (blanco.y - origen.y) > 0
                ? origen.x + propuesta.x * (blanco.y - origen.y) / propuesta.y : blanco.x;
            x = Mathf.Clamp(x, blanco.x - 4.5f, blanco.x + 4.5f);
            float margen = cuerpoJugador.bounds.extents.x + .25f;
            x = Mathf.Clamp(x, limitesMuelle.x + margen, limitesMuelle.y - margen);
            rumbo = (new Vector2(x, blanco.y) - origen).normalized;
        }
        float[] angulos = cortina ? new[] { -28f, -14f, 14f, 28f } : new[] { -20f, 0f, 20f };
        int reflejable = 1;
        var guia = new GameObject(cortina ? "Aviso de cortina con abertura" : "Aviso del amén fijado"); guia.transform.SetParent(efectos, false);
        for (int i = 0; i < angulos.Length; i++)
        { Vector2 d = Rotar(rumbo, angulos[i]); DibujarFlechas(guia.transform, origen, d, AlcancePredicador(origen, d), i == reflejable, aviso); }
        AvisarDescargaPredicador(guia.transform, cortina ? 1 : 0, origen, rumbo, aviso, cortina ? 4 : doble ? 2 : 1);
        AvisoPatron?.Invoke(cortina ? "<b>¡ABRAN PASO!</b>\nPasa entre las dos notas interiores." :
            (doble ? "<b>¡AMÉN, Y OTRA VEZ!</b>" : "<b>¡AMÉN!</b>") + "\nCelestes: cobertura. Rosadas: parry.");
        yield return CargarCompas(origen, aviso, version);
        guia.SetActive(false); Destroy(guia);
        if (version != devoluciones) yield break;
        pose = artePredicador.poses[2];
        voces.Reproducir(MomentoVozJefe.AtaquePotente);
        const float velocidad = 11.5f;
        for (int i = 0; i < angulos.Length; i++)
        {
            Vector2 d = Rotar(rumbo, angulos[i]);
            var n = Lanzar(i == reflejable ? notaRosada : notaCeleste, origen, d, velocidad, 1, AlcancePredicador(origen, d) / velocidad);
            n.PermiteParry = i == reflejable; if (i == reflejable) PintarRosada(n);
        }
        visual.Disparo(origen, rumbo, new Color(.4f, .9f, 1), false);
        yield return new WaitForSeconds(fraseEnCurso ? .12f : .22f);
    }

    private float AlcancePredicador(Vector2 origen, Vector2 direccion)
    {
        float alcance = Alcance(origen, direccion);
        if (direccion.x > .01f) alcance = Mathf.Min(alcance, (limitesMuelle.y + .5f - origen.x) / direccion.x);
        if (direccion.y < -.01f) alcance = Mathf.Min(alcance, (alturaMuelle + .05f - origen.y) / direccion.y);
        alcance = LimitarContraTarima(origen, direccion, alcance);
        return Mathf.Max(.15f, alcance);
    }

    private IEnumerator EcoPredicador(int version, bool aPlataforma)
    { yield return DescargarEco(version, aPlataforma ? cuerpoJugador.bounds.center.y : SueloEcosPredicador + .36f); }

    private IEnumerator EcosEscalera(bool elevado)
    {
        int version = devoluciones;
        bool primeroAlto = elevado || tramoEnCurso > 0 && frasesPredicador % 2 == 0;
        yield return DescargarEco(version, primeroAlto ? (elevado ? cuerpoJugador.bounds.center.y : SueloEcosPredicador + 1.55f) : SueloEcosPredicador + .36f);
        if (version == devoluciones)
            yield return DescargarEco(version, SueloEcosPredicador + (primeroAlto ? .36f : 1.55f));
    }

    private IEnumerator DescargarEco(int version, float y)
    {
        float aviso = AvisoEnCadena(.95f);
        if (fraseEnCurso) yield return EsperarAntesDeAviso(aviso, version);
        if (version != devoluciones) yield break;
        pose = artePredicador.gestos[2];
        float[] estaciones = { -5.6f, -.5f, limitesMuelle.y - .75f };
        float x = estaciones[estacionAnterior];
        if (Mathf.Abs(x - cuerpoJugador.bounds.center.x) < 3.5f)
            x = cuerpoJugador.bounds.center.x < (limitesMuelle.x + limitesMuelle.y) * .5f ? limitesMuelle.y - .75f : limitesMuelle.x + .95f;
        bool alto = y > SueloEcosPredicador + .8f;
        Vector2 origen = new Vector2(x, y), rumbo = Vector2.right * (cuerpoJugador.bounds.center.x < x ? -1 : 1);
        float alcance = rumbo.x < 0 ? x - limitesMuelle.x + .5f : limitesMuelle.y - x + .5f;
        var guia = new GameObject("Aviso del eco fijado"); guia.transform.SetParent(efectos, false);
        DibujarFlechas(guia.transform, origen, rumbo, alcance, false, aviso);
        AvisarDescargaPredicador(guia.transform, 2, origen, rumbo, aviso);
        presentacionProcesion.PrepararEco(origen, rumbo, PisoProcesion(origen.x));
        AvisoPatron?.Invoke(alto ? "<b>ECO EN ESCALERA · ALTO</b>\nBaja o deja pasar la nota sobre ti." : "<b>ECO EN ESCALERA · BAJO</b>\nSalta. Los ecos cambian de altura.");
        for (float t = 0; t < aviso && version == devoluciones; t += Time.deltaTime) yield return null;
        guia.SetActive(false); Destroy(guia);
        if (version == devoluciones)
        {
            var n = Lanzar(notaNaranja, origen, rumbo, 14, 1, alcance / 14f); n.PermiteParry = false; AjustarNota(n, .22f);
            visual.Disparo(origen, rumbo, new Color(1, .65f, .2f), false);
            yield return new WaitForSeconds(fraseEnCurso ? .12f : .25f);
        }
        presentacionProcesion.OcultarEco();
    }

    private void AlParryPredicador()
    {
        float viaje = Vector2.Distance(cuerpoJugador.bounds.center, GetComponent<Collider2D>().bounds.center) / 12f;
        float ventana = recuperacionParry + Mathf.Clamp(viaje, .35f, 1.5f);
        expuestoHasta = Time.time + ventana;
        if (ApoyoOportunidad != null) ApoyoOportunidad.Fijar(ventana);
        espectaculo.Exponer(ventana); pose = artePredicador.gestos[3];
        AvisoPatron?.Invoke("<b>¡PERDIÓ EL VERSÍCULO!</b>\nLibro al revés. ¡Dispara!");
        if (presentacionProcesion != null) presentacionProcesion.OcultarEco();
    }

    private bool NotaPropia(Bullet n) => n != null && (n.transform.IsChildOf(efectos) ||
        presentacionProcesion != null && n.transform.IsChildOf(presentacionProcesion.Notas));

    private void CerrarProcesion()
    {
        RestaurarActorDesenlace();
        CerrarArenaPredicador();
        if (vida.AplazarMuerte == AplazarPrimeraBarra) vida.AplazarMuerte = null;
        if (EnTransicion && jugador != null && (jugador.VidaActual > 0 || jugador.MuerteTemporal)) DevolverTrasCambio();
        if (presentacionProcesion != null)
        { presentacionProcesion.gameObject.SetActive(false); Destroy(presentacionProcesion.gameObject); }
        cambiandoApoyos = fraseEnCurso = false;
        RecuperandoPredicador = false; ApoyoOportunidad = null;
    }
}
