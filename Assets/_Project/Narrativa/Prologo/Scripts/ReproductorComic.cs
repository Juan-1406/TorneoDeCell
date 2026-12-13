using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public sealed class ReproductorComic : MonoBehaviour
{
    public int PaginaActual { get; private set; }
    public int VinetaActual { get; private set; }
    public int VinetasVisibles => regiones.Count;
    public bool EnCurso { get; private set; }
    public bool Completado { get; private set; }
    public RectTransform Marco => marco;
    private ComicNarrativo comic;
    private bool guardarVisto;
    private RectTransform marco, area, botonSaltar;
    private TMP_Text indicador, progreso;
    private readonly List<RegionComic> regiones = new List<RegionComic>();
    private float reveladaDesde, lecturaHasta;
    private bool esperarSoltar;
    private int cuadroApertura, ultimoAvance = -1;
    private EventSystem eventos;
    private GameObject seleccionAnterior;
    private AudioSource sonido;
    private Transform propietario;

    public static ReproductorComic Crear(Transform propietario)
    {
        var go = new GameObject("Cómic narrativo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, propietario.gameObject.scene);
        var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 28000;
        var escala = go.GetComponent<CanvasScaler>(); escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720); escala.matchWidthOrHeight = .5f;
        var lector = go.AddComponent<ReproductorComic>(); lector.propietario = propietario;
        return lector;
    }

    public IEnumerator Reproducir(ComicNarrativo datos, bool recordar = true)
    {
        if (EnCurso) yield break;
        if (datos == null || !datos.Valido)
        {
            Debug.LogWarning("El cómic no tiene todas sus páginas o regiones configuradas.", this);
            Destroy(gameObject); yield break;
        }
        comic = datos; guardarVisto = recordar; Completado = false; EnCurso = true;
        cuadroApertura = Time.frameCount; esperarSoltar = true;
        eventos = EventSystem.current;
        if (eventos != null) { seleccionAnterior = eventos.currentSelectedGameObject; eventos.SetSelectedGameObject(null); }
        Construir(); MostrarPagina(0);
        try { while (EnCurso) yield return null; }
        finally { LiberarFoco(); if (this != null) Destroy(gameObject); }
    }

    private void Construir()
    {
        var raiz = (RectTransform)transform;
        var negro = EstiloTorneo.Imagen(raiz, "Fondo negro y bloqueo del menú", Color.black, 0, 0, 1, 1);
        negro.raycastTarget = true;
        area = EstiloTorneo.Caja(raiz, "Área de lectura"); area.offsetMin = new Vector2(0, 46);
        marco = EstiloTorneo.Caja(area, "Página con aspecto original");
        marco.anchorMin = marco.anchorMax = marco.pivot = new Vector2(.5f, .5f);
        var footer = EstiloTorneo.Caja(raiz, "Controles del cómic");
        footer.anchorMin = Vector2.zero; footer.anchorMax = new Vector2(1, 0); footer.pivot = new Vector2(.5f, 0);
        footer.sizeDelta = new Vector2(0, 46);
        TMP_FontAsset fuente = TMP_Settings.defaultFontAsset;
        var estilo = GetComponentInParent<MenuAfiche>();
        if (estilo != null)
        {
            var textoMenu = estilo.GetComponentInChildren<TMP_Text>(true);
            if (textoMenu != null && textoMenu.font != null) fuente = textoMenu.font;
        }
        indicador = EstiloTorneo.Texto(footer, "Enter / Clic — Continuar", fuente, 20, .025f, .10f, .48f, .80f, EstiloTorneo.Papel);
        indicador.alignment = TextAlignmentOptions.MidlineLeft;
        progreso = EstiloTorneo.Texto(footer, "", fuente, 18, .49f, .10f, .20f, .80f, EstiloTorneo.Acero);
        var imagen = EstiloTorneo.Imagen(footer, "Saltar prólogo", EstiloTorneo.Azul, .72f, .12f, .255f, .76f);
        imagen.raycastTarget = true; botonSaltar = imagen.rectTransform;
        var boton = imagen.gameObject.AddComponent<Button>(); boton.targetGraphic = imagen;
        boton.navigation = new Navigation { mode = Navigation.Mode.None };
        boton.onClick.AddListener(Saltar);
        EstiloTorneo.Texto(imagen.transform, "Esc · Saltar prólogo", fuente, 18, .025f, .05f, .95f, .90f, EstiloTorneo.Papel);
        sonido = gameObject.AddComponent<AudioSource>(); sonido.playOnAwake = false; sonido.spatialBlend = 0;
    }
    private void MostrarPagina(int numero)
    {
        foreach (var region in regiones) { region.gameObject.SetActive(false); Destroy(region.gameObject); }
        regiones.Clear(); PaginaActual = numero; VinetaActual = -1;
        AjustarAspecto(); Revelar();
    }
    private void Revelar()
    {
        foreach (var previa in regiones) previa.color = Color.white;
        VinetaActual++;
        var pagina = comic.paginas[PaginaActual]; var vineta = pagina.vinetas[VinetaActual];
        var regionObjeto = EstiloTorneo.Caja(marco, vineta.nombre);
        var region = regionObjeto.gameObject.AddComponent<RegionComic>();
        region.Configurar(pagina.imagen, vineta.region);
        region.color = new Color(1, 1, 1, comic.fundido > 0 ? 0 : 1);
        regiones.Add(region);
        reveladaDesde = Time.unscaledTime;
        lecturaHasta = reveladaDesde + Mathf.Max(.1f, vineta.segundos);
        progreso.text = $"{PaginaActual + 1}/{comic.paginas.Length} · {VinetaActual + 1}/{pagina.vinetas.Length}";
        if (comic.sonidoRevelar != null) sonido.PlayOneShot(comic.sonidoRevelar, comic.volumen);
    }
    public void Avanzar()
    {
        if (!EnCurso || ultimoAvance == Time.frameCount) return;
        ultimoAvance = Time.frameCount;
        if (VinetaActual + 1 < comic.paginas[PaginaActual].vinetas.Length) Revelar();
        else if (PaginaActual + 1 < comic.paginas.Length) MostrarPagina(PaginaActual + 1);
        else Terminar();
    }
    public void Saltar() { if (EnCurso) Terminar(); }
    private void Terminar()
    {
        if (!EnCurso) return;
        Completado = true; EnCurso = false;
        if (guardarVisto) comic.MarcarVisto();
        if (sonido != null) sonido.Stop();
    }
    private void Update()
    {
        if (propietario == null) { Destroy(gameObject); return; }
        if (!EnCurso) return;
        AjustarAspecto();
        if (regiones.Count > 0)
        {
            var region = regiones[regiones.Count - 1];
            region.color = new Color(1, 1, 1, comic.fundido <= 0 ? 1 : Mathf.Clamp01((Time.unscaledTime - reveladaDesde) / comic.fundido));
        }
        if (Time.frameCount <= cuadroApertura) return;
        var teclado = ConfiguracionCooperativo.TecladoHabilitado ? Keyboard.current : null;
        var raton = ConfiguracionCooperativo.TecladoHabilitado ? Mouse.current : null;
        var mando = Gamepad.current;
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame) { Saltar(); return; }
        bool mantenida = teclado != null && (teclado.enterKey.isPressed || teclado.numpadEnterKey.isPressed) ||
            raton != null && raton.leftButton.isPressed || mando != null && mando.buttonSouth.isPressed;
        if (esperarSoltar)
        {
            if (!mantenida) esperarSoltar = false;
        }
        else
        {
            bool clic = raton != null && raton.leftButton.wasPressedThisFrame &&
                !RectTransformUtility.RectangleContainsScreenPoint(botonSaltar, raton.position.ReadValue());
            bool confirmar = teclado != null && (teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame) ||
                mando != null && mando.buttonSouth.wasPressedThisFrame;
            if (clic || confirmar) { Avanzar(); return; }
        }
        if (Time.unscaledTime >= lecturaHasta) Avanzar();
    }
    private void AjustarAspecto()
    {
        if (marco == null || comic == null) return;
        Texture2D imagen = comic.paginas[PaginaActual].imagen;
        float escala = Mathf.Min(area.rect.width / imagen.width, area.rect.height / imagen.height);
        marco.sizeDelta = new Vector2(imagen.width, imagen.height) * Mathf.Max(0, escala);
        marco.anchoredPosition = Vector2.zero;
    }
    private void LiberarFoco()
    {
        EnCurso = false;
        if (eventos != null && EventSystem.current == eventos)
        {
            var seleccion = seleccionAnterior != null ? seleccionAnterior.GetComponent<Selectable>() : null;
            eventos.SetSelectedGameObject(seleccion != null && seleccion.IsActive() && seleccion.IsInteractable() ? seleccionAnterior : null);
        }
        eventos = null;
    }
    private void OnRectTransformDimensionsChange() { if (EnCurso) AjustarAspecto(); }
    private void OnDestroy() => LiberarFoco();
}
