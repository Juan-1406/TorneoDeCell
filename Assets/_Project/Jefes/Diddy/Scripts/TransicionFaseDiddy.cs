using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Obturador de escena: el escenario solo cambia cuando ambas hojas lo cubren por completo.
internal sealed class TransicionFaseDiddy : MonoBehaviour
{
    private Canvas lienzo;
    private RectTransform superior, inferior, tarjeta;
    private CanvasGroup cartel, bandas;
    private Image ambiente;
    private TMP_Text rotulo;
    private string destino;
    internal string Etapa { get; private set; }

    internal static TransicionFaseDiddy Crear(int fase, Sprite arena, Sprite personaje, TMP_FontAsset fuente, string salud)
    {
        var objeto = new GameObject("Transición de fase de Diddy", typeof(RectTransform), typeof(Canvas));
        var vista = objeto.AddComponent<TransicionFaseDiddy>();
        vista.lienzo = objeto.GetComponent<Canvas>();
        vista.lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
        vista.lienzo.sortingOrder = 180;
        vista.Construir(fase, arena, personaje, fuente, salud);
        return vista;
    }

    private void Construir(int fase, Sprite arena, Sprite personaje, TMP_FontAsset fuente, string salud)
    {
        var raiz = (RectTransform)transform;
        Color acento = fase == 2 ? EstiloTorneo.Oro : EstiloTorneo.Foco;
        destino = fase == 2 ? "CENTRO DE APUESTAS" : "LA ÚLTIMA APUESTA";
        ambiente = EstiloTorneo.Imagen(raiz, "Atmósfera", new Color(0, 0, 0, 0), 0, 0, 1, 1);
        var marco = EstiloTorneo.Caja(raiz, "Bandas cinematográficas");
        bandas = marco.gameObject.AddComponent<CanvasGroup>();
        EstiloTorneo.Imagen(marco, "Banda superior", EstiloTorneo.Tinta, 0, .91f, 1, .09f);
        EstiloTorneo.Imagen(marco, "Banda inferior", EstiloTorneo.Tinta, 0, 0, 1, .09f);
        var zonaBandas = AreaSeguraCombate.Crear(marco, "Rótulo seguro").Contenido;
        rotulo = EstiloTorneo.Texto(zonaBandas, "FASE " + (fase - 1) + " SUPERADA", fuente, 32,
            .05f, .018f, .9f, .065f, acento);

        superior = EstiloTorneo.Imagen(raiz, "Hoja superior del obturador", EstiloTorneo.Tinta, 0, 1, 1, .5f).rectTransform;
        inferior = EstiloTorneo.Imagen(raiz, "Hoja inferior del obturador", EstiloTorneo.Tinta, 0, -.5f, 1, .5f).rectTransform;
        EstiloTorneo.Imagen(superior, "Borde de luz", acento, 0, 0, 1, .004f);
        EstiloTorneo.Imagen(inferior, "Borde de luz", acento, 0, .996f, 1, .004f);

        var area = AreaSeguraCombate.Crear(raiz, "Presentación segura");
        tarjeta = EstiloTorneo.Caja(area.Contenido, "Tarjeta de la siguiente fase");
        EstiloTorneo.Anclar(tarjeta, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 470));
        cartel = tarjeta.gameObject.AddComponent<CanvasGroup>(); cartel.alpha = 0;
        var placa = PlacaCombate.Crear(tarjeta, "Marco del capítulo", EstiloTorneo.Azul, acento, 3, 22, true);
        EstiloTorneo.Ubicar(placa.rectTransform, 0, .17f, 1, .83f);
        var arte = EstiloTorneo.Caja(placa.transform, "Vista de la próxima arena");
        EstiloTorneo.Ubicar(arte, .56f, .015f, .43f, .97f);
        arte.gameObject.AddComponent<RectMask2D>();
        var fondo = EstiloTorneo.Imagen(arte, "Arena", new Color(.55f, .62f, .74f, 1), 0, 0, 1, 1);
        fondo.sprite = arena;
        var ajuste = fondo.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectRatio = arena.rect.width / arena.rect.height;
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        EstiloTorneo.Imagen(arte, "Sombra del retrato", new Color(.025f, .04f, .08f, .30f), 0, 0, 1, 1);
        var retrato = EstiloTorneo.Imagen(arte, "Diddy en la siguiente fase", Color.white, .04f, -.06f, .92f, 1.05f);
        retrato.sprite = personaje; retrato.preserveAspect = true;
        if (fase == 2)
        {
            EstiloTorneo.Ubicar(retrato.rectTransform, -.24f, -.23f, 1.48f, 1.65f);
            retrato.rectTransform.localScale = new Vector3(-1, 1, 1);
        }
        EstiloTorneo.Imagen(placa.transform, "Separador", acento, .545f, .06f, .003f, .88f);
        var contenido = EstiloTorneo.Caja(placa.transform, "Título del capítulo");
        EstiloTorneo.Ubicar(contenido, .045f, .075f, .455f, .85f);
        var etiqueta = EstiloTorneo.Texto(contenido, "FASE " + (fase - 1) + " SUPERADA", fuente, 26, 0, .81f, 1, .15f, acento);
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;
        var titulo = EstiloTorneo.Texto(contenido, fase == 2 ? "CENTRO DE\nAPUESTAS" : "LA ÚLTIMA\nAPUESTA", fuente, 64,
            0, .31f, 1, .47f, EstiloTorneo.Papel);
        titulo.alignment = TextAlignmentOptions.MidlineLeft;
        var detalle = EstiloTorneo.Texto(contenido, fase == 2 ? "Las cámaras siguen encendidas." : "Diddy activa su última arma.",
            fuente, 26, 0, .15f, 1, .14f, EstiloTorneo.Foco);
        detalle.alignment = TextAlignmentOptions.MidlineLeft;
        var numero = EstiloTorneo.Texto(contenido, "SIGUIENTE · FASE 0" + fase, fuente, 26, 0, -.015f, 1, .13f, acento);
        numero.alignment = TextAlignmentOptions.MidlineLeft;
        string[] fases = { "01 · PATIO", "02 · APUESTAS", "03 · AZOTEA" };
        for (int i = 0; i < 3; i++)
        {
            Color tinta = i + 1 == fase ? acento : i + 1 < fase ? EstiloTorneo.Energia : EstiloTorneo.Acero;
            EstiloTorneo.Imagen(tarjeta, "Progreso de fase " + (i + 1), tinta, i / 3f + .005f, .135f, .323f, .008f);
            EstiloTorneo.Texto(tarjeta, fases[i], fuente, 26, i / 3f, .062f, 1f / 3, .06f, tinta);
        }
        EstiloTorneo.Texto(tarjeta, salud, fuente, 26, 0, -.035f, 1, .07f, EstiloTorneo.Papel);
        Cobertura(0); Etapa = "Cierre";
    }

    private void Cobertura(float valor)
    {
        EstiloTorneo.Ubicar(superior, 0, 1 - valor * .5f, 1, .5f);
        EstiloTorneo.Ubicar(inferior, 0, -.5f + valor * .5f, 1, .5f);
    }

    internal IEnumerator Cerrar()
    {
        yield return Animar(.7f, p =>
        {
            Cobertura(p); bandas.alpha = p;
            ambiente.color = new Color(0, 0, 0, p * .25f);
        });
    }

    internal IEnumerator Presentar()
    {
        Etapa = "Presentación";
        yield return Animar(.35f, p =>
        {
            cartel.alpha = p;
            tarjeta.localScale = Vector3.one * Mathf.Lerp(.96f, 1, p);
        });
        yield return new WaitForSeconds(1.2f);
    }

    internal IEnumerator Abrir()
    {
        Etapa = "Revelación";
        yield return Animar(.25f, p => cartel.alpha = 1 - p);
        rotulo.text = destino;
        yield return Animar(.7f, p => { Cobertura(1 - p); ambiente.color = new Color(0, 0, 0, (1 - p) * .25f); });
        Etapa = "Entrada";
    }

    internal IEnumerator Terminar()
    {
        yield return Animar(.35f, p => bandas.alpha = 1 - p);
        Etapa = "Terminada";
    }

    private static IEnumerator Animar(float segundos, System.Action<float> dibujar)
    {
        for (float t = 0; t < segundos; t += Time.deltaTime)
        { dibujar(Mathf.SmoothStep(0, 1, t / segundos)); yield return null; }
        dibujar(1);
    }

    private void Update() { if (lienzo != null) lienzo.enabled = !SesionJuego.EnPausa; }
}
