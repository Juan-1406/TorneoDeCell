using System.Collections;
using UnityEngine;

public sealed partial class ParlanteFlotante
{
    [SerializeField, Range(1f, 1.45f)] private float amplitudHorizontalProcesion = 1.2f;
    [SerializeField, Range(.7f, 1.4f)] private float ritmoProcesion = 1.05f;
    private bool modoProcesion, avisoRetirada, ausente, reingresando;
    private int indiceRuta;
    private float relojRuta, mezclaRuta, alfaRuta = 1f;
    private Vector2 entradaRuta;
    private SpriteRenderer balizaRuta;
    internal bool AvisandoRetirada => avisoRetirada;
    internal bool AusenteProcesion => ausente;
    internal bool EntrandoProcesion => reingresando;
    internal bool EnRutaProcesion => modoProcesion;
    internal bool PuedeRecibirAtaque => Disponible && !avisoRetirada && !reingresando;
    internal Vector2 CorredorHorizontalProcesion
    {
        get
        {
            float centro = indiceRuta == 0 ? -6.8f : indiceRuta == 1 ? -1.9f : 4.2f;
            float amplitud = amplitudHorizontalProcesion * (indiceRuta == 0 ? .9f : indiceRuta == 1 ? .8f : 1.4f);
            float actual = Superficie.center.x;
            return new Vector2(Mathf.Min(actual, centro - amplitud), Mathf.Max(actual, centro + amplitud));
        }
    }

    internal void ActivarProcesion(int indice)
    {
        modoProcesion = true; indiceRuta = indice; combateActivo = true;
        if (!lista)
        {
            StopAllCoroutines(); cuerpo.position = destino; cuerpo.simulated = true;
            superficie.enabled = imagen.enabled = lista = true; imagen.sprite = encendido;
            var mateo = GameObject.FindGameObjectWithTag("Player");
            if (mateo != null) { jugador = mateo.GetComponent<PlayerMovement>(); cuerpoJugador = mateo.GetComponent<Collider2D>(); }
            ActualizarPasoDesdeAbajo();
        }
        entradaRuta = cuerpo.position; mezclaRuta = relojRuta = 0;
        fijadaHasta = 0; segundosOcupada = 0;
        MostrarSobrecarga(false);
        CrearSombra();
        if (balizaRuta == null)
        {
            balizaRuta = new GameObject("Baliza de retirada y reentrada").AddComponent<SpriteRenderer>();
            balizaRuta.transform.SetParent(transform, false);
            balizaRuta.sprite = FeedbackCombate.Aro; balizaRuta.sharedMaterial = imagen.sharedMaterial;
            balizaRuta.sortingOrder = imagen.sortingOrder + 2;
            balizaRuta.transform.localScale = new Vector3(2.15f, .22f, 1);
            balizaRuta.transform.localPosition = new Vector3(0, .12f);
        }
        balizaRuta.enabled = false;
    }

    private Vector2 PuntoRuta()
    {
        float t = relojRuta * ritmoProcesion;
        float recorrido = amplitudHorizontalProcesion;
        // La altura máxima mantiene a Mateo por debajo de la góndola aunque viaje de pie.
        if (indiceRuta == 0) return new Vector2(-6.8f + recorrido * .9f * Mathf.Sin(t * .9f),
            -2.65f + .55f * Mathf.Sin(t * 1.1f));
        if (indiceRuta == 1) return new Vector2(-1.9f + recorrido * .8f * Mathf.Sin(t * 1.05f + .5f),
            -2.35f + .55f * Mathf.Cos(t * .78f));
        return new Vector2(4.2f + recorrido * 1.4f * Mathf.Cos(t * .85f),
            -2.4f + .65f * Mathf.Sin(t * 1.2f + 1f));
    }

    private void ActualizarRutaProcesion()
    {
        if (!combateActivo || MovimientoFijado || SesionJuego.EnPausa || ausente || reingresando)
        { cuerpo.linearVelocity = Vector2.zero; return; }
        relojRuta += Time.fixedDeltaTime;
        mezclaRuta = Mathf.Min(1f, mezclaRuta + Time.fixedDeltaTime / 1.25f);
        Vector2 siguiente = Vector2.Lerp(entradaRuta, PuntoRuta(), Mathf.SmoothStep(0, 1, mezclaRuta));
        MoverApoyo(siguiente);
    }

    internal IEnumerator RetirarseProcesion(System.Action<bool> duranteSalida)
    {
        if (!modoProcesion || !Disponible || MovimientoFijado) yield break;
        avisoRetirada = true; duranteSalida?.Invoke(true);
        for (float t = 0; t < 1.35f; t += Time.deltaTime) yield return null;
        // Un refugio comprometido por un ataque no se retira a mitad del aviso.
        if (MovimientoFijado || !combateActivo)
        { avisoRetirada = false; duranteSalida?.Invoke(false); yield break; }
        avisoRetirada = false; ausente = true;
        superficie.enabled = false; Velocidad = Vector2.zero;
        for (float t = 0; t < .28f; t += Time.deltaTime)
        { alfaRuta = 1f - Mathf.Clamp01(t / .28f); yield return null; }
        alfaRuta = 0; imagen.enabled = false;
        // La caída hasta el muelle tiene un intervalo libre de descargas nuevas.
        yield return new WaitForSeconds(.85f);
        duranteSalida?.Invoke(false);
        yield return new WaitForSeconds(1.25f);
        reingresando = true;
        Vector2 llegada = PuntoRuta();
        Vector2 desde = indiceRuta == 0 ? new Vector2(-12.5f, llegada.y - .5f) :
            indiceRuta == 1 ? new Vector2(llegada.x, -6.7f) : new Vector2(12.5f, llegada.y + .8f);
        cuerpo.position = desde;
        imagen.enabled = true; alfaRuta = .42f;
        for (float t = 0; t < 1.1f;)
        {
            yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime;
            cuerpo.MovePosition(Vector2.Lerp(desde, llegada, Mathf.SmoothStep(0, 1, t / 1.1f)));
        }
        cuerpo.position = llegada;
        // No solidifica dentro del cuerpo o la cabeza del jugador.
        Bounds zona = new Bounds((Vector2)cuerpo.position + Vector2.Scale(superficie.offset, transform.lossyScale),
            Vector2.Scale(superficie.size, transform.lossyScale));
        while (combateActivo && cuerpoJugador != null && cuerpoJugador.bounds.Intersects(zona) &&
            cuerpoJugador.bounds.min.y < zona.max.y - .04f) yield return new WaitForFixedUpdate();
        if (!combateActivo) yield break;
        superficie.enabled = true;
        ausente = reingresando = false; alfaRuta = 1f;
        ActualizarPasoDesdeAbajo();
    }

    private void VisualRutaProcesion()
    {
        MostrarVentanasProcesion();
        imagen.color = new Color(1, 1, 1, alfaRuta);
        MostrarEstadoApoyo();
        if (reingresando) imagen.color = new Color(.5f, .9f, 1, alfaRuta);
        if (sombra != null) sombra.enabled = !ausente;
        if (balizaRuta == null) return;
        if (!combateActivo) { balizaRuta.enabled = false; return; }
        balizaRuta.enabled = avisoRetirada || reingresando;
        balizaRuta.color = avisoRetirada ? new Color(1f, .57f, .14f, .55f + .3f * Mathf.Sin(Time.time * 15f)) :
            new Color(.4f, .95f, 1f, .65f);
        if (avisoRetirada) imagen.color = Color.Lerp(Color.white, new Color(1f, .7f, .3f), .25f + .15f * Mathf.Sin(Time.time * 15f));
    }
}
