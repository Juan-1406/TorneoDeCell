using System.Collections;
using UnityEngine;

public sealed partial class PadrePasta
{
    private VisualPredicadorEspectaculo espectaculo;
    private int tramoAnunciado;
    private int tramoEnCurso;
    private int sectorPermanencia, frasesEnSector;
    private void RegistrarPermanenciaPredicador()
    {
        int sector = cuerpoJugador.bounds.center.x < -4 ? -1 : cuerpoJugador.bounds.center.x > 4 ? 1 : 0;
        frasesEnSector = sector == sectorPermanencia ? frasesEnSector + 1 : 1;
        sectorPermanencia = sector;
    }
    internal int TramoPredicador => vida.VidaActual > vidaPredicador * .66f ? 0 : vida.VidaActual > vidaPredicador * .33f ? 1 : 2;
    internal ParlanteFlotante ApoyoOportunidad { get; private set; }
    internal bool RecuperandoPredicador { get; private set; }

    private void PrepararEspectaculo()
    {
        if (espectaculo != null) return;
        espectaculo = new GameObject("Gestos y compás del predicador").AddComponent<VisualPredicadorEspectaculo>();
        espectaculo.transform.SetParent(presentacionProcesion.transform, false);
        espectaculo.Configurar(this, visual, artePredicador, materialLineas);
        if (visualParlantes != null)
        {
            visualParlantes.RetirarSuspendido(); visualParlantes.AdaptarSueloProcesion(PisoProcesion);
            visualParlantes.OcultarParlanteDerecho();
        }
    }

    private IEnumerator AnunciarProgresion()
    {
        if (TramoPredicador <= tramoAnunciado) yield break;
        tramoAnunciado = TramoPredicador;
        pose = artePredicador.gestos[1];
        AvisoPatron?.Invoke(tramoAnunciado == 1 ? "<b>¡SUBE EL SERMÓN!</b>\nLa abertura y los ecos cambian." : "<b>¡ÚLTIMO VERSÍCULO!</b>\nPrepárate para dos voces.");
        espectaculo.Avisar(1, bocaMicrofono.position, Vector2.down, 1f);
        yield return new WaitForSeconds(1f);
        tramoEnCurso = tramoAnunciado;
    }

    private IEnumerator RecuperacionConApoyo()
    {
        ApoyoOportunidad = null;
        float distancia = float.PositiveInfinity;
        foreach (var apoyo in plataformas)
        {
            if (!apoyo.PuedeRecibirAtaque || apoyo.AvisandoRetirada) continue;
            float altura = apoyo.Superficie.max.y - cuerpoJugador.bounds.min.y;
            if (altura > 3.4f) continue;
            float d = Mathf.Abs(apoyo.transform.position.x - jugador.transform.position.x) + Mathf.Max(0, altura) * 1.4f;
            if (d < distancia) { distancia = d; ApoyoOportunidad = apoyo; }
        }
        Vector3 desde = transform.position;
        float x = desde.x;
        if (ApoyoOportunidad != null)
        {
            // Desde la altura del apoyo, el jefe ofrece un ángulo cercano a los 45 grados del disparo.
            float separacion = Mathf.Clamp(GetComponent<Collider2D>().bounds.center.y - (ApoyoOportunidad.Superficie.max.y + 1f), 2.7f, 4.1f);
            float izquierda = ApoyoOportunidad.transform.position.x - separacion;
            float derecha = ApoyoOportunidad.transform.position.x + separacion;
            x = derecha <= ParadaDerechaPredicador ? derecha : izquierda;
            x = Mathf.Clamp(x, -5.6f, ParadaDerechaPredicador);
        }
        float traslado = Mathf.Clamp(Mathf.Abs(x - desde.x) / 8f, .35f, 1.45f);
        const float ventana = 1.65f;
        float preparacion = ApoyoOportunidad == null ? traslado : Mathf.Max(traslado,
            Mathf.Clamp(Mathf.Abs(ApoyoOportunidad.transform.position.x - cuerpoJugador.bounds.center.x) / 6f +
            Mathf.Max(0, ApoyoOportunidad.Superficie.max.y - cuerpoJugador.bounds.min.y) * .32f + .8f, 1.1f, 3.1f));
        if (ApoyoOportunidad != null)
        { ApoyoOportunidad.Fijar(preparacion + ventana + .25f); ApoyoOportunidad.DestacarOportunidad(preparacion + ventana); }
        AvisoPatron?.Invoke("<b>¡AL APOYO DORADO!</b>\nLlega al parlante. Después, ¡dispara!");
        pose = artePredicador.poses[0];
        for (float t = 0; t < traslado; t += Time.deltaTime)
        { transform.position = Vector3.Lerp(desde, new Vector3(x, AlturaPredicador, desde.z), Mathf.SmoothStep(0, 1, t / traslado)); yield return null; }
        transform.position = new Vector3(x, AlturaPredicador, desde.z);
        // El viaje no consume la recompensa: cuenta al aterrizar, con un límite para no detener el combate.
        for (float t = traslado; t < preparacion && ApoyoOportunidad != null &&
            movimientoJugador.PlataformaActual != ApoyoOportunidad; t += Time.deltaTime) yield return null;
        RecuperandoPredicador = true; pose = artePredicador.gestos[3];
        if (ApoyoOportunidad != null)
        { ApoyoOportunidad.Fijar(ventana + .15f); ApoyoOportunidad.DestacarOportunidad(ventana); }
        escudo.Reiniciar(); expuestoHasta = Mathf.Max(expuestoHasta, Time.time + ventana);
        espectaculo.Exponer(ventana, false);
        AvisoPatron?.Invoke("<b>¿DÓNDE IBA?</b>\nLibro al revés. ¡Dispara!");
        yield return new WaitForSeconds(ventana);
        RecuperandoPredicador = false; ApoyoOportunidad = null;
    }

    private void AvisarDescargaPredicador(Transform guia, int tipo, Vector2 origen, Vector2 rumbo, float aviso, int compases = 0)
    {
        espectaculo.Avisar(tipo, origen, rumbo, aviso, compases);
        foreach (var linea in guia.GetComponentsInChildren<AvisoDisparoPadrePasta>()) linea.ContrastePredicador();
    }

    private float PisoProcesion(float x)
    {
        if (perfilAccesoTarima == null) return alturaMuelle;
        Vector2 inicio = perfilAccesoTarima[0], llegada = perfilAccesoTarima[1];
        if (x >= llegada.x) return llegada.y;
        return x > inicio.x ? Mathf.Lerp(inicio.y, llegada.y, (x - inicio.x) / (llegada.x - inicio.x)) : alturaMuelle;
    }
}
