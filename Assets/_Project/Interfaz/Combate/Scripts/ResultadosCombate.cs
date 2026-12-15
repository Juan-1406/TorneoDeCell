using TMPro;
using UnityEngine;

internal static class ResultadosCombate
{
    internal static GameObject Mostrar(Canvas canvas, TMP_FontAsset fuente, Sprite mateo,
        string jefe, string logro, EstadisticasNivel estadisticas, ResultadoNivel puntos,
        int record, string clasificacion, LevelManager nivel)
    {
        if (ConfiguracionCooperativo.EsCooperativo)
            return ResultadosCooperativo.Mostrar(canvas, fuente, mateo, jefe, logro, estadisticas, puntos, record, clasificacion, nivel);
        var fondo = EstiloTorneo.Imagen(canvas.transform, "Resultados del combate", EstiloTorneo.Tinta, 0, 0, 1, 1);
        fondo.raycastTarget = true;
        var area = AreaSeguraCombate.Crear(fondo.transform, "Área segura de resultados");
        var cartel = EstiloTorneo.Caja(area.Contenido, "Victoria de Mateo");
        EstiloTorneo.Anclar(cartel, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1440, 900));
        void Ajustar(Vector2 disponible)
        {
            float escala = Mathf.Min((disponible.x - 48) / 1440, (disponible.y - 48) / 900);
            cartel.localScale = Vector3.one * Mathf.Max(.01f, escala);
        }
        area.CambioDeTamano += Ajustar; Ajustar(area.Contenido.rect.size);
        var titulo = EstiloTorneo.Texto(cartel, nivel.VictoriaFinalDiddy ? "¡VICTORIA FINAL!" : "¡VICTORIA!", fuente, 86, 0, 0, 1, 1, EstiloTorneo.Oro);
        EstiloTorneo.Anclar(titulo.rectTransform, new Vector2(.5f, 1), Vector2.zero, new Vector2(1360, 92));
        var subtitulo = EstiloTorneo.Texto(cartel, jefe + " · " + logro, fuente, 34, 0, 0, 1, 1, EstiloTorneo.Papel);
        EstiloTorneo.Anclar(subtitulo.rectTransform, new Vector2(.5f, 1), new Vector2(0, -96), new Vector2(1360, 44));
        CrearTarjeta(cartel, fuente, mateo, estadisticas);
        ElementosResultadosCombate.CrearResultado(cartel, fuente, estadisticas, puntos.Total, record, clasificacion,
            false, nivel.NuevoRecordPersonal, -620);
        ElementosResultadosCombate.CrearAcciones(fondo.gameObject, cartel, fuente, nivel);
        return fondo.gameObject;
    }

    private static void CrearTarjeta(RectTransform cartel, TMP_FontAsset fuente, Sprite pose, EstadisticasNivel datos)
    {
        Color azul = ConfiguracionCooperativo.ColorMateo;
        var tarjeta = PlacaCombate.Crear(cartel, "Resultados de Mateo", new Color32(16, 28, 47, 255), azul, 5, 25, true);
        EstiloTorneo.Anclar(tarjeta.rectTransform, new Vector2(.5f, 1), new Vector2(0, -154), new Vector2(1360, 440));
        tarjeta.Degradar(null, new Color32(12, 19, 32, 255));
        var cabecera = PlacaCombate.Crear(tarjeta.transform, "Cabecera", Color.Lerp(azul, EstiloTorneo.Tinta, .79f), Color.clear, 0, 20, true);
        EstiloTorneo.Ubicar(cabecera.rectTransform, .005f, .78f, .99f, .208f);
        EstiloTorneo.Texto(cabecera.transform, IdentidadJugadores.Principal.ToUpperInvariant(), fuente, 56, .03f, .06f, .94f, .88f, EstiloTorneo.Papel);
        var retrato = EstiloTorneo.Imagen(tarjeta.transform, "Celebración de Mateo", Color.white, .05f, .065f, .27f, .66f);
        retrato.sprite = pose; retrato.preserveAspect = true; retrato.enabled = pose != null;
        CrearFila(tarjeta.transform, fuente, "Parrys perfectos", datos.ParrysPerfectos, .51f);
        CrearFila(tarjeta.transform, fuente, "Daño recibido", datos.DanioRecibido, .31f);
        CrearFila(tarjeta.transform, fuente, "Vidas extra usadas", datos.Jugador(0).VidasExtraUsadas, .11f);
    }

    private static void CrearFila(Transform padre, TMP_FontAsset fuente, string nombre, int valor, float y)
    {
        var fila = PlacaCombate.Crear(padre, nombre, EstiloTorneo.Tinta, EstiloTorneo.Acero, 1.5f, 3);
        EstiloTorneo.Ubicar(fila.rectTransform, .35f, y, .62f, .155f);
        EstiloTorneo.Imagen(fila.transform, "Acento", ConfiguracionCooperativo.ColorMateo, .02f, .16f, .01f, .68f);
        var etiqueta = EstiloTorneo.Texto(fila.transform, nombre, fuente, 42, .055f, .06f, .75f, .88f, EstiloTorneo.Papel);
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;
        var dato = EstiloTorneo.Texto(fila.transform, valor.ToString("N0", ElementosResultadosCombate.Cultura), fuente, 48, .82f, .06f, .15f, .88f, EstiloTorneo.Papel);
        dato.name = "Valor de " + nombre; dato.alignment = TextAlignmentOptions.MidlineRight;
    }
}
