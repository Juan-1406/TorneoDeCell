using System.Collections;
using UnityEngine;

public sealed partial class PadrePasta
{
    private enum PatronProcesion { PredicaDoble, Cortina, EcosEscalera, AmenYEco, CoroDelMuelle, LlamadaYRespuesta, PuenteDeSonido, CanonInclinado }

    [Header("Nuevos compases del muelle")]
    [SerializeField, Range(2, 4)] private int notasRedoble = 3;
    [SerializeField, Range(.5f, 1f)] private float avisoRedoble = .62f;
    [SerializeField, Range(.65f, 1.35f)] private float avisoCoro = .84f;
    [SerializeField, Range(1.9f, 3f)] private float separacionCoro = 2.3f;
    [SerializeField, Range(8f, 13f)] private float velocidadCoro = 10f;
    [SerializeField, Range(.15f, .6f)] private float descansoProcesion = .23f;
    [SerializeField, Range(.8f, 1.5f)] private float avisoPuente = 1.05f;
    [SerializeField, Range(.85f, 1.5f)] private float avisoAcorde = 1f;
    [SerializeField, Range(.85f, 1.5f)] private float avisoCanon = 1f;
    [SerializeField, Range(8f, 13f)] private float velocidadCanon = 11f;
    private bool redoblePresentado, rebotePresentado, coroPresentado, respuestaPresentada, puentePresentado;
    private bool acordePresentado, canonPresentado;

    private float AvisoEnCadena(float aviso) => fraseEnCurso
        ? Mathf.Max(.64f, aviso * (factorAvisoProcesion - .045f * tramoEnCurso)) : aviso;

    private IEnumerator RedobleMicrofono()
    {
        redoblePresentado = true;
        int version = devoluciones;
        int cantidad = Mathf.Clamp(notasRedoble, 2, 4);
        for (int i = 0; i < cantidad && version == devoluciones; i++)
        {
            bool rosada = i == cantidad - 1;
            float aviso = rosada ? Mathf.Max(.75f, avisoRedoble) : avisoRedoble;
            yield return EsperarAntesDeAviso(aviso, version);
            if (version != devoluciones) yield break;

            Vector2 origen = bocaMicrofono.position;
            Vector2 rumbo = (Vector2)cuerpoJugador.bounds.center - origen;
            rumbo.x = Mathf.Min(rumbo.x, -.25f);
            rumbo.Normalize();
            float alcance = Mathf.Max(.15f, Alcance(origen, rumbo));
            var guia = CrearGuiaCompas("Aviso del redoble");
            DibujarFlechas(guia, origen, rumbo, alcance, rosada, aviso);
            AvisoPatron?.Invoke(rosada ? "<b>REDOBLE · ÚLTIMO TIEMPO</b>\nDevuelve la nota rosada." :
                $"<b>REDOBLE · {i + 1}/{cantidad}</b>\nSal de la trayectoria marcada.");
            pose = carga;
            yield return CargarCompas(origen, aviso, version);
            RetirarGuiaCompas(guia);
            if (version != devoluciones) yield break;

            pose = disparo;
            DispararCompas(origen, rumbo, alcance, velocidadFrontal, rosada);
            yield return new WaitForSeconds(.12f);
        }
    }

    private IEnumerator ReboteDeBorde()
    {
        rebotePresentado = true;
        bool desdeDerecha = cuerpoJugador.bounds.center.x < (limitesMuelle.x + limitesMuelle.y) * .5f;
        int version = devoluciones;
        yield return NotaCarril(alturaMuelle + .36f, .22f,
            "<b>IDA Y VUELTA · NOTA BAJA</b>\nSalta o sube a un parlante.", desdeDerecha);
        yield return EsperarAntesDeAviso(Advertencia(avisoBorde), version);
        if (version != devoluciones) yield break;
        yield return NotaCarril(AlturaNotaAlta(), FranjaEsquiva.RadioAlto(movimientoJugador),
            "<b>IDA Y VUELTA · NOTA ALTA</b>\nEl otro parlante responde. Agáchate o salta por encima.", !desdeDerecha);
    }

