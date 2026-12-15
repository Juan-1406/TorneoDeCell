using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LevelSelectUI : MonoBehaviour
{
    [Serializable]
    public class NivelEntrada
    {
        public string nombre;
        public string escena;
        public Button boton;
        public TMP_Text etiqueta;
        public Sprite retrato;
        public Sprite escenario;
        public Sprite ilustracion;
        [NonSerialized] public GameObject selloCandado;
        [NonSerialized] public Image imagenEscenario, imagenRetrato;
        [NonSerialized] public TMP_Text estado, requisito;
    }

    [SerializeField] private NivelEntrada[] niveles;
    [SerializeField] private SceneLoader cargador;
    [SerializeField] private Button botonVolver;
    [SerializeField] private Texture fondoAfiche;
    [SerializeField] private Sprite candado;
    [SerializeField] private TMP_FontAsset fuenteTitulo;
    [SerializeField] private TMP_FontAsset fuenteTexto;
    [Header("Herramientas temporales de pruebas")]
    [Tooltip("Desmarcar para ocultar ambos botones y utilizar la progresión normal en la versión final.")]
    [SerializeField] private bool mostrarBotonesPruebas = true;
    private Button botonDesbloquearPruebas, botonRestaurarProgresion;
    private Button botonProgreso;
    private GameObject cartaConmemorativa;
    private Button botonCerrarCarta;
    private Button botonConmemoracion;
    private MenuElegirLado menuElegirLado;
    private CanvasGroup interaccionNiveles;
    private GameObject focoAntesDeLado;
    private int cuadroCierreLado = -1;
    private bool EligiendoLado => menuElegirLado != null && menuElegirLado.gameObject.activeSelf;
    private static readonly Color AceroSuave = new Color32(106, 123, 146, 255);
    private static readonly Color Marfil = new Color32(247, 241, 226, 255);
    private static readonly Color Estado = new Color32(211, 222, 235, 255);
    private static readonly Color AceroPulido = new Color32(186, 210, 232, 255);
    private static readonly Color OroClaro = new Color32(255, 234, 153, 255);
    private static readonly Color OroOscuro = new Color32(189, 81, 16, 255);
    private static readonly Vector2 Formato = new Vector2(1920, 1080);

    private void Start()
    {
        BancoAudioTorneo.AsegurarMusicaMenu(BancoAudioTorneo.MusicaMenu(), .22f);
        if (!mostrarBotonesPruebas) ProgresoJuego.EstablecerDesbloqueoPruebas(false);
        Componer();
        ProgresoJuego.AlCambiarDesbloqueoPruebas += Actualizar;
        foreach (NivelEntrada nivel in niveles)
        {
            if (EsConmemoracion(nivel))
            {
                botonConmemoracion = nivel.boton;
                nivel.boton.onClick.AddListener(AbrirCartaConmemorativa);
            }
            else
            {
                string escena = nivel.escena;
                nivel.boton.onClick.AddListener(() => ElegirNivel(escena));
            }
        }

        if (EventSystem.current != null &&
            EventSystem.current.TryGetComponent(out InputSystemUIInputModule entrada))
            entrada.deselectOnBackgroundClick = false;
        Actualizar();
    }

    private void OnDestroy() => ProgresoJuego.AlCambiarDesbloqueoPruebas -= Actualizar;

    private void Update()
    {
        if (botonDesbloquearPruebas != null && botonDesbloquearPruebas.gameObject.activeSelf != mostrarBotonesPruebas)
        {
            if (!mostrarBotonesPruebas) ProgresoJuego.EstablecerDesbloqueoPruebas(false);
            Actualizar();
        }
        // El mismo Cancel puede cerrar el diálogo durante este cuadro; no debe volver al inicio.
        if (EligiendoLado || Time.frameCount == cuadroCierreLado) return;
        if (InputSystem.actions.FindAction("UI/Cancel", true).WasPressedThisFrame())
        {
            if (cartaConmemorativa != null && cartaConmemorativa.activeSelf)
            {
                CerrarCartaConmemorativa();
                return;
            }
            botonVolver.onClick.Invoke();
        }
    }

    private void Componer()
    {
        Transform raiz = botonVolver.transform.parent;
        botonProgreso = raiz.Find("BotonReiniciarProgreso").GetComponent<Button>();
        raiz.Find("Panel").gameObject.SetActive(false);
        var titulo = raiz.Find("Titulo").GetComponent<TMP_Text>();
        var fondo = EstiloTorneo.Imagen(raiz, "Fondo del selector", EstiloTorneo.Tinta, 0, 0, 1, 1);
        fondo.transform.SetAsFirstSibling();
        if (fondoAfiche != null)
        {
            var textura = EstiloTorneo.Caja(fondo.transform, "Fondo nocturno de Rivales").gameObject.AddComponent<RawImage>();
            textura.texture = fondoAfiche;
            textura.color = Color.white;
            textura.raycastTarget = false;
            fondo.gameObject.AddComponent<RectMask2D>();
            var encuadre = textura.gameObject.AddComponent<AspectRatioFitter>();
            encuadre.aspectRatio = (float)fondoAfiche.width / fondoAfiche.height;
            encuadre.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        EstiloTorneo.Imagen(fondo.transform, "Velo nocturno", new Color32(7, 11, 19, 43), 0, 0, 1, 1);

        var area = AreaSeguraCombate.Crear(raiz, "Área segura del selector");
        var afiche = EstiloTorneo.Caja(area.Contenido, "Afiche de niveles");
        interaccionNiveles = afiche.gameObject.AddComponent<CanvasGroup>();
        EstiloTorneo.Anclar(afiche, new Vector2(.5f, .5f), Vector2.zero, Formato);
        void Ajustar(Vector2 disponible) =>
            afiche.localScale = Vector3.one * Mathf.Min(disponible.x / Formato.x, disponible.y / Formato.y);
        area.CambioDeTamano += Ajustar;
        Ajustar(area.Contenido.rect.size);

        titulo.transform.SetParent(afiche, false);
        if (fuenteTitulo != null) titulo.font = fuenteTitulo;
        EstiloTorneo.Ubicar(titulo.rectTransform, .10f, .805f, .80f, .147f);
        Formatear(titulo, 126, fuenteTitulo != null ? FontStyles.Italic : FontStyles.Bold | FontStyles.Italic);
        titulo.color = Color.white;
        titulo.enableVertexGradient = true;
        var dorado = new Color32(248, 194, 80, 255);
        titulo.colorGradient = new VertexGradient(Marfil, Marfil, dorado, dorado);
        titulo.outlineColor = EstiloTorneo.Tinta;
        titulo.outlineWidth = .14f;
        var linea = PlacaCombate.Crear(afiche, "Remate del título", EstiloTorneo.Oro, Color.clear, 0, 3, true);
        EstiloTorneo.Ubicar(linea.rectTransform, .14f, .788f, .72f, .006f);

        for (int i = 0; i < niveles.Length; i++)
        {
            NivelEntrada nivel = niveles[i];
            float x = .065f + i * .223f;
            ComponerNivel(nivel, afiche, x);
        }

        ComponerAccion(botonVolver, afiche, .065f);
        ComponerAccion(botonProgreso, afiche, .735f);
        botonDesbloquearPruebas = CrearAccionPruebas(afiche, "BotonDesbloquearPruebas",
            "Desbloquear todos (Pruebas)", .065f, () => ProgresoJuego.EstablecerDesbloqueoPruebas(true));
        botonRestaurarProgresion = CrearAccionPruebas(afiche, "BotonRestaurarProgresion",
            "Restaurar progresión normal", .53f, () => ProgresoJuego.EstablecerDesbloqueoPruebas(false));
        TMP_FontAsset fuenteAyuda = fuenteTexto != null ? fuenteTexto : titulo.font;
        RectTransform ayuda = EstiloTorneo.BarraControlesAuto(afiche, "Controles del selector", fuenteAyuda, 44f, 30f, EstiloTorneo.Papel,
            new[] { (new[] { "←", "→" }, "Elegir"), (new[] { "ENTER" }, "Jugar"), (new[] { "Esc" }, "Volver") },
            new[] { (new[] { "PAD_LEFT", "PAD_RIGHT" }, "Elegir"), (new[] { "PAD_X" }, "Jugar"), (new[] { "PAD_O" }, "Volver") });
        EstiloTorneo.Ubicar(ayuda, .10f, .008f, .80f, .055f);

        ComponerCartaConmemorativa(raiz, area, titulo.font);
        menuElegirLado = MenuElegirLado.Crear(raiz, area, fuenteTitulo, fuenteTexto, CargarNivelConfirmado,
            RestaurarSelector, candado);
    }

    private void ComponerNivel(NivelEntrada nivel, RectTransform afiche, float x)
    {
        Transform boton = nivel.boton.transform;
        var retratoAnterior = boton.Find("Retrato Padre Pasta");
        if (retratoAnterior != null) retratoAnterior.gameObject.SetActive(false);
        boton.SetParent(afiche, false);
        EstiloTorneo.Ubicar((RectTransform)boton, x, .205f, .202f, .541f);
        PrepararBorde(nivel.boton, 28, true);
        var baseTarjeta = Enmarcar(boton, "Base de la tarjeta", EstiloTorneo.Azul, AceroPulido, 4, 27, 2);
        baseTarjeta.Degradar(new Color32(78, 98, 124, 255), EstiloTorneo.Tinta);

        var realce = EstiloTorneo.Caja(boton, "Doble borde dorado");
        Enmarcar(realce, "Reflejo dorado", new Color32(255, 149, 30, 56), Color.clear, 0, 37, -12);
        var exterior = Enmarcar(realce, "Borde exterior", EstiloTorneo.Oro, OroClaro, 3, 34, -8);
        exterior.Degradar(EstiloTorneo.Oro, OroOscuro);
        Enmarcar(realce, "Separación", EstiloTorneo.Tinta, Color.clear, 0, 29, -1);
        var interior = Enmarcar(realce, "Borde interior", EstiloTorneo.Azul, OroClaro, 3, 26, 2);
        interior.Degradar(EstiloTorneo.Oro, EstiloTorneo.Tinta);

        var arte = EstiloTorneo.Caja(boton, "Ilustración del nivel");
        EstiloTorneo.Ubicar(arte, .038f, .358f, .924f, .613f);
        arte.gameObject.AddComponent<RectMask2D>();
        nivel.imagenEscenario = EstiloTorneo.Imagen(arte, "Escenario", EstiloTorneo.Azul, 0, 0, 1, 1);
        Sprite arteNivel = nivel.ilustracion != null ? nivel.ilustracion : nivel.escenario;
        nivel.imagenEscenario.sprite = arteNivel;
        if (arteNivel != null)
        {
            var ajuste = nivel.imagenEscenario.gameObject.AddComponent<AspectRatioFitter>();
            ajuste.aspectRatio = arteNivel.rect.width / arteNivel.rect.height;
            ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }
        nivel.imagenRetrato = EstiloTorneo.Imagen(arte, "Retrato", Color.white, .065f, .02f, .87f, .96f);
        nivel.imagenRetrato.sprite = nivel.retrato;
        nivel.imagenRetrato.enabled = nivel.ilustracion == null && nivel.retrato != null;
        nivel.imagenRetrato.preserveAspect = true;

        var sello = PlacaCombate.Crear(arte, "Sello de bloqueo", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 9);
        EstiloTorneo.Anclar(sello.rectTransform, Vector2.one, new Vector2(-12, -12), new Vector2(55, 55));
        var icono = EstiloTorneo.Imagen(sello.transform, "Candado", EstiloTorneo.Papel, .23f, .19f, .54f, .62f);
        icono.sprite = candado;
        icono.preserveAspect = true;
        nivel.selloCandado = sello.gameObject;

        var franja = PlacaCombate.Crear(boton, "Placa del nombre", EstiloTorneo.Azul, AceroSuave, 2, 16, true);
        franja.Degradar(new Color32(54, 71, 93, 255), EstiloTorneo.Tinta);
        EstiloTorneo.Ubicar(franja.rectTransform, .038f, .237f, .924f, .137f);

        TMP_FontAsset fuenteBase = fuenteTexto != null ? fuenteTexto : nivel.etiqueta.font;
        nivel.etiqueta.transform.SetParent(franja.transform, false);
        nivel.etiqueta.text = nivel.nombre;
        nivel.etiqueta.font = fuenteBase;
        EstiloTorneo.Ubicar(nivel.etiqueta.rectTransform, .05f, .045f, .90f, .91f);
        Formatear(nivel.etiqueta, 48, fuenteTexto != null ? FontStyles.Normal : FontStyles.Bold);
        nivel.etiqueta.color = Marfil;
        nivel.estado = EstiloTorneo.Texto(boton, "", fuenteBase, 34, .06f, .112f, .88f, .092f, Estado);
        nivel.estado.name = "Estado del nivel";
        if (fuenteTexto != null) nivel.estado.fontStyle = FontStyles.Normal;
        nivel.requisito = EstiloTorneo.Texto(boton, "", fuenteBase, 26, .06f, .032f, .88f, .078f, Estado);
        nivel.requisito.name = "Requisito del nivel";
        nivel.requisito.fontStyle = FontStyles.Normal;
        bool conmemoracion = EsConmemoracion(nivel);
        var jugar = PlacaCombate.Crear(boton, "Acción Jugar", conmemoracion ? EstiloTorneo.Azul : EstiloTorneo.Oro,
            conmemoracion ? EstiloTorneo.Oro : OroClaro, 3, 16, true);
        if (conmemoracion)
        {
            jugar.Degradar(new Color32(36, 51, 78, 255), EstiloTorneo.Tinta);
            EstiloTorneo.Ubicar(jugar.rectTransform, .08f, .064f, .84f, .145f);
            EstiloTorneo.Texto(jugar.transform, "Leer carta", fuenteBase, 40, .06f, .04f, .88f, .92f, Marfil);
        }
        else
        {
            jugar.Degradar(OroOscuro, new Color32(255, 190, 49, 255));
            EstiloTorneo.Ubicar(jugar.rectTransform, .08f, .064f, .84f, .145f);
            AgregarIconoJugar(jugar.transform);
            EstiloTorneo.Texto(jugar.transform, "Jugar", fuenteBase, 48, .29f, .02f, .60f, .96f, EstiloTorneo.Tinta);
        }
        nivel.boton.gameObject.AddComponent<FocoOpcionCombate>().Configurar(seleccionado =>
        {
            realce.gameObject.SetActive(seleccionado);
            jugar.gameObject.SetActive(seleccionado);
            nivel.estado.enabled = !seleccionado;
        });
    }

    private static void AgregarIconoJugar(Transform padre)
    {
        var recorte = EstiloTorneo.Caja(padre, "Icono de jugar");
        EstiloTorneo.Ubicar(recorte, .21f, .24f, .12f, .52f);
        recorte.gameObject.AddComponent<RectMask2D>();
        var rombo = EstiloTorneo.Imagen(recorte, "Punta", EstiloTorneo.Tinta, 0, .5f, 0, 0);
        rombo.rectTransform.sizeDelta = new Vector2(25f, 25f);
        rombo.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
    }

    private static PlacaCombate Enmarcar(Transform padre, string nombre, Color fondo, Color borde,
        float grosor, float corte, float margen)
    {
        var marco = PlacaCombate.Crear(padre, nombre, fondo, borde, grosor, corte, true);
        marco.rectTransform.offsetMin = Vector2.one * margen;
        marco.rectTransform.offsetMax = -marco.rectTransform.offsetMin;
        return marco;
    }

    private void ComponerAccion(Button boton, RectTransform afiche, float x)
    {
        boton.transform.SetParent(afiche, false);
        EstiloTorneo.Ubicar((RectTransform)boton.transform, x, .076f, .20f, .072f);
        PrepararBorde(boton, 15);
        var interior = PlacaCombate.Crear(boton.transform, "Placa de la acción", EstiloTorneo.Azul, Color.clear, 0, 12);
        interior.rectTransform.offsetMin = Vector2.one * 3;
        interior.rectTransform.offsetMax = -Vector2.one * 3;
        var etiqueta = boton.GetComponentInChildren<TMP_Text>();
        etiqueta.transform.SetParent(interior.transform, false);
        if (fuenteTexto != null) etiqueta.font = fuenteTexto;
        EstiloTorneo.Ubicar(etiqueta.rectTransform, .13f, .04f, .8f, .92f);
        Formatear(etiqueta, 34, fuenteTexto != null ? FontStyles.Normal : FontStyles.Bold);
        ConfigurarRombo(boton, interior, etiqueta, 26);
    }

    private Button CrearAccionPruebas(RectTransform afiche, string nombre, string texto, float x,
        UnityEngine.Events.UnityAction accion)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        objeto.transform.SetParent(afiche, false);
        var etiqueta = EstiloTorneo.Texto(objeto.transform, texto,
            fuenteTexto != null ? fuenteTexto : botonVolver.GetComponentInChildren<TMP_Text>().font,
            28, 0, 0, 1, 1, Marfil);
        var boton = objeto.GetComponent<Button>();
        ComponerAccion(boton, afiche, x);
        EstiloTorneo.Ubicar((RectTransform)objeto.transform, x, .155f, .405f, .044f);
        Formatear(etiqueta, 28, fuenteTexto != null ? FontStyles.Normal : FontStyles.Bold);
        boton.onClick.AddListener(accion);
        objeto.SetActive(mostrarBotonesPruebas);
        return boton;
    }

    private static void PrepararBorde(Button boton, float corte, bool cuatroEsquinas = false)
    {
        boton.GetComponent<Image>().color = Color.clear;
        var borde = PlacaCombate.Crear(boton.transform, "Marco del botón", Color.white, Color.clear, 0, corte, cuatroEsquinas);
        boton.targetGraphic = borde;
        boton.transition = Selectable.Transition.ColorTint;
        boton.colors = new ColorBlock
        {
            normalColor = AceroSuave,
            highlightedColor = EstiloTorneo.Foco,
            selectedColor = EstiloTorneo.Foco,
            pressedColor = EstiloTorneo.Papel,
            disabledColor = AceroSuave,
            colorMultiplier = 1
        };
    }

    private static void ConfigurarRombo(Button boton, PlacaCombate placa, TMP_Text etiqueta, float distancia)
    {
        var rombo = EstiloTorneo.Imagen(placa.transform, "Indicador de selección", EstiloTorneo.Tinta, 0, 0, 0, 0);
        rombo.rectTransform.anchorMin = rombo.rectTransform.anchorMax = new Vector2(0, .5f);
        rombo.rectTransform.sizeDelta = new Vector2(15, 15);
        rombo.rectTransform.anchoredPosition = new Vector2(distancia, 0);
        rombo.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        boton.gameObject.AddComponent<FocoOpcionCombate>().Configurar(seleccionado =>
        {
            rombo.enabled = seleccionado;
            placa.color = seleccionado ? EstiloTorneo.Foco : EstiloTorneo.Azul;
            etiqueta.color = seleccionado ? EstiloTorneo.Tinta : Marfil;
        });
    }

    private static void Formatear(TMP_Text texto, float tamano, FontStyles estilo)
    {
        texto.color = EstiloTorneo.Papel;
        texto.alignment = TextAlignmentOptions.Center;
        texto.fontStyle = estilo;
        texto.margin = Vector4.zero;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = tamano * .65f;
        texto.fontSizeMax = tamano;
        texto.raycastTarget = false;
    }

    private void ElegirNivel(string escena)
    {
        if (EligiendoLado || Time.frameCount == cuadroCierreLado) return;
        if (!ConfiguracionCooperativo.HayMandoConectado)
        {
            ConfiguracionCooperativo.ReiniciarPorDefecto();
            CargarNivelConfirmado(escena);
            return;
        }
        if (menuElegirLado == null) return;
        focoAntesDeLado = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        interaccionNiveles.interactable = interaccionNiveles.blocksRaycasts = false;
        menuElegirLado.Abrir(escena);
    }

    private void RestaurarSelector()
    {
        cuadroCierreLado = Time.frameCount;
        interaccionNiveles.interactable = interaccionNiveles.blocksRaycasts = true;
        if (focoAntesDeLado != null && focoAntesDeLado.TryGetComponent(out Selectable anterior) &&
            anterior.IsActive() && anterior.IsInteractable())
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(focoAntesDeLado);
        }
        else Actualizar();
        focoAntesDeLado = null;
    }

    private void CargarNivelConfirmado(string escena)
    {
        if (!cargador.IntentarCargarEscena(escena))
        {
            RestaurarSelector();
            return;
        }

        foreach (NivelEntrada nivel in niveles)
            nivel.boton.interactable = false;
        botonVolver.interactable = botonProgreso.interactable = false;
    }

    public void ReiniciarProgreso()
    {
        if (EligiendoLado || Time.frameCount == cuadroCierreLado) return;
        ProgresoJuego.Borrar();
        Actualizar();
    }

    private void Actualizar()
    {
        bool pruebas = ProgresoJuego.DesbloqueoPruebasActivo;
        botonDesbloquearPruebas.gameObject.SetActive(mostrarBotonesPruebas);
        botonRestaurarProgresion.gameObject.SetActive(mostrarBotonesPruebas);
        botonDesbloquearPruebas.interactable = !pruebas;
        botonRestaurarProgresion.interactable = pruebas;
        botonProgreso.interactable = !pruebas;
        Button primero = null, anterior = null;
        for (int i = 0; i < niveles.Length; i++)
        {
            NivelEntrada nivel = niveles[i];
            if (EsConmemoracion(nivel))
            {
                nivel.boton.interactable = true;
                nivel.boton.GetComponent<Image>().raycastTarget = true;
                nivel.selloCandado.SetActive(false);
                nivel.imagenEscenario.color = nivel.escenario == null ? EstiloTorneo.Azul : new Color32(158, 170, 190, 255);
                nivel.imagenRetrato.color = new Color32(225, 230, 238, 255);
                nivel.estado.text = "En memoria";
                nivel.estado.color = OroClaro;
                nivel.requisito.text = "JB The Voice\nCarta de respeto";

                Button botonMemorial = nivel.boton;
                botonMemorial.navigation = Enlaces(izquierda: anterior, abajo: i < niveles.Length / 2 ? botonVolver : botonProgreso);
                if (anterior != null)
                {
                    Navigation navegacion = anterior.navigation;
                    navegacion.selectOnRight = botonMemorial;
                    anterior.navigation = navegacion;
                }
                primero ??= botonMemorial;
                anterior = botonMemorial;
                continue;
            }

            bool existe = Application.CanStreamedLevelBeLoaded(nivel.escena);
            bool desbloqueado = ProgresoJuego.NivelDesbloqueado(i);
            bool completado = ProgresoJuego.NivelCompletado(i);
            bool disponible = existe && ProgresoJuego.PuedeJugarNivel(i);
            bool bloqueado = existe && !desbloqueado && !completado;
            nivel.boton.interactable = disponible;
            nivel.boton.GetComponent<Image>().raycastTarget = disponible;
            nivel.selloCandado.SetActive(bloqueado && candado != null);
            nivel.imagenEscenario.color = nivel.escenario == null && nivel.ilustracion == null ? EstiloTorneo.Azul :
                disponible ? Color.white : new Color32(181, 189, 203, 255);
            nivel.imagenRetrato.color = disponible ? Color.white : new Color32(210, 217, 227, 255);
            nivel.estado.text = completado
                ? (ProgresoJuego.JefeDerrotado(i) ? "COMPLETADO" : "FASE 1 SUPERADA")
                : bloqueado ? "Bloqueado" : existe ? "Disponible" : "Por estrenar";
            nivel.estado.color = bloqueado ? OroClaro : !existe && !completado ? EstiloTorneo.Foco : Estado;
            nivel.requisito.text = completado && !disponible ? "Reinicia el progreso\npara repetir" : bloqueado
                ? (i == 1 ? "Derrota a Renato" : "Derrota a Renato\ny Padre Pasta") : "";
            if (pruebas && disponible)
            {
                nivel.estado.text = "Disponible (Pruebas)";
                nivel.requisito.text = "Progreso guardado intacto";
            }

            if (!disponible)
            {
                nivel.boton.navigation = new Navigation { mode = Navigation.Mode.None };
                continue;
            }

            Button boton = nivel.boton;
            boton.navigation = Enlaces(izquierda: anterior, abajo: i < niveles.Length / 2 ? botonVolver : botonProgreso);
            if (anterior != null)
            {
                Navigation navegacion = anterior.navigation;
                navegacion.selectOnRight = boton;
                anterior.navigation = navegacion;
            }
            primero ??= boton;
            anterior = boton;
        }
        botonVolver.navigation = Enlaces(arriba: primero, derecha: botonProgreso);
        botonProgreso.navigation = Enlaces(arriba: anterior, izquierda: botonVolver);
        if (mostrarBotonesPruebas)
        {
            Button accionPruebas = pruebas ? botonRestaurarProgresion : botonDesbloquearPruebas;
            foreach (var nivel in niveles)
            {
                if (!nivel.boton.interactable) continue;
                var enlaces = nivel.boton.navigation;
                enlaces.selectOnDown = accionPruebas;
                nivel.boton.navigation = enlaces;
            }
            botonVolver.navigation = Enlaces(arriba: primero, derecha: accionPruebas);
            accionPruebas.navigation = Enlaces(arriba: primero, izquierda: botonVolver,
                derecha: pruebas ? botonVolver : botonProgreso, abajo: botonVolver);
            botonProgreso.navigation = pruebas ? new Navigation { mode = Navigation.Mode.None } :
                Enlaces(arriba: anterior, izquierda: accionPruebas);
            (pruebas ? botonDesbloquearPruebas : botonRestaurarProgresion).navigation =
                new Navigation { mode = Navigation.Mode.None };
        }
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject((primero ?? botonVolver).gameObject);
    }

    private static bool EsConmemoracion(NivelEntrada nivel) =>
        nivel != null && (nivel.escena == "Level4_JBL" ||
        (!string.IsNullOrEmpty(nivel.nombre) && nivel.nombre.IndexOf("JBL", StringComparison.OrdinalIgnoreCase) >= 0));

    private void ComponerCartaConmemorativa(Transform raiz, AreaSeguraCombate area, TMP_FontAsset fuenteReserva)
    {
        TMP_FontAsset fuente = fuenteTexto != null ? fuenteTexto : fuenteReserva;
        var velo = EstiloTorneo.Imagen(raiz, "Carta conmemorativa", new Color32(6, 9, 15, 236), 0, 0, 1, 1);
        velo.raycastTarget = true;

        var contenedor = EstiloTorneo.Caja(velo.transform, "Contenedor de carta");
        EstiloTorneo.Anclar(contenedor, new Vector2(.5f, .5f), Vector2.zero, Formato);
        void AjustarCarta(Vector2 disponible) =>
            contenedor.localScale = Vector3.one * Mathf.Min(disponible.x / Formato.x, disponible.y / Formato.y);
        area.CambioDeTamano += AjustarCarta;
        AjustarCarta(area.Contenido.rect.size);

        var tarjeta = EstiloTorneo.Caja(contenedor, "Carta de respeto");
        EstiloTorneo.Anclar(tarjeta, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1180, 860));

        var placa = PlacaCombate.Crear(tarjeta, "Fondo de carta", new Color32(16, 23, 37, 255), EstiloTorneo.Oro, 3, 24, true);
        placa.Degradar(new Color32(22, 31, 49, 255), new Color32(11, 16, 27, 255));

        var detalle = PlacaCombate.Crear(tarjeta, "Línea superior", EstiloTorneo.Oro, Color.clear, 0, 2, true);
        EstiloTorneo.Ubicar(detalle.rectTransform, .12f, .885f, .76f, .004f);

        var encabezado = EstiloTorneo.Texto(tarjeta, "En memoria de JB The Voice", fuenteTitulo != null ? fuenteTitulo : fuente,
            52, .08f, .895f, .84f, .075f, Marfil);
        encabezado.fontStyle = fuenteTitulo != null ? FontStyles.Italic : FontStyles.Bold;

        var subtitulo = EstiloTorneo.Texto(tarjeta, "Juan Basso Silva  ·  † 3 de noviembre de 2026", fuente,
            28, .08f, .825f, .84f, .05f, OroClaro);
        subtitulo.fontStyle = FontStyles.Normal;

        const string textoCarta =
            "Queridos jugadores, comunidad y familia de Juan Basso Silva:\n\n" +
            "Al comenzar este semestre, ideamos el personaje de JBL La Voz inspirados en la figura pública de JB The Voice, cantante, compositor y creador de contenido chileno de música urbana.\n\n" +
            "Lamentamos profundamente su fallecimiento ocurrido el 3 de noviembre de 2026. Por respeto a su memoria, a su obra y a sus seres queridos, decidimos no desarrollar su nivel, ya que nuestro juego nació desde la parodia y el combate entre figuras públicas de internet.\n\n" +
            "Dejamos este espacio como una carta de respeto en su honor, recordándolo con gratitud y cariño.\n\n" +
            "Descansa en paz, JB The Voice.";

        var cuerpo = EstiloTorneo.Texto(tarjeta, textoCarta, fuente, 28, .085f, .17f, .83f, .62f, Estado);
        cuerpo.alignment = TextAlignmentOptions.TopLeft;
        cuerpo.fontStyle = FontStyles.Normal;
        cuerpo.textWrappingMode = TextWrappingModes.Normal;
        cuerpo.enableAutoSizing = true;
        cuerpo.fontSizeMin = 20;
        cuerpo.fontSizeMax = 28;
        cuerpo.lineSpacing = 8f;

        var cerrarObj = new GameObject("BotonCerrarCarta", typeof(RectTransform), typeof(Image), typeof(Button));
        cerrarObj.transform.SetParent(tarjeta, false);
        EstiloTorneo.Ubicar((RectTransform)cerrarObj.transform, .37f, .055f, .26f, .082f);
        botonCerrarCarta = cerrarObj.GetComponent<Button>();
        PrepararBorde(botonCerrarCarta, 15);
        var placaCerrar = PlacaCombate.Crear(botonCerrarCarta.transform, "Placa cerrar", EstiloTorneo.Azul, Color.clear, 0, 12);
        placaCerrar.rectTransform.offsetMin = Vector2.one * 3;
        placaCerrar.rectTransform.offsetMax = -Vector2.one * 3;
        var textoCerrar = EstiloTorneo.Texto(placaCerrar.transform, "Cerrar", fuente, 32, .13f, .04f, .8f, .92f, Marfil);
        Formatear(textoCerrar, 32, fuenteTexto != null ? FontStyles.Normal : FontStyles.Bold);
        ConfigurarRombo(botonCerrarCarta, placaCerrar, textoCerrar, 24);
        botonCerrarCarta.navigation = new Navigation { mode = Navigation.Mode.None };
        botonCerrarCarta.onClick.AddListener(CerrarCartaConmemorativa);

        cartaConmemorativa = velo.gameObject;
        cartaConmemorativa.SetActive(false);
    }

    public void AbrirCartaConmemorativa()
    {
        if (EligiendoLado || Time.frameCount == cuadroCierreLado) return;
        if (cartaConmemorativa == null) return;
        cartaConmemorativa.SetActive(true);
        if (EventSystem.current != null && botonCerrarCarta != null)
            EventSystem.current.SetSelectedGameObject(botonCerrarCarta.gameObject);
    }

    public void CerrarCartaConmemorativa()
    {
        if (cartaConmemorativa == null) return;
        cartaConmemorativa.SetActive(false);
        if (EventSystem.current != null)
        {
            Button destino = botonConmemoracion != null && botonConmemoracion.interactable ? botonConmemoracion : botonVolver;
            if (destino != null) EventSystem.current.SetSelectedGameObject(destino.gameObject);
        }
    }

    private static Navigation Enlaces(Button izquierda = null, Button derecha = null,
        Button arriba = null, Button abajo = null) => new Navigation
    {
        mode = Navigation.Mode.Explicit,
        selectOnLeft = izquierda,
        selectOnRight = derecha,
        selectOnUp = arriba,
        selectOnDown = abajo
    };
}
