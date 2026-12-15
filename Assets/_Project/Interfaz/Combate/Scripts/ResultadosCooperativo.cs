using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal static class ResultadosCooperativo
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CL");

    internal static GameObject Mostrar(Canvas canvas, TMP_FontAsset fuente, Sprite pose,
        string jefe, string logro, EstadisticasNivel estadisticas, ResultadoNivel puntos,
        int record, string clasificacion, LevelManager nivel)
    {
        var fondo = EstiloTorneo.Imagen(canvas.transform, "Resultados del combate", EstiloTorneo.Tinta, 0, 0, 1, 1);
        fondo.raycastTarget = true;
        var area = AreaSeguraCombate.Crear(fondo.transform, "Área segura de resultados cooperativos");
        var cartel = EstiloTorneo.Caja(area.Contenido, "Victoria en equipo");
        EstiloTorneo.Anclar(cartel, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1440, 960));
        void Ajustar(Vector2 disponible)
        {
            float escala = Mathf.Min(1, (disponible.x - 48) / 1440, (disponible.y - 48) / 960);
            cartel.localScale = Vector3.one * Mathf.Max(.01f, escala);
        }
        area.CambioDeTamano += Ajustar; Ajustar(area.Contenido.rect.size);

        var titulo = EstiloTorneo.Texto(cartel, nivel.VictoriaFinalDiddy ? "¡VICTORIA FINAL EN EQUIPO!" : "¡VICTORIA EN EQUIPO!",
            fuente, 72, 0, 0, 1, 1, EstiloTorneo.Oro);
        EstiloTorneo.Anclar(titulo.rectTransform, new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(1360, 94));
        titulo.enableAutoSizing = true; titulo.fontSizeMin = 52; titulo.fontSizeMax = 72;
        var subtitulo = EstiloTorneo.Texto(cartel, jefe + " · " + logro, fuente, 34, 0, 0, 1, 1, EstiloTorneo.Papel);
        EstiloTorneo.Anclar(subtitulo.rectTransform, new Vector2(.5f, 1), new Vector2(0, -104), new Vector2(1360, 44));
        subtitulo.enableAutoSizing = true; subtitulo.fontSizeMin = 26; subtitulo.fontSizeMax = 34;

        CrearJugador(cartel, fuente, pose, 0, estadisticas.Jugador(0));
        CrearJugador(cartel, fuente, pose, 1, estadisticas.Jugador(1));
        ElementosResultadosCombate.CrearResultado(cartel, fuente, estadisticas, puntos.Total, record, clasificacion);

        ElementosResultadosCombate.CrearAcciones(fondo.gameObject, cartel, fuente, nivel);
        return fondo.gameObject;
    }

    private static void CrearJugador(RectTransform cartel, TMP_FontAsset fuente, Sprite pose, int indice, EstadisticasJugador datos)
    {
        bool lucas = indice == 1;
        Color acento = lucas ? ConfiguracionCooperativo.ColorMateo2 : ConfiguracionCooperativo.ColorMateo;
        string nombre = lucas ? IdentidadJugadores.Cooperativo : IdentidadJugadores.Principal;
        var tarjeta = PlacaCombate.Crear(cartel, "Resultados de " + nombre, lucas ? new Color32(34, 19, 31, 255) : new Color32(16, 28, 47, 255), acento, 5, 25, true);
        EstiloTorneo.Anclar(tarjeta.rectTransform, new Vector2(lucas ? 1 : 0, 1), new Vector2(lucas ? -40 : 40, -164), new Vector2(662, 520));
        var cabecera = PlacaCombate.Crear(tarjeta.transform, "Cabecera", Color.Lerp(acento, EstiloTorneo.Tinta, .79f), Color.clear, 0, 20, true);
        EstiloTorneo.Ubicar(cabecera.rectTransform, .009f, .807f, .982f, .181f);
        EstiloTorneo.Texto(tarjeta.transform, nombre.ToUpperInvariant(), fuente, 52, .04f, .855f, .92f, .12f, EstiloTorneo.Papel);
        EstiloTorneo.Texto(tarjeta.transform, "JUGADOR " + (indice + 1), fuente, 28, .04f, .801f, .92f, .06f, EstiloTorneo.Papel);
        var retrato = EstiloTorneo.Imagen(tarjeta.transform, "Celebración de " + nombre, Color.white, .15f, .315f, .70f, .45f);
        retrato.sprite = pose; retrato.preserveAspect = true; retrato.enabled = pose != null;
        if (lucas)
        {
            var aspecto = AspectoCooperativo.Cargar();
            if (aspecto != null) retrato.material = aspecto.victoriaRoja != null ? aspecto.victoriaRoja : aspecto.rojo;
        }
        FilaJugador(tarjeta.transform, fuente, "Parrys perfectos", datos.ParrysPerfectos, acento, .222f);
        FilaJugador(tarjeta.transform, fuente, "Daño recibido", datos.DanioRecibido, acento, .126f);
        FilaJugador(tarjeta.transform, fuente, "Vidas extra usadas", datos.VidasExtraUsadas, acento, .030f);
    }

    private static void FilaJugador(Transform padre, TMP_FontAsset fuente, string nombre, int valor, Color acento, float y)
    {
        var fila = PlacaCombate.Crear(padre, nombre, EstiloTorneo.Tinta, EstiloTorneo.Acero, 1.5f, 3);
        EstiloTorneo.Ubicar(fila.rectTransform, .035f, y, .93f, .0846f);
        EstiloTorneo.Imagen(fila.transform, "Acento", acento, .018f, .15f, .011f, .70f);
        var etiqueta = EstiloTorneo.Texto(fila.transform, nombre, fuente, 30, .05f, .03f, .72f, .94f, EstiloTorneo.Papel);
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;
        var dato = EstiloTorneo.Texto(fila.transform, valor.ToString(Cultura), fuente, 34, .78f, .03f, .19f, .94f, EstiloTorneo.Papel);
        dato.name = "Valor de " + nombre; dato.alignment = TextAlignmentOptions.MidlineRight;
        dato.enableAutoSizing = true; dato.fontSizeMin = 24; dato.fontSizeMax = 34;
    }

}