    private IEnumerator AcordePartido()
    {
        acordePresentado = true;
        int version = devoluciones;
        bool desdeDerecha = cuerpoJugador.bounds.center.x < (limitesMuelle.x + limitesMuelle.y) * .5f;
        Vector2 rumbo = desdeDerecha ? Vector2.left : Vector2.right;
        float borde = desdeDerecha ? limitesMuelle.y : limitesMuelle.x;
        float entrada = borde + rumbo.x * .85f;
        Vector2 grave = new Vector2(entrada, alturaMuelle + .32f);
        Vector2 aguda = new Vector2(entrada, alturaMuelle + movimientoJugador.AlturaVulnerableDePie + .8f);
        float alcance = limitesMuelle.y - limitesMuelle.x - .35f;
        float rapidez = Rapidez(velocidadBorde);

        Transform guia = CrearGuiaCompas("Aviso del acorde partido");
        DibujarFlechas(guia, grave, rumbo, alcance, false, avisoAcorde);
        DibujarFlechas(guia, aguda, rumbo, alcance, true, avisoAcorde);
        parlanteHorizontal.transform.position = new Vector2(borde + rumbo.x * .43f, alturaMuelle);
        parlanteHorizontal.flipX = desdeDerecha;
        visualParlantes?.PrepararHorizontal(grave, avisoAcorde);
        pose = avisoHorizontal;
        AvisoPatron?.Invoke("<b>ACORDE PARTIDO</b>\nSalta la nota baja. La de arriba admite parry.");
        yield return CargarCompas(grave, avisoAcorde, version);
        RetirarGuiaCompas(guia);
        if (version != devoluciones) yield break;

        pose = disparo;
        voces?.Reproducir(MomentoVozJefe.AtaquePotente);
        var notaGrave = Lanzar(notaNaranja, grave, rumbo, rapidez, danioBorde, alcance / rapidez);
        notaGrave.PermiteParry = false;
        AjustarNota(notaGrave, .17f);
        notaGrave.GetComponent<SpriteRenderer>().flipX = !desdeDerecha;
        visualParlantes?.DispararHorizontal(grave);
        visual.Disparo(grave, rumbo, new Color(1f, .7f, .25f), false);
        DispararCompas(aguda, rumbo, alcance, rapidez, true);
        yield return new WaitForSeconds(.18f);
    }

    private PatronProcesion ElegirFrasePredicador(bool elevado)
    {
        if (frasesPredicador < 3) return (PatronProcesion)frasesPredicador;
        if (!coroPresentado) return PatronProcesion.CoroDelMuelle;
        if (!respuestaPresentada) return PatronProcesion.LlamadaYRespuesta;
        if (!puentePresentado) return PatronProcesion.PuenteDeSonido;
        if (!canonPresentado) return PatronProcesion.CanonInclinado;

        float suma = 0f;
        var elegido = PatronProcesion.PredicaDoble;
        for (int i = 0; i <= (int)PatronProcesion.CanonInclinado; i++)
        {
            var candidato = (PatronProcesion)i;
            if (i == ultimoPatronPredicador) continue;
            float peso = candidato switch
            {
                PatronProcesion.PredicaDoble => elevado ? .8f : 1.25f,
                PatronProcesion.Cortina => frasesEnSector >= 3 && !elevado ? 1.8f : 1f,
                PatronProcesion.EcosEscalera => elevado ? 1.6f : 1f,
                PatronProcesion.CoroDelMuelle => frasesEnSector >= 3 ? 1.75f : .95f,
                PatronProcesion.LlamadaYRespuesta => tramoEnCurso == 2 ? 1.45f : 1f,
                PatronProcesion.PuenteDeSonido => elevado ? 1f : 1.55f,
                PatronProcesion.CanonInclinado => elevado ? 1.45f : 1.15f,
                _ => 1f
            };
            suma += peso;
            if (Random.value * suma < peso) elegido = candidato;
        }
        return elegido;
    }

