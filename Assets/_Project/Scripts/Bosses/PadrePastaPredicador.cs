using System.Collections;
using UnityEngine;

public sealed partial class PadrePasta
{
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
        if (!habilitarProcesion || procesionAlcanzada || !isActiveAndEnabled) return false;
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
        AvisoPatron?.Invoke("");
        Vector3 desde = transform.position, hasta = new Vector3(5.22f, -.85f, desde.z);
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
        reposo = artePredicador.poses[0]; carga = avisoHorizontal = avisoVertical = artePredicador.poses[1];
        disparo = artePredicador.poses[2]; danio = artePredicador.poses[3];
        var caja = GetComponent<BoxCollider2D>();
        caja.size = new Vector2(1.2f, 2.75f); caja.offset = new Vector2(0, 1.65f);
        cuerpo.flipX = false; cuerpo.sprite = pose = artePredicador.poses[0];
        bocaMicrofono.localPosition = new Vector3(-.94f, 2.71f);
    }

    private void EntrarEnProcesion(bool reserva)
    {
        procesionAlcanzada = true; restaurarProcesion = false;
        CrearMontajeProcesion(); VestirPredicador();
        transform.position = new Vector3(5.22f, -.85f, transform.position.z);
        estacionActual = 2; estacionAnterior = 1;
        EnTransicion = false; SegundaFaseActiva = true; opacidadCambio = 1;
        presentacionProcesion.TerminarTransicion();
        if (!reserva) vida.IniciarEtapa(vidaPredicador);
        else vida.RestaurarVida(vidaProcesionGuardada);
        vida.Invulnerable = false; GetComponent<Collider2D>().enabled = true;
        for (int i = 0; i < plataformas.Length; i++) plataformas[i].ActivarProcesion(i);
        StartCoroutine(RelevoPlataformas());
        StartCoroutine(CombatePredicador());
    }

    private IEnumerator RelevoPlataformas()
    {
        int siguiente = 0;
        yield return new WaitForSeconds(6f);
        while (jugador != null && jugador.VidaActual > 0)
        {
            while (fraseEnCurso || Expuesto || HayNotasEnemigas()) yield return null;
            var p = plataformas[siguiente++ % plataformas.Length];
            if (p.Disponible && !p.MovimientoFijado)
            {
                AvisoPatron?.Invoke("<b>CAMBIO DE APOYO</b>\nEl parlante parpadea antes de retirarse.");
                yield return p.RetirarseProcesion(valor => cambiandoApoyos = valor);
            }
            yield return new WaitForSeconds(3.8f);
        }
    }

    private IEnumerator CombatePredicador()
    {
        yield return new WaitForSeconds(1f);
        while (vida.VidaActual > 0 && jugador != null && jugador.VidaActual > 0)
        {
            while (cambiandoApoyos || Expuesto) yield return null;
            fraseEnCurso = true;
            if (frasesPredicador > 0) yield return ViajarPredicador();
            bool elevado = cuerpoJugador.bounds.min.y > alturaMuelle + .8f;
            int patron = frasesPredicador < 3 ? frasesPredicador : Random.Range(0, 4);
            if (patron == ultimoPatronPredicador) patron = (patron + 1) % 4;
            if (patron == 3 && vida.VidaActual > vidaPredicador * .7f) patron = elevado ? 2 : 0;
            PatronPredicadorActual = patron == 0 ? "Amen" : patron == 1 ? "Eco" : patron == 2 ? "Apoyo" : "AmenYEco";
            AmenazasSimultaneas = patron == 3 ? 2 : 1;
            MaximoAmenazas = Mathf.Max(MaximoAmenazas, AmenazasSimultaneas);
            if (patron == 0) yield return AmenPredicador();
            else if (patron == 1) yield return EcoPredicador(devoluciones, elevado);
            else if (patron == 2) { yield return CaidaParlante(); pose = artePredicador.poses[0]; }
            else
            {
                int version = devoluciones;
                yield return AmenPredicador();
                if (version == devoluciones) yield return EcoPredicador(version, false);
            }
            yield return EsperarArenaLibre();
            AmenazasSimultaneas = 0; frasesPredicador++; AtaquesCompletados++; ultimoPatronPredicador = patron;
            pose = artePredicador.poses[0];
            if (frasesPredicador % 2 == 0)
            {
                AvisoPatron?.Invoke("<b>¿DÓNDE IBA?</b>\nBusca el versículo. ¡Aprovecha para disparar!");
                pose = artePredicador.poses[3];
                yield return new WaitForSeconds(.9f);
            }
            fraseEnCurso = false;
            yield return new WaitForSeconds(.45f);
        }
    }

    private IEnumerator ViajarPredicador()
    {
        estacionAnterior = estacionActual;
        estacionActual = (estacionActual + 1 + Random.Range(0, 2)) % 3;
        float[] estaciones = { -5.6f, -.5f, 5.22f };
        Vector3 desde = transform.position, hasta = new Vector3(estaciones[estacionActual], -.85f, desde.z);
        float duracion = Mathf.Clamp(Mathf.Abs(hasta.x - desde.x) / 7.5f, .75f, 1.45f);
        pose = artePredicador.poses[0]; AvisoPatron?.Invoke("<b>CAMBIA DE PARADA</b>\nEl padre frena antes de volver a predicar.");
        for (float t = 0; t < duracion; t += Time.deltaTime)
        { transform.position = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0, 1, t / duracion)); yield return null; }
        transform.position = hasta;
        cuerpo.flipX = cuerpoJugador.bounds.center.x > transform.position.x;
        bocaMicrofono.localPosition = new Vector3(cuerpo.flipX ? .94f : -.94f, 2.71f);
        yield return new WaitForSeconds(.22f);
    }

    private IEnumerator AmenPredicador()
    {
        pose = artePredicador.poses[1];
        int version = devoluciones;
        Vector2 origen = bocaMicrofono.position;
        Vector2 rumbo = ((Vector2)cuerpoJugador.bounds.center - origen).normalized;
        var guia = new GameObject("Aviso del amén fijado"); guia.transform.SetParent(efectos, false);
        for (int i = -1; i <= 1; i++)
        { Vector2 d = Rotar(rumbo, i * 20); DibujarFlechas(guia.transform, origen, d, AlcancePredicador(origen, d), i == 0, 1.05f); }
        AvisoPatron?.Invoke("<b>¡AMÉN!</b>\nAbanico fijado. El centro rosado permite parry.");
        yield return Cargar(origen, 1.05f);
        guia.SetActive(false); Destroy(guia);
        if (version != devoluciones) yield break;
        pose = artePredicador.poses[2];
        for (int i = -1; i <= 1; i++)
        {
            Vector2 d = Rotar(rumbo, i * 20);
            var n = Lanzar(i == 0 ? notaRosada : notaCeleste, origen, d, 10f, 1, AlcancePredicador(origen, d) / 10f);
            n.PermiteParry = i == 0; if (i == 0) PintarRosada(n);
        }
        visual.Disparo(origen, rumbo, new Color(.4f, .9f, 1), false);
        yield return new WaitForSeconds(.35f);
    }

    private float AlcancePredicador(Vector2 origen, Vector2 direccion)
    {
        float alcance = Alcance(origen, direccion);
        if (direccion.y < -.01f) alcance = Mathf.Min(alcance, (alturaMuelle + .05f - origen.y) / direccion.y);
        return Mathf.Max(.15f, alcance);
    }

    private IEnumerator EcoPredicador(int version, bool aPlataforma)
    {
        float[] estaciones = { -5.6f, -.5f, 4.1f };
        float x = estaciones[estacionAnterior];
        if (Mathf.Abs(x - cuerpoJugador.bounds.center.x) < 3.5f) x = cuerpoJugador.bounds.center.x < -2.5f ? 4.1f : -8.8f;
        float y = aPlataforma ? cuerpoJugador.bounds.center.y : alturaMuelle + .36f;
        Vector2 origen = new Vector2(x, y), rumbo = Vector2.right * (cuerpoJugador.bounds.center.x < x ? -1 : 1);
        float alcance = rumbo.x < 0 ? x - limitesMuelle.x + .5f : limitesMuelle.y - x + .5f;
        var guia = new GameObject("Aviso del eco fijado"); guia.transform.SetParent(efectos, false);
        DibujarFlechas(guia.transform, origen, rumbo, alcance, false, 1.05f);
        presentacionProcesion.PrepararEco(origen, rumbo);
        AvisoPatron?.Invoke(aPlataforma ? "<b>ECO A TU ALTURA</b>\nCambia de apoyo o baja al muelle." : "<b>EL ECO RESPONDE</b>\nLa nota baja se salta; mira el parlante.");
        for (float t = 0; t < 1.05f && version == devoluciones; t += Time.deltaTime) yield return null;
        guia.SetActive(false); Destroy(guia);
        if (version == devoluciones)
        {
            var n = Lanzar(notaNaranja, origen, rumbo, 12, 1, alcance / 12f); n.PermiteParry = false; AjustarNota(n, .22f);
            visual.Disparo(origen, rumbo, new Color(1, .65f, .2f), false);
            yield return new WaitForSeconds(.25f);
        }
        presentacionProcesion.OcultarEco();
    }

    private void AlParryPredicador()
    {
        pose = artePredicador.poses[3];
        AvisoPatron?.Invoke("<b>¡PERDIÓ EL VERSÍCULO!</b>\nSe quedó con el libro al revés. ¡Dispara!");
        if (presentacionProcesion != null) presentacionProcesion.OcultarEco();
    }

    private bool NotaPropia(Bullet n) => n != null && (n.transform.IsChildOf(efectos) ||
        presentacionProcesion != null && n.transform.IsChildOf(presentacionProcesion.Notas));

    private void CerrarProcesion()
    {
        if (vida.AplazarMuerte == AplazarPrimeraBarra) vida.AplazarMuerte = null;
        if (EnTransicion && jugador != null && jugador.VidaActual > 0) DevolverTrasCambio();
        if (presentacionProcesion != null)
        { presentacionProcesion.gameObject.SetActive(false); Destroy(presentacionProcesion.gameObject); }
        cambiandoApoyos = fraseEnCurso = false;
    }
}
