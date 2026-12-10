using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tarjeta informativa: no captura entradas ni altera el foco del menú de pausa.
internal sealed class CartelEntradaPredicador : MonoBehaviour
{
    private AreaSeguraCombate area;
    private RectTransform tarjeta;
    private TMP_Text etapa, titulo, subtitulo, frase;
    private Image acento, retrato;
    private Vector2 posicion;
    private bool revelado;

    internal static CartelEntradaPredicador Crear(Transform padre, Sprite cara)
    {
        var cartel = EstiloTorneo.Caja(padre, "Presentación del predicador").gameObject.AddComponent<CartelEntradaPredicador>();
        cartel.Componer(cara); return cartel;
    }

    private void Componer(Sprite cara)
    {
        area = AreaSeguraCombate.Crear(transform, "Área segura de presentación");
        var placa = PlacaCombate.Crear(area.Contenido, "Tarjeta de segunda fase", EstiloTorneo.Tinta, EstiloTorneo.Oro, 3, 20, true);
        placa.Degradar(EstiloTorneo.Acero, EstiloTorneo.Azul);
        tarjeta = placa.rectTransform;
        acento = EstiloTorneo.Imagen(tarjeta, "Línea de revelación", EstiloTorneo.Oro, .025f, .965f, .95f, .008f);
        var fila = EstiloTorneo.Caja(tarjeta, "Retrato e identidad");
        var horizontal = fila.gameObject.AddComponent<HorizontalLayoutGroup>();
        horizontal.padding = new RectOffset(26, 28, 26, 24); horizontal.spacing = 26;
        horizontal.childControlWidth = horizontal.childControlHeight = true;
        horizontal.childForceExpandHeight = true; horizontal.childForceExpandWidth = false;

        var medallon = EstiloTorneo.Caja(fila, "Medallón de fase II");
        var tamano = medallon.gameObject.AddComponent<LayoutElement>(); tamano.preferredWidth = 132; tamano.minWidth = 132;
        var marco = PlacaCombate.Crear(medallon, "Marco del retrato", EstiloTorneo.Azul, EstiloTorneo.Acero, 2, 12);
        EstiloTorneo.Ubicar(marco.rectTransform, 0, .19f, 1, .81f);
        retrato = EstiloTorneo.Imagen(marco.transform, "Rostro del predicador", Color.white, .04f, .04f, .92f, .92f);
        retrato.sprite = cara; retrato.preserveAspect = true;
        var numero = EstiloTorneo.Texto(medallon, "FASE II", TMP_Settings.defaultFontAsset, 26, 0, 0, 1, .15f, EstiloTorneo.Oro);
        numero.fontSizeMin = 24;

        var columna = EstiloTorneo.Caja(fila, "Jerarquía del título");
        columna.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        var vertical = columna.gameObject.AddComponent<VerticalLayoutGroup>();
        vertical.spacing = 7; vertical.childControlHeight = vertical.childControlWidth = true;
        vertical.childForceExpandHeight = false; vertical.childForceExpandWidth = true;
        etapa = Etiqueta(columna, "PRIMERA FASE SUPERADA", 26, 30, EstiloTorneo.Oro);
        titulo = Etiqueta(columna, "LA PELEA SIGUE", 62, 78, EstiloTorneo.Papel);
        titulo.fontStyle = FontStyles.Bold | FontStyles.Italic; titulo.fontSizeMin = 36;
        subtitulo = Etiqueta(columna, "SE ACABÓ LA CANCIÓN", 29, 37, EstiloTorneo.Foco);
        frase = Etiqueta(columna, "Un nuevo discurso llega al muelle.", 26, 36, EstiloTorneo.Papel);
        area.CambioDeTamano += Distribuir; Distribuir(area.Contenido.rect.size);
    }

    private static TMP_Text Etiqueta(Transform padre, string contenido, float fuente, float alto, Color color)
    {
        var texto = EstiloTorneo.Texto(padre, contenido, TMP_Settings.defaultFontAsset, fuente, 0, 0, 1, 1, color);
        texto.alignment = TextAlignmentOptions.MidlineLeft; texto.fontSizeMin = Mathf.Min(fuente, 26);
        var layout = texto.gameObject.AddComponent<LayoutElement>(); layout.preferredHeight = alto; layout.minHeight = alto;
        return texto;
    }

    private void Distribuir(Vector2 disponible)
    {
        posicion = new Vector2(48, Mathf.Clamp(disponible.y * .15f, 120, 320));
        EstiloTorneo.Anclar(tarjeta, Vector2.zero, posicion, new Vector2(Mathf.Min(1180, disponible.x - 96), 280));
    }

    internal void Mostrar(float progreso)
    {
        if (progreso >= .46f && !revelado)
        {
            revelado = true;
            etapa.text = "SEGUNDA FASE / LA PROCESIÓN";
            titulo.text = "PADRE PREDICADOR";
            subtitulo.text = "EL SERMÓN SOBRE RIELES";
            frase.text = "«¡Ahora sí que les voy a predicar!»";
        }
        tarjeta.anchoredPosition = posicion + Vector2.left * (46 * (1 - Mathf.SmoothStep(0, 1, progreso / .18f)));
        acento.rectTransform.anchorMax = new Vector2(Mathf.Lerp(.025f, .975f, Mathf.Clamp01(progreso / .72f)), .973f);
        titulo.maxVisibleCharacters = revelado ? Mathf.CeilToInt(Mathf.InverseLerp(.46f, .65f, progreso) * titulo.text.Length) : int.MaxValue;
        retrato.color = Color.Lerp(new Color(.28f, .32f, .4f), Color.white, Mathf.InverseLerp(.36f, .64f, progreso));
    }
    private void OnDestroy() { if (area != null) area.CambioDeTamano -= Distribuir; }
}