    private IEnumerator CoroDelMuelle()
    {
        coroPresentado = true;
        int version = devoluciones;
        int salvas = tramoEnCurso == 2 ? 2 : 1;
        float aviso = AvisoEnCadena(avisoCoro);
        float centro = cuerpoJugador.bounds.center.x;
        float separacion = separacionCoro;
        float direccionSegunda = centro < (limitesMuelle.x + limitesMuelle.y) * .5f ? 1f : -1f;
        for (int salva = 0; salva < salvas && version == devoluciones; salva++)
        {
            yield return EsperarAntesDeAviso(aviso, version);
            if (version != devoluciones) yield break;
            float x = Mathf.Clamp(centro + direccionSegunda * salva * separacion * .55f,
                limitesMuelle.x + separacion + .65f, limitesMuelle.y - separacion - .65f);
            float altura = Mathf.Max(3.65f, cuerpoJugador.bounds.max.y + 1.5f);
            Vector2 medio = new Vector2(x, altura);
            var guia = CrearGuiaCompas("Columnas del coro");
            for (int i = -1; i <= 1; i++)
            {
                Vector2 salida = medio + Vector2.right * (i * separacion);
                DibujarFlechas(guia, salida, Vector2.down, altura - PisoProcesion(salida.x), i == 0, aviso);
            }
            AvisarDescargaPredicador(guia, 0, medio, Vector2.down, aviso, 3);
            AvisoPatron?.Invoke("<b>CORO DEL MUELLE</b>\nSal de las columnas o devuelve la nota central.");
            pose = artePredicador.gestos[1];
            yield return CargarCompas(medio, aviso, version);
            RetirarGuiaCompas(guia);
            if (version != devoluciones) yield break;

            pose = disparo;
            if (salva == 0) voces?.Reproducir(MomentoVozJefe.AtaquePotente);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 salida = medio + Vector2.right * (i * separacion);
                DispararCompas(salida, Vector2.down, altura - PisoProcesion(salida.x), velocidadCoro, i == 0);
            }
            yield return new WaitForSeconds(.12f);
        }
    }

    private IEnumerator LlamadaYRespuesta()
    {
        respuestaPresentada = true;
        int version = devoluciones;
        yield return DescargarEco(version, SueloEcosPredicador + .36f);
        const float aviso = .84f;
        if (!fraseEnCurso) yield return EsperarAntesDeAviso(aviso, version);
        if (version == devoluciones) yield return DescargaFijadaPredicador(false, aviso, false);
    }

    private IEnumerator CanonInclinado()
    {
        canonPresentado = true;
        int version = devoluciones;
        float izquierda = limitesMuelle.x + .8f;
        float derecha = limitesMuelle.y - .8f;
        float ancho = derecha - izquierda;
        float separacion = ancho * .28f;
        float desvio = ancho * .23f;
        float sentido = cuerpoJugador.bounds.center.x < (izquierda + derecha) * .5f ? -1f : 1f;
        float aviso = Mathf.Max(.76f, AvisoEnCadena(avisoCanon));
        for (int compas = 0; compas < 2; compas++, sentido = -sentido)
        {
            yield return EsperarAntesDeAviso(aviso, version);
            if (version != devoluciones) yield break;

            // Los dos carriles barren la misma mitad, con un hueco entre ellos.
            float centro = Mathf.Lerp(izquierda, derecha, sentido < 0f ? .32f : .68f);
            float altura = Mathf.Max(3.65f, cuerpoJugador.bounds.max.y + 1.3f);
            if (camara != null) altura = Mathf.Min(altura, camara.transform.position.y + camara.orthographicSize - .4f);
            float llegada = centro - separacion * .5f;
            Vector2 primeraSalida = new Vector2(llegada - sentido * desvio, altura);
            Vector2 segundaSalida = primeraSalida + Vector2.right * separacion;
            Vector2 primerRumbo = new Vector2(sentido * desvio, PisoProcesion(llegada) - altura).normalized;
            Vector2 segundoRumbo = new Vector2(sentido * desvio, PisoProcesion(llegada + separacion) - altura).normalized;
            float primerAlcance = AlcancePredicador(primeraSalida, primerRumbo);
            float segundoAlcance = AlcancePredicador(segundaSalida, segundoRumbo);
            bool rosaPrimera = compas == 1;

            Transform guia = CrearGuiaCompas("Aviso del canon inclinado");
            DibujarFlechas(guia, primeraSalida, primerRumbo, primerAlcance, rosaPrimera, aviso);
            DibujarFlechas(guia, segundaSalida, segundoRumbo, segundoAlcance, !rosaPrimera, aviso);
            AvisarDescargaPredicador(guia, 0, primeraSalida, primerRumbo, aviso, 2);
            AvisoPatron?.Invoke(compas == 0
                ? "<b>CANON INCLINADO</b>\nBusca el hueco o devuelve la rosada."
                : "<b>CANON INCLINADO · CONTRAGOLPE</b>\nLas notas caen hacia el otro lado.");
            pose = artePredicador.gestos[1];
            yield return CargarCompas(primeraSalida, aviso, version);
            RetirarGuiaCompas(guia);
            if (version != devoluciones) yield break;

            pose = disparo;
            if (compas == 0) voces?.Reproducir(MomentoVozJefe.AtaquePotente);
            DispararCompas(primeraSalida, primerRumbo, primerAlcance, velocidadCanon, rosaPrimera);
            DispararCompas(segundaSalida, segundoRumbo, segundoAlcance, velocidadCanon, !rosaPrimera);
            yield return new WaitForSeconds(.14f);
        }
    }

    private IEnumerator PuenteDeSonido()
    {
        puentePresentado = true;
        int version = devoluciones;
        float aviso = Mathf.Max(.94f, AvisoEnCadena(avisoPuente));
        yield return EsperarAntesDeAviso(aviso, version);
        if (version != devoluciones) yield break;

        Bounds mateo = cuerpoJugador.bounds;
        ParlanteFlotante refugio = ElegirRefugio(mateo);
        if (refugio == null)
        {
            yield return DescargarEco(version, SueloEcosPredicador + .36f);
            yield break;
        }

        Vector2 corredor = refugio.CorredorHorizontalProcesion;
        float margen = refugio.Superficie.extents.x + mateo.extents.x + .28f;
        float izquierda = limitesMuelle.x + .85f;
        float derecha = limitesMuelle.y - .85f;
        float bordeLibreIzquierdo = corredor.x - margen;
        float bordeLibreDerecho = corredor.y + margen;
        // Las columnas respetan el espacio que recorrerá el apoyo, no solo su posición actual.
        bool columnasDerecha = derecha - bordeLibreDerecho >= bordeLibreIzquierdo - izquierda;
        float inicioColumnas = columnasDerecha ? bordeLibreDerecho : izquierda;
        float finColumnas = columnasDerecha ? derecha : bordeLibreIzquierdo;
        float espacio = Mathf.Min(separacionCoro, (finColumnas - inicioColumnas) * .65f);
        float primera = Mathf.Clamp(mateo.center.x - espacio * .5f, inicioColumnas, finColumnas - espacio);
        float altura = Mathf.Max(3.65f, mateo.max.y + 1.5f);
        Vector2 celeste = new Vector2(primera, altura);
        Vector2 rosada = new Vector2(primera + espacio, altura);
        bool ondaDesdeDerecha = mateo.center.x < (limitesMuelle.x + limitesMuelle.y) * .5f;
        Vector2 origenOnda = new Vector2(ondaDesdeDerecha ? derecha : izquierda, SueloEcosPredicador + .25f);
        Vector2 rumboOnda = ondaDesdeDerecha ? Vector2.left : Vector2.right;
        float alcanceOnda = derecha - izquierda + 1.35f;
        const float rapidezOnda = 12.5f;
        const float radioOnda = .17f;
        float alcanceCeleste = altura - PisoProcesion(celeste.x);
        float alcanceRosada = altura - PisoProcesion(rosada.x);
        refugio.DestacarRefugio(aviso + alcanceOnda / rapidezOnda);
        var guia = CrearGuiaCompas("Aviso del puente de sonido");
        DibujarFlechas(guia, origenOnda, rumboOnda, alcanceOnda, false, aviso);
        DibujarFlechas(guia, celeste, Vector2.down, alcanceCeleste, false, aviso);
        DibujarFlechas(guia, rosada, Vector2.down, alcanceRosada, true, aviso);
        pose = artePredicador.gestos[2];
        presentacionProcesion.PrepararEco(origenOnda, rumboOnda, PisoProcesion(origenOnda.x));
        AvisarDescargaPredicador(guia, 2, origenOnda, rumboOnda, aviso, 3);
        AvisoPatron?.Invoke("<b>PUENTE DE SONIDO</b>\nUsa el parlante marcado o salta.");
        yield return CargarCompas(origenOnda, aviso, version);
        RetirarGuiaCompas(guia);
        if (version != devoluciones)
        {
            refugio.DestacarRefugio(0f);
            presentacionProcesion.OcultarEco();
            yield break;
        }

        pose = disparo;
        voces?.Reproducir(MomentoVozJefe.AtaquePotente);
        var onda = Lanzar(notaNaranja, origenOnda, rumboOnda, rapidezOnda, danioBorde, alcanceOnda / rapidezOnda);
        onda.PermiteParry = false;
        AjustarNota(onda, radioOnda);
        visual.Disparo(origenOnda, rumboOnda, new Color(1, .65f, .2f), false);
        DispararCompas(celeste, Vector2.down, alcanceCeleste, velocidadCoro, false);
        DispararCompas(rosada, Vector2.down, alcanceRosada, velocidadCoro, true);
        yield return new WaitForSeconds(.12f);
        presentacionProcesion.OcultarEco();
    }

    private ParlanteFlotante ElegirRefugio(Bounds mateo)
    {
        ParlanteFlotante mejor = null;
        float distancia = float.PositiveInfinity;
        foreach (var apoyo in plataformas)
        {
            if (!apoyo.PuedeRecibirAtaque || apoyo.Superficie.max.y - mateo.min.y > 3.15f) continue;
            if (apoyo == movimientoJugador.PlataformaActual) return apoyo;
            float d = Mathf.Abs(apoyo.Superficie.center.x - mateo.center.x) + Mathf.Max(0f, apoyo.Superficie.max.y - mateo.min.y);
            if (d >= distancia) continue;
            mejor = apoyo;
            distancia = d;
        }
        return mejor;
    }

    private IEnumerator EsperarAntesDeAviso(float duracionAviso, int version)
    {
        // El aviso siguiente puede empezar durante el viaje, con un margen entre impactos posibles.
        int capa = LayerMask.NameToLayer("EnemyBullet");
        while (version == devoluciones)
        {
            bool esperar = false;
            foreach (var nota in Bullet.Activas)
            {
                if (!NotaPropia(nota) || nota.gameObject.layer != capa || nota.SegundosRestantes <= duracionAviso - .14f) continue;
                esperar = true;
                break;
            }
            if (!esperar) yield break;
            yield return null;
        }
    }

    private IEnumerator CargarCompas(Vector2 punto, float aviso, int version)
    {
        for (float t = 0f; t < aviso && version == devoluciones; t += Time.deltaTime)
        {
            visual.Cargar(punto, t / aviso);
            yield return null;
        }
    }

    private Transform CrearGuiaCompas(string nombre)
    {
        var guia = new GameObject(nombre).transform;
        guia.SetParent(efectos, false);
        return guia;
    }

    private static void RetirarGuiaCompas(Transform guia)
    {
        guia.gameObject.SetActive(false);
        Destroy(guia.gameObject);
    }

    private void DispararCompas(Vector2 origen, Vector2 rumbo, float alcance, float rapidez, bool rosada)
    {
        Sprite dibujo = rosada && notaRosada != null ? notaRosada : notaCeleste;
        var nota = Lanzar(dibujo, origen, rumbo, rapidez, danioFrontal, alcance / rapidez);
        nota.PermiteParry = rosada;
        if (rosada) PintarRosada(nota);
        visual.Disparo(origen, rumbo, rosada ? RosadoParry : new Color(.35f, .85f, 1f), !ProcesionAlcanzada);
    }
}
