using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

internal sealed class VistaMenuCombate : MonoBehaviour
{
    private GameObject principal;
    private GameObject marcoPrincipal;
    private GameObject panelControles;
    private Button botonControles;
    private Button botonVolverControles;
    private bool derrota;
    private CanvasGroup cabecera;
    private HudCombate arte;
    private Image ilustracion;
    private EventSystem eventos;
    private InputSystemUIInputModule entrada;
    private GameObject focoAnterior;
    private bool deseleccionAnterior;

    internal void Componer(Button[] botones, GameObject primerBoton, bool esDerrota)
    {
        derrota = esDerrota;
        principal = primerBoton;
        var velo = GetComponent<Image>();
        velo.sprite = null;
        velo.type = Image.Type.Simple;
        velo.color = new Color32(10, 15, 27, derrota ? (byte)194 : (byte)156);
        velo.raycastTarget = true;

        TMP_Text titulo = null;
        foreach (Transform hijo in transform)
            if (hijo.TryGetComponent(out titulo)) break;

        arte = GetComponentInParent<HudCombate>(true);
        var area = AreaSeguraCombate.Crear(transform, derrota ? "Área segura de derrota" : "Área segura de pausa");
        var marco = EstiloTorneo.Caja(area.Contenido, derrota ? "Marco de derrota" : "Marco de pausa");
        marcoPrincipal = marco.gameObject;
        int cantidadOpciones = botones.Length + (esDerrota ? 0 : 1);
        float alto = 98 + 154 + cantidadOpciones * 12 + 100 + (cantidadOpciones - 1) * 76;
        EstiloTorneo.Anclar(marco, new Vector2(.5f, .5f), Vector2.zero, new Vector2(792, alto));
        var sombra = PlacaCombate.Crear(marco, "Sombra", new Color32(3, 6, 12, 205), Color.clear, 0, 25);
        sombra.rectTransform.anchoredPosition = new Vector2(0, -10);
        Color acento = derrota ? EstiloTorneo.Coral : EstiloTorneo.Oro;
        var placa = PlacaCombate.Crear(marco, "Cartel", EstiloTorneo.Tinta, acento, 4, 26);
        var columna = EstiloTorneo.Caja(placa.transform, "Opciones");
        var lista = columna.gameObject.AddComponent<VerticalLayoutGroup>();
        lista.padding = new RectOffset(24, 24, 22, 24);
        lista.spacing = 12;
        lista.childAlignment = TextAnchor.MiddleCenter;
        lista.childControlWidth = lista.childControlHeight = true;
        lista.childForceExpandHeight = false;

        TMP_FontAsset fuente = botones[0].GetComponentInChildren<TMP_Text>(true).font;
        Button[] listaBotones = botones;
        if (!derrota)
        {
            botonControles = CrearBotonControles(columna, fuente);
            listaBotones = new Button[botones.Length + 1];
            listaBotones[0] = botones[0];
            listaBotones[1] = botones[1];
            listaBotones[2] = botonControles;
            for (int i = 2; i < botones.Length; i++) listaBotones[i + 1] = botones[i];

            TMP_Text textoVolver = botones[botones.Length - 1].GetComponentInChildren<TMP_Text>(true);
            if (textoVolver != null && textoVolver.text == "Elegir nivel")
                textoVolver.text = "Volver al menú de niveles";
        }

        ComponerCabecera(columna, titulo, acento);
        for (int i = 0; i < listaBotones.Length; i++)
        {
            Button boton = listaBotones[i];
            boton.transform.SetParent(columna, false);
            boton.transform.SetAsLastSibling();
            ComponerOpcion(boton, boton.gameObject == principal);
            boton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = i > 0 ? listaBotones[i - 1] : null,
                selectOnDown = i + 1 < listaBotones.Length ? listaBotones[i + 1] : null
            };
        }
        RectTransform barraAyuda = derrota
            ? EstiloTorneo.BarraControlesAuto(columna, "Controles del menú", fuente, 36f, 24f, EstiloTorneo.Foco,
                new[] { (new[] { "↑", "↓" }, "Elegir"), (new[] { "ENTER" }, "Confirmar") },
                new[] { (new[] { "PAD_UP", "PAD_DOWN" }, "Elegir"), (new[] { "PAD_X" }, "Confirmar") })
            : EstiloTorneo.BarraControlesAuto(columna, "Controles del menú", fuente, 36f, 24f, EstiloTorneo.Foco,
                new[] { (new[] { "↑", "↓" }, "Elegir"), (new[] { "ENTER" }, "Confirmar"), (new[] { "Esc" }, "Continuar") },
                new[] { (new[] { "PAD_UP", "PAD_DOWN" }, "Elegir"), (new[] { "PAD_X" }, "Confirmar"), (new[] { "PAD_O" }, "Continuar") });
        barraAyuda.gameObject.AddComponent<LayoutElement>().preferredHeight = 46;

