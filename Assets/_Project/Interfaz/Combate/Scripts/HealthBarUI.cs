using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private Health objetivo;
    [SerializeField] private Slider slider;

    private TMP_Text cantidad;
    private TMP_Text estado;
    private RectTransform rastro;
    private Image destello;
    private Image relleno;
    private Image ilustracion;
    private SegundaFaseRenato faseRenato;
    private PadrePasta fasePadre;
    private TMP_Text identidad;
    private bool esJugador;
    private bool esSegundoJugador;
    private float proporcion;
    private float inicioRastro;
    private Coroutine impacto;
    private Coroutine recargaFase;
    private int ultimaMaxima;
    private bool compactaCooperativa;
    private RectTransform medallon, salud, medidor;
    private TMP_Text reservaPropia;

    internal Sprite RetratoActual => ilustracion != null ? ilustracion.sprite : null;

    internal void ConfigurarJugador2(Health nuevoObjetivo, Transform padre, Sprite retrato, TMP_FontAsset fuente)
    {
        if (objetivo != null)
        {
            objetivo.OnVidaCambiada -= Actualizar;
            objetivo.OnDanioRecibido -= MostrarImpacto;
        }
        objetivo = nuevoObjetivo;
        esSegundoJugador = true;
        Componer(padre, IdentidadJugadores.Cooperativo, retrato, fuente, null);
        if (ilustracion != null)
        {
            ilustracion.color = Color.white;
            var aspecto = AspectoCooperativo.Cargar();
            if (aspecto != null) ilustracion.material = aspecto.rojo;
        }
        if (objetivo != null)
        {
            objetivo.OnVidaCambiada -= Actualizar;
            objetivo.OnVidaCambiada += Actualizar;
            objetivo.OnDanioRecibido -= MostrarImpacto;
            objetivo.OnDanioRecibido += MostrarImpacto;
            Actualizar(objetivo.VidaActual, objetivo.VidaMaxima);
        }
    }

    internal void Componer(Transform padre, string nombre, Sprite retrato, TMP_FontAsset fuente, TMP_Text vidas)
    {
        esJugador = vidas != null || esSegundoJugador;
        var rect = (RectTransform)transform;
        rect.SetParent(padre, false);
        // El director de oleadas sigue mostrando u ocultando el mismo objeto de barra.
        foreach (Transform hijo in rect) hijo.gameObject.SetActive(false);
        slider.transition = Selectable.Transition.None;
        slider.interactable = false;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        Color acento = esSegundoJugador ? ConfiguracionCooperativo.ColorMateo2 :
            esJugador ? ConfiguracionCooperativo.ColorMateo : EstiloTorneo.Coral;
        var placa = PlacaCombate.Crear(rect, "Placa de vida", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2.5f, 16);
        var foto = EstiloTorneo.Imagen(placa.transform, "Medallón", esJugador
            ? esSegundoJugador ? new Color32(89, 28, 40, 255) : new Color32(23, 52, 96, 255)
            : new Color32(104, 53, 51, 255), 0, 0, 1, 1);
        medallon = foto.rectTransform;
        EstiloTorneo.Anclar(foto.rectTransform, new Vector2(esJugador ? 0 : 1, .5f),
            new Vector2(esJugador ? 13 : -13, 0), new Vector2(esJugador ? 80 : 94, 94));
        ilustracion = EstiloTorneo.Retrato(foto.rectTransform, retrato, 1.38f);
        if (!esJugador) { objetivo.TryGetComponent(out faseRenato); objetivo.TryGetComponent(out fasePadre); }
        destello = EstiloTorneo.Imagen(foto.transform, "Impacto", Color.clear, 0, 0, 1, 1);
        EstiloTorneo.Imagen(foto.transform, "Pie del retrato", acento, 0, 0, 1, .045f);

        var cuerpo = EstiloTorneo.Caja(placa.transform, "Salud");
        salud = cuerpo;
        cuerpo.offsetMin = new Vector2(esJugador ? 108 : 18, 3);
        cuerpo.offsetMax = new Vector2(esJugador ? -18 : -122, -3);
        identidad = EstiloTorneo.Texto(cuerpo, nombre.ToUpperInvariant(), fuente, esJugador ? 36 : 39,
            0, .53f, .625f, .43f, EstiloTorneo.Papel);
        identidad.fontStyle |= FontStyles.Italic;
        identidad.alignment = TextAlignmentOptions.MidlineLeft;
        identidad.enableAutoSizing = true; identidad.fontSizeMin = 24;
        cantidad = EstiloTorneo.Texto(cuerpo, "", fuente, 29, .665f, .53f, .335f, .41f, EstiloTorneo.Papel);
        cantidad.name = "Vida numérica";
        cantidad.alignment = TextAlignmentOptions.MidlineRight;

        var pista = EstiloTorneo.Imagen(cuerpo, "Medidor", new Color32(55, 65, 83, 255), 0, .34f, 1, .17f);
        medidor = pista.rectTransform;
        rastro = EstiloTorneo.Imagen(pista.transform, "Daño reciente", EstiloTorneo.Papel, 0, 0, 1, 1).rectTransform;
        relleno = EstiloTorneo.Imagen(pista.transform, "Vida actual", acento, 0, 0, 1, 1);
        slider.fillRect = relleno.rectTransform;
        int tramos = esJugador ? 3 : 5;
        for (int i = 1; i < tramos; i++)
        {
            var division = EstiloTorneo.Imagen(pista.transform, "División", EstiloTorneo.Tinta,
                (float)i / tramos, 0, 0, 1);
            division.rectTransform.sizeDelta = new Vector2(esJugador ? 4 : 2, 0);
        }

        estado = EstiloTorneo.Texto(cuerpo, esJugador ? "JUGADOR" : "JEFE", fuente, 26,
            0, .015f, .43f, .30f, acento);
        estado.name = "Estado";
        estado.alignment = TextAlignmentOptions.MidlineLeft;
        if (esJugador && vidas != null)
        {
            vidas.rectTransform.SetParent(cuerpo, false);
            EstiloTorneo.Ubicar(vidas.rectTransform, .46f, .015f, .54f, .30f);
            vidas.color = EstiloTorneo.Papel;
            vidas.fontStyle = FontStyles.Bold;
            vidas.alignment = TextAlignmentOptions.MidlineRight;
            vidas.enableAutoSizing = true;
            vidas.fontSizeMin = 22f;
            vidas.fontSizeMax = 26f;
            vidas.textWrappingMode = TextWrappingModes.NoWrap;
            vidas.raycastTarget = false;
        }
        Actualizar(objetivo.VidaActual, objetivo.VidaMaxima);
    }

    internal void CompactarParaCooperativo(TMP_Text contador)
    {
        compactaCooperativa = true;
        EstiloTorneo.Anclar(medallon, new Vector2(0, .5f), new Vector2(7, 0), new Vector2(58, 76));
        salud.offsetMin = new Vector2(78, 0); salud.offsetMax = new Vector2(-12, 0);
        EstiloTorneo.Ubicar(identidad.rectTransform, 0, .60f, .44f, .34f);
        identidad.fontSize = 30; identidad.fontSizeMax = 30; identidad.fontSizeMin = 26;
        EstiloTorneo.Ubicar(cantidad.rectTransform, .83f, .60f, .17f, .34f);
        cantidad.fontSize = 28;
        EstiloTorneo.Ubicar(estado.rectTransform, .44f, .60f, .37f, .34f);
        estado.fontSize = 26; estado.alignment = TextAlignmentOptions.MidlineRight;
        EstiloTorneo.Ubicar(medidor, 0, .41f, 1, .14f);
        var etiqueta = EstiloTorneo.Texto(salud, "VIDAS EXTRA", identidad.font, 26, 0, 0, .72f, .35f, EstiloTorneo.Papel);
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;
        reservaPropia = contador;
        contador.rectTransform.SetParent(salud, false);
        EstiloTorneo.Ubicar(contador.rectTransform, .72f, 0, .28f, .35f);
        contador.enableAutoSizing = false; contador.fontSize = 26; contador.alignment = TextAlignmentOptions.MidlineRight;
        Actualizar(objetivo.VidaActual, objetivo.VidaMaxima);
    }

    internal void MostrarVidasPropias(int cantidad)
    {
        if (reservaPropia == null) return;
        reservaPropia.text = "×" + Mathf.Max(0, cantidad);
        reservaPropia.color = cantidad > 0 ? EstiloTorneo.Oro : EstiloTorneo.Coral;
    }

    private void OnEnable()
    {
        objetivo.OnVidaCambiada += Actualizar;
        objetivo.OnDanioRecibido += MostrarImpacto;
        Actualizar(objetivo.VidaActual, objetivo.VidaMaxima);
    }

    private void OnDisable()
    {
        if (objetivo != null)
        {
            objetivo.OnVidaCambiada -= Actualizar;
            objetivo.OnDanioRecibido -= MostrarImpacto;
        }
        DetenerImpacto();
        if (recargaFase != null) StopCoroutine(recargaFase);
        recargaFase = null;
    }

    private void Actualizar(int actual, int maxima)
    {
        float anterior = proporcion;
        bool transformado = faseRenato != null && faseRenato.CombateTransformado || fasePadre != null && fasePadre.ProcesionAlcanzada;
        bool nuevaBarra = transformado && ultimaMaxima > 0 && ultimaMaxima != maxima && actual == maxima;
        ultimaMaxima = maxima;
        proporcion = maxima > 0 ? Mathf.Clamp01((float)actual / maxima) : 0f;
        slider.normalizedValue = proporcion;
        if (rastro == null) return;

        inicioRastro = Mathf.Max(anterior, rastro.anchorMax.x);
        DetenerImpacto();
        rastro.anchorMax = new Vector2(proporcion, 1);
        cantidad.SetText("{0}/{1}", actual, maxima);
        if (esJugador)
        {
            bool critica = actual > 0 && actual <= Mathf.Max(1, maxima / 3);
            estado.text = compactaCooperativa && actual <= 0 ? "CAÍDO" :
                critica ? "¡CRÍTICA!" : compactaCooperativa ? "" : esSegundoJugador ? "JUGADOR 2" : "JUGADOR";
            Color acento = esSegundoJugador ? ConfiguracionCooperativo.ColorMateo2 : ConfiguracionCooperativo.ColorMateo;
            estado.color = relleno.color = critica ? EstiloTorneo.Oro : acento;
        }
        else if (fasePadre != null && fasePadre.ProcesionAlcanzada && !fasePadre.EnTransicion)
        {
            identidad.text = "PADRE PREDICADOR";
            EstiloTorneo.MostrarPrimerPlano(ilustracion, fasePadre.RetratoPredicador);
            estado.text = "FASE 2"; estado.color = relleno.color = EstiloTorneo.Oro;
            if (nuevaBarra)
            {
                if (recargaFase != null) StopCoroutine(recargaFase);
                recargaFase = StartCoroutine(RellenarSegundaBarra());
            }
        }
        else if (faseRenato != null)
        {
            EstiloTorneo.MostrarPrimerPlano(ilustracion, faseRenato.RetratoEnSegundaFase);
            if (faseRenato.CombateTransformado)
            {
                estado.text = "FASE 2"; estado.color = EstiloTorneo.Oro; relleno.color = EstiloTorneo.Oro;
                if (nuevaBarra)
                {
                    if (recargaFase != null) StopCoroutine(recargaFase);
                    recargaFase = StartCoroutine(RellenarSegundaBarra());
                }
            }
        }
    }

    private IEnumerator RellenarSegundaBarra()
    {
        for (float t = 0; t < .45f; t += Time.deltaTime)
        {
            slider.normalizedValue = Mathf.SmoothStep(0, proporcion, t / .45f);
            yield return null;
        }
        slider.normalizedValue = proporcion; recargaFase = null;
    }

    private void MostrarImpacto()
    {
        if (rastro != null) impacto = StartCoroutine(AnimarImpacto());
    }

    private IEnumerator AnimarImpacto()
    {
        const float duracion = .48f;
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            float avance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, duracion, t));
            rastro.anchorMax = new Vector2(Mathf.Lerp(inicioRastro, proporcion, avance), 1f);
            var luz = EstiloTorneo.Papel;
            luz.a = .55f * (1 - Mathf.Clamp01(t / .18f));
            destello.color = luz;
            yield return null;
        }
        rastro.anchorMax = new Vector2(proporcion, 1);
        destello.color = Color.clear;
        impacto = null;
    }

    private void DetenerImpacto()
    {
        if (impacto != null) StopCoroutine(impacto);
        impacto = null;
        if (destello != null) destello.color = Color.clear;
    }
}
