using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// La franja y las acciones comparten el mismo lenguaje visual en solitario y cooperativo.
internal static class ElementosResultadosCombate
{
    internal static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CL");

    internal static void CrearResultado(RectTransform cartel, TMP_FontAsset fuente, EstadisticasNivel datos,
        int total, int record, string clasificacion, bool cooperativo = true, bool nuevoRecord = false, float y = -704)
    {
        var franja = PlacaCombate.Crear(cartel, cooperativo ? "Resultado del equipo" : "Resultado individual", EstiloTorneo.Tinta, EstiloTorneo.Oro, 5, 24, true);
        EstiloTorneo.Anclar(franja.rectTransform, new Vector2(.5f, 1), new Vector2(0, y), new Vector2(1360, 146));
        BloqueResultado(franja.transform, fuente, cooperativo ? "PUNTUACIÓN DEL EQUIPO" : "PUNTUACIÓN FINAL", total.ToString("N0", Cultura), .015f, .32f, 66);
        var grado = PlacaCombate.Crear(franja.transform, "Clasificación del equipo", EstiloTorneo.Oro, Color.clear, 0, 18, true);
        EstiloTorneo.Ubicar(grado.rectTransform, .352f, .075f, .14f, .85f);
        EstiloTorneo.Texto(grado.transform, "CLASIFICACIÓN", fuente, 22, .025f, .72f, .95f, .23f, EstiloTorneo.Tinta);
        EstiloTorneo.Texto(grado.transform, clasificacion, fuente, 78, .05f, .03f, .90f, .71f, EstiloTorneo.Tinta);
        int centesimas = Mathf.FloorToInt(datos.Segundos * 100f);
        string tiempo = $"{centesimas / 6000:00}:{centesimas / 100 % 60:00}.{centesimas % 100:00}";
        BloqueResultado(franja.transform, fuente, "TIEMPO", tiempo, .515f, .19f, 46);
        var marca = BloqueResultado(franja.transform, fuente, cooperativo ? "RÉCORD COOPERATIVO" : "RÉCORD PERSONAL", record.ToString("N0", Cultura), .725f, .26f, 58);
        if (nuevoRecord)
        {
            var cifra = marca.GetChild(1).GetComponent<TMP_Text>();
            EstiloTorneo.Ubicar(cifra.rectTransform, .025f, .29f, .95f, .39f);
            var aviso = PlacaCombate.Crear(marca, "Nuevo récord", EstiloTorneo.Oro, Color.clear, 0, 10, true);
            EstiloTorneo.Ubicar(aviso.rectTransform, .09f, .01f, .82f, .24f);
            EstiloTorneo.Texto(aviso.transform, "¡Nuevo récord!", fuente, 25, .03f, .02f, .94f, .96f, EstiloTorneo.Tinta);
        }
        foreach (float x in new[] { .34f, .505f, .715f }) EstiloTorneo.Imagen(franja.transform, "Separador", EstiloTorneo.Oro, x, .18f, .0015f, .64f);
    }

    private static RectTransform BloqueResultado(Transform padre, TMP_FontAsset fuente, string titulo, string valor, float x, float ancho, float tamano)
    {
        var bloque = EstiloTorneo.Caja(padre, titulo); EstiloTorneo.Ubicar(bloque, x, .08f, ancho, .84f);
        var etiqueta = EstiloTorneo.Texto(bloque, titulo, fuente, 26, .025f, .69f, .95f, .27f, EstiloTorneo.Papel);
        etiqueta.enableAutoSizing = true; etiqueta.fontSizeMin = 22; etiqueta.fontSizeMax = 26;
        var dato = EstiloTorneo.Texto(bloque, valor, fuente, tamano, .025f, .025f, .95f, .65f, EstiloTorneo.Oro);
        dato.name = "Valor de " + titulo; dato.enableAutoSizing = true; dato.fontSizeMin = 30; dato.fontSizeMax = tamano;
        return bloque;
    }

    internal static void CrearAcciones(GameObject fondo, RectTransform cartel, TMP_FontAsset fuente, LevelManager nivel)
    {
        var revancha = CrearAccion(cartel, fuente, "Revancha", -215);
        var volver = CrearAccion(cartel, fuente, nivel.VictoriaFinalDiddy ? "Menú principal" : "Elegir nivel", 215);
        revancha.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = volver, selectOnLeft = volver, selectOnUp = volver, selectOnDown = volver };
        volver.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = revancha, selectOnLeft = revancha, selectOnUp = revancha, selectOnDown = revancha };
        fondo.AddComponent<NavegacionResultadosCombate>().Configurar(revancha, volver, nivel.ReintentarVictoria,
            nivel.VictoriaFinalDiddy ? nivel.VolverAlMenuPrincipal : nivel.VolverASeleccion);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(revancha.gameObject);
    }

    private static Button CrearAccion(RectTransform padre, TMP_FontAsset fuente, string nombre, float x)
    {
        var baseBoton = EstiloTorneo.Imagen(padre, nombre, Color.clear, 0, 0, 1, 1);
        EstiloTorneo.Anclar(baseBoton.rectTransform, new Vector2(.5f, 0), new Vector2(x, 16), new Vector2(400, 76));
        baseBoton.raycastTarget = true;
        var boton = baseBoton.gameObject.AddComponent<Button>(); boton.targetGraphic = baseBoton; boton.transition = Selectable.Transition.None;
        var borde = PlacaCombate.Crear(baseBoton.transform, "Contorno", EstiloTorneo.Acero, Color.clear, 0, 18, true);
        var interior = PlacaCombate.Crear(borde.transform, "Interior", EstiloTorneo.Tinta, Color.clear, 0, 15, true);
        interior.rectTransform.offsetMin = Vector2.one * 4; interior.rectTransform.offsetMax = Vector2.one * -4;
        var rombo = EstiloTorneo.Imagen(baseBoton.transform, "Selección", EstiloTorneo.Oro, 0, 0, 1, 1);
        EstiloTorneo.Anclar(rombo.rectTransform, new Vector2(.12f, .5f), Vector2.zero, Vector2.one * 15);
        rombo.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        var texto = EstiloTorneo.Texto(baseBoton.transform, nombre, fuente, 40, .16f, .07f, .78f, .86f, EstiloTorneo.Papel);
        texto.enableAutoSizing = true; texto.fontSizeMin = 30; texto.fontSizeMax = 40;
        baseBoton.gameObject.AddComponent<FocoOpcionCombate>().Configurar(seleccionado =>
        { borde.color = seleccionado ? EstiloTorneo.Foco : EstiloTorneo.Acero; texto.color = seleccionado ? EstiloTorneo.Oro : EstiloTorneo.Papel; rombo.enabled = seleccionado; });
        return boton;
    }
}