        if (!derrota) ComponerPanelControles(area.Contenido, fuente);
    }

    internal bool CerrarControlesSiAbierto()
    {
        if (panelControles == null || !panelControles.activeSelf) return false;
        CerrarControles();
        return true;
    }

    private Button CrearBotonControles(RectTransform columna, TMP_FontAsset fuente)
    {
        var go = new GameObject("BotonControles", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(columna, false);
        var boton = go.GetComponent<Button>();
        EstiloTorneo.Texto(go.transform, "Controles", fuente, 36, 0, 0, 1, 1, EstiloTorneo.Papel);
        boton.onClick.AddListener(AbrirControles);
        return boton;
    }

    private void AbrirControles()
    {
        if (panelControles == null) return;
        marcoPrincipal.SetActive(false);
        panelControles.SetActive(true);
        if (EventSystem.current != null && botonVolverControles != null)
            EventSystem.current.SetSelectedGameObject(botonVolverControles.gameObject);
    }

    private void CerrarControles()
    {
        if (panelControles == null) return;
        panelControles.SetActive(false);
        marcoPrincipal.SetActive(true);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(botonControles != null ? botonControles.gameObject : principal);
    }

    private void ComponerPanelControles(RectTransform contenido, TMP_FontAsset fuente)
    {
        var marco = EstiloTorneo.Caja(contenido, "Marco de controles");
        EstiloTorneo.Anclar(marco, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1340, 770));
        var sombra = PlacaCombate.Crear(marco, "Sombra controles", new Color32(3, 6, 12, 205), Color.clear, 0, 25);
        sombra.rectTransform.anchoredPosition = new Vector2(0, -10);
        var placa = PlacaCombate.Crear(marco, "Cartel controles", EstiloTorneo.Tinta, EstiloTorneo.Oro, 4, 26);

        var columna = EstiloTorneo.Caja(placa.transform, "Contenido controles");
        var layout = columna.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(26, 26, 20, 20);
        layout.spacing = 10;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        var titulo = EstiloTorneo.Texto(columna, "CONTROLES", fuente, 50, 0, 0, 1, 1, EstiloTorneo.Oro);
        titulo.fontStyle = FontStyles.Bold | FontStyles.Italic;
        titulo.gameObject.AddComponent<LayoutElement>().preferredHeight = 56;

        var columnas = EstiloTorneo.Caja(columna, "Columnas controles");
        columnas.gameObject.AddComponent<LayoutElement>().preferredHeight = 580;
        var filaCols = columnas.gameObject.AddComponent<HorizontalLayoutGroup>();
        filaCols.spacing = 22;
        filaCols.childAlignment = TextAnchor.UpperCenter;
        filaCols.childControlWidth = filaCols.childControlHeight = true;
        filaCols.childForceExpandWidth = filaCols.childForceExpandHeight = true;

        RectTransform colTeclado = CrearSeccionControles(columnas, "TECLADO Y RATÓN", fuente);
        AgregarFilaControl(colTeclado, fuente, "Moverse a la izquierda", ("A", 36), ("←", 36));
        AgregarFilaControl(colTeclado, fuente, "Moverse a la derecha", ("D", 36), ("→", 36));
        AgregarFilaControl(colTeclado, fuente, "Saltar (doble salto)", ("W", 36), ("↑", 36));
        AgregarFilaControl(colTeclado, fuente, "Agacharse (en suelo)", ("S", 36), ("↓", 36), ("C", 36));
        AgregarFilaControl(colTeclado, fuente, "Dash (esquiva rápida)", ("Space", 76));
        AgregarFilaControl(colTeclado, fuente, "Disparar", ("Clic Izq", 80), ("Ctrl", 52), ("E", 34));
        AgregarFilaControl(colTeclado, fuente, "Parry (devolver balas)", ("Clic Der", 82), ("Q", 34));
        AgregarFilaControl(colTeclado, fuente, "Fijar apuntado", ("Shift", 66));
        AgregarFilaControl(colTeclado, fuente, "Apuntar (8 direcciones)", ("Mouse", 76));
        AgregarFilaControl(colTeclado, fuente, "Pausar / Volver", ("Esc", 50));

        RectTransform colMando = CrearSeccionControles(columnas, "MANDO", fuente);
        AgregarFilaControl(colMando, fuente, "Moverse a la izquierda", ("PAD_L3", 36), ("PAD_LEFT", 36));
        AgregarFilaControl(colMando, fuente, "Moverse a la derecha", ("PAD_L3", 36), ("PAD_RIGHT", 36));
        AgregarFilaControl(colMando, fuente, "Saltar (doble salto)", ("PAD_X", 36), ("PAD_L3", 36));
        AgregarFilaControl(colMando, fuente, "Agacharse (en suelo)", ("PAD_L3", 36), ("PAD_DOWN", 36));
        AgregarFilaControl(colMando, fuente, "Dash (esquiva rápida)", ("PAD_O", 36));
        AgregarFilaControl(colMando, fuente, "Disparar", ("PAD_SQR", 36), ("R2", 46));
        AgregarFilaControl(colMando, fuente, "Parry (devolver balas)", ("R1 / RB", 88), ("L2 / LT", 88));
        AgregarFilaControl(colMando, fuente, "Fijar apuntado", ("L1", 46));
        AgregarFilaControl(colMando, fuente, "Apuntar (8 direcciones)", ("PAD_R3", 36));
        AgregarFilaControl(colMando, fuente, "Pausar / Volver", ("Options", 80));

        var volverObj = new GameObject("BotonVolverControles", typeof(RectTransform), typeof(Image), typeof(Button));
        volverObj.transform.SetParent(columna, false);
        botonVolverControles = volverObj.GetComponent<Button>();
        EstiloTorneo.Texto(volverObj.transform, "Volver", fuente, 34, 0, 0, 1, 1, EstiloTorneo.Oro);
        ComponerOpcion(botonVolverControles, true);
        botonVolverControles.GetComponent<LayoutElement>().preferredHeight = 62;
        botonVolverControles.navigation = new Navigation { mode = Navigation.Mode.None };
        botonVolverControles.onClick.AddListener(CerrarControles);

        panelControles = marco.gameObject;
        panelControles.SetActive(false);
    }

    private static RectTransform CrearSeccionControles(RectTransform padre, string tituloSeccion, TMP_FontAsset fuente)
    {
        var caja = EstiloTorneo.Caja(padre, "Seccion " + tituloSeccion);
        var placa = PlacaCombate.Crear(caja, "Fondo seccion", new Color32(14, 21, 35, 255), EstiloTorneo.Acero, 2, 16);
        var lista = EstiloTorneo.Caja(placa.transform, "Lista " + tituloSeccion);
        var layout = lista.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(14, 14, 12, 12);
        layout.spacing = 6;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        var subtitulo = EstiloTorneo.Texto(lista, tituloSeccion, fuente, 26, 0, 0, 1, 1, EstiloTorneo.Oro);
        subtitulo.gameObject.AddComponent<LayoutElement>().preferredHeight = 32;

        var cabecera = EstiloTorneo.Caja(lista, "Cabecera");
        cabecera.gameObject.AddComponent<LayoutElement>().preferredHeight = 24;
        var colBoton = EstiloTorneo.Texto(cabecera, "Botón", fuente, 20, .015f, 0, .40f, 1, EstiloTorneo.Foco);
        colBoton.alignment = TextAlignmentOptions.MidlineLeft;
        var colFuncion = EstiloTorneo.Texto(cabecera, "Función", fuente, 20, .44f, 0, .55f, 1, EstiloTorneo.Foco);
        colFuncion.alignment = TextAlignmentOptions.MidlineLeft;

        var sep = PlacaCombate.Crear(lista, "Linea", EstiloTorneo.Acero, Color.clear, 0, 1);
        sep.gameObject.AddComponent<LayoutElement>().preferredHeight = 2;
        return lista;
    }

    private static void AgregarFilaControl(RectTransform padre, TMP_FontAsset fuente, string funcion,
        params (string texto, float ancho)[] teclas)
    {
        var fila = EstiloTorneo.Caja(padre, "Fila " + funcion);
        fila.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;

        var fondo = EstiloTorneo.Imagen(fila, "Fondo fila", new Color32(20, 30, 48, 225), 0, 0, 1, 1);
        fondo.raycastTarget = false;

        var zonaTeclas = EstiloTorneo.Caja(fila, "Teclas");
        EstiloTorneo.Ubicar(zonaTeclas, .015f, .06f, .42f, .88f);
        var grupo = zonaTeclas.gameObject.AddComponent<HorizontalLayoutGroup>();
        grupo.spacing = 5;
        grupo.childAlignment = TextAnchor.MiddleLeft;
        grupo.childControlWidth = grupo.childControlHeight = false;
        grupo.childForceExpandWidth = grupo.childForceExpandHeight = false;

        for (int i = 0; i < teclas.Length; i++)
        {
            if (i > 0)
            {
                var sep = EstiloTorneo.Texto(zonaTeclas, "/", fuente, 18, 0, 0, 0, 0, EstiloTorneo.Acero);
                sep.rectTransform.sizeDelta = new Vector2(12, 34);
                sep.fontStyle = FontStyles.Normal;
            }
            EstiloTorneo.CrearControlVisual(zonaTeclas, teclas[i].texto, fuente, teclas[i].ancho, 34f);
        }

        var descripcion = EstiloTorneo.Texto(fila, funcion, fuente, 21, .45f, .04f, .535f, .92f, EstiloTorneo.Papel);
        descripcion.alignment = TextAlignmentOptions.MidlineLeft;
        descripcion.fontStyle = FontStyles.Normal;
        descripcion.fontSizeMin = 14;
        descripcion.fontSizeMax = 21;
    }

    private void ComponerCabecera(RectTransform columna, TMP_Text titulo, Color acento)
    {
        var recorte = EstiloTorneo.Caja(columna, "Encabezado");
        recorte.gameObject.AddComponent<LayoutElement>().preferredHeight = 154;
        recorte.gameObject.AddComponent<RectMask2D>();
        var banda = EstiloTorneo.Caja(recorte, "Afiche");
        cabecera = banda.gameObject.AddComponent<CanvasGroup>();
        var pared = banda.gameObject.AddComponent<RawImage>();
        pared.texture = arte.Muro;
        pared.uvRect = new Rect(.19f, .70f, .81f, .30f);
        pared.color = derrota ? new Color32(200, 175, 192, 255) : new Color32(211, 221, 236, 255);
        pared.raycastTarget = false;
        EstiloTorneo.Imagen(banda, "Tinta del afiche", new Color32(8, 16, 34, 72), 0, 0, 1, 1);
        var franja = EstiloTorneo.Imagen(banda, "Franja del retrato",
            derrota ? new Color32(130, 51, 46, 255) : new Color32(30, 80, 88, 255), .73f, -.5f, .45f, 2);
        franja.rectTransform.localRotation = Quaternion.Euler(0, 0, -16);
        EstiloTorneo.Imagen(franja.transform, "Filete", acento, .015f, 0, .018f, 1);
        var foto = EstiloTorneo.Caja(banda, "Ilustración");
        EstiloTorneo.Ubicar(foto, .73f, 0, .27f, 1);
        ilustracion = EstiloTorneo.Retrato(foto, derrota ? arte.RetratoJefe : arte.RetratoJugador, derrota ? 1.05f : 1.02f, !derrota);

        var marca = EstiloTorneo.Imagen(banda, "Marca izquierda", acento, .037f, .34f, .014f, .32f);
        var pareja = EstiloTorneo.Imagen(banda, "Marca derecha", acento, .063f, .34f, .014f, .32f);
        if (derrota)
        {
            marca.rectTransform.localRotation = Quaternion.Euler(0, 0, -24);
            pareja.rectTransform.localRotation = marca.rectTransform.localRotation;
        }
        titulo.transform.SetParent(banda, false);
        EstiloTorneo.Ubicar(titulo.rectTransform, .115f, .08f, derrota ? .58f : .61f, .86f);
        titulo.color = EstiloTorneo.Papel;
        titulo.fontStyle = FontStyles.Bold | FontStyles.Italic;
        titulo.alignment = TextAlignmentOptions.MidlineLeft;
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 50;
        titulo.fontSizeMax = derrota ? 79 : 86;
        titulo.textWrappingMode = TextWrappingModes.NoWrap;
        titulo.raycastTarget = false;
        EstiloTorneo.Imagen(banda, "Pie del afiche", acento, 0, 0, 1, .035f);
    }

    private static void ComponerOpcion(Button boton, bool primera)
    {
        boton.gameObject.AddComponent<LayoutElement>().preferredHeight = primera ? 100 : 76;
        // El Image original sigue siendo la superficie que recibe el clic.
        boton.GetComponent<Image>().color = Color.clear;
        var borde = PlacaCombate.Crear(boton.transform, "Marco del botón", Color.white, Color.clear, 0, 14);
        boton.targetGraphic = borde;
        boton.transition = Selectable.Transition.ColorTint;
        ColorBlock colores = boton.colors;
        colores.normalColor = primera ? EstiloTorneo.Oro : EstiloTorneo.Acero;
        colores.highlightedColor = EstiloTorneo.Foco;
        colores.selectedColor = EstiloTorneo.Papel;
        colores.pressedColor = EstiloTorneo.Coral;
        colores.fadeDuration = 0;
        boton.colors = colores;
        var interior = PlacaCombate.Crear(boton.transform, "Interior del botón", EstiloTorneo.Azul,
            Color.clear, 0, 12);
        interior.rectTransform.offsetMin = Vector2.one * 3;
        interior.rectTransform.offsetMax = -interior.rectTransform.offsetMin;
        var indicador = EstiloTorneo.Imagen(boton.transform, "Indicador de selección", EstiloTorneo.Tinta, 0, .5f, 0, 0);
        indicador.rectTransform.sizeDelta = new Vector2(18, 18);
        indicador.rectTransform.anchoredPosition = new Vector2(33, 0);
        indicador.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

        TMP_Text etiqueta = boton.GetComponentInChildren<TMP_Text>(true);
        etiqueta.transform.SetAsLastSibling();
        EstiloTorneo.Ubicar(etiqueta.rectTransform, 0, 0, 1, 1);
        etiqueta.rectTransform.offsetMin = new Vector2(63, 4);
        etiqueta.rectTransform.offsetMax = new Vector2(-21, -4);
        etiqueta.fontStyle = FontStyles.Bold;
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;
        etiqueta.enableAutoSizing = true;
        etiqueta.fontSizeMin = 26;
        etiqueta.fontSizeMax = primera ? 46 : 36;
        etiqueta.textWrappingMode = TextWrappingModes.NoWrap;
        etiqueta.raycastTarget = false;
        boton.gameObject.AddComponent<FocoOpcionCombate>().Configurar(indicador, interior, etiqueta,
            primera ? EstiloTorneo.Oro : EstiloTorneo.Papel);
    }

    private void OnEnable()
    {
        if (principal == null) return;
        if (panelControles != null) panelControles.SetActive(false);
        if (marcoPrincipal != null) marcoPrincipal.SetActive(true);
        transform.SetAsLastSibling();
        eventos = EventSystem.current;
        if (eventos != null)
        {
            focoAnterior = eventos.currentSelectedGameObject;
            entrada = eventos.GetComponent<InputSystemUIInputModule>();
            if (entrada != null)
            {
                deseleccionAnterior = entrada.deselectOnBackgroundClick;
                entrada.deselectOnBackgroundClick = false;
            }
            eventos.SetSelectedGameObject(principal);
        }
        if (derrota)
        {
            EstiloTorneo.MostrarPrimerPlano(ilustracion, arte.RetratoJefe);
            StartCoroutine(EntradaDerrota());
        }
    }

    private IEnumerator EntradaDerrota()
    {
        var banda = (RectTransform)cabecera.transform;
        const float duracion = .24f;
        for (float t = 0; t < duracion; t += Time.unscaledDeltaTime)
        {
            float avance = Mathf.SmoothStep(0, 1, t / duracion);
            cabecera.alpha = Mathf.Lerp(.4f, 1, avance);
            banda.anchoredPosition = new Vector2(-30 * (1 - avance), 0);
            yield return null;
        }
        cabecera.alpha = 1;
        banda.anchoredPosition = Vector2.zero;
    }

    private void OnDisable()
    {
        if (entrada != null) entrada.deselectOnBackgroundClick = deseleccionAnterior;
        if (eventos != null && eventos == EventSystem.current)
        {
            var actual = eventos.currentSelectedGameObject;
            if (actual == null || actual.transform.IsChildOf(transform))
            {
                bool disponible = focoAnterior != null && focoAnterior.activeInHierarchy &&
                    (!focoAnterior.TryGetComponent(out Selectable control) || (control.isActiveAndEnabled && control.IsInteractable()));
                eventos.SetSelectedGameObject(disponible ? focoAnterior : null);
            }
        }
        eventos = null;
        focoAnterior = null;
        entrada = null;
    }
}
