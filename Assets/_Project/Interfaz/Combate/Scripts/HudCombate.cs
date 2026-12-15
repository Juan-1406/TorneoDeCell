using TMPro;
using UnityEngine;

public sealed class HudCombate : MonoBehaviour
{
    [SerializeField] private HealthBarUI barraJugador;
    [SerializeField] private HealthBarUI barraJefe;
    [SerializeField] private TMP_Text vidas;
    [SerializeField] private TMP_Text oleadas;
    [SerializeField] private TMP_Text recompensas;
    [SerializeField] private string nombreJefe;
    [SerializeField] private Sprite retratoJugador;
    [SerializeField] private Sprite retratoJefe;
    [SerializeField] private Texture muroAfiche;
    private PadrePasta padre;
    private TMP_Text controles;
    private HealthBarUI barraJugador2;
    private RectTransform contenidoArea;
    private RectTransform equipoCooperativo;
    private readonly Vector3[] esquinasObstaculo = new Vector3[4];
    internal bool ControlesVisibles
    {
        get => controles != null && controles.gameObject.activeSelf;
        set { if (controles != null) controles.gameObject.SetActive(value); }
    }

    internal Sprite RetratoJugador => retratoJugador;
    internal Sprite RetratoJefe => barraJefe.RetratoActual != null ? barraJefe.RetratoActual : retratoJefe;
    internal Texture Muro => muroAfiche;
    internal RectTransform Contenido => contenidoArea;
    internal TMP_FontAsset Fuente => vidas.font;
    internal float YDetalleJefe { get; private set; } = -156f;
    internal event System.Action DistribucionCambiada;

    // Mueve únicamente al enemigo; las posiciones y el tamaño del HUD permanecen intactos.
    internal Vector2 EvitarHudConEnemigo(Vector2 punto, Vector2 semitamano)
    {
        var camara = Camera.main;
        if (camara == null || !camara.orthographic) return punto;
        Vector3 pantalla = camara.WorldToScreenPoint(punto);
        float escala = camara.pixelHeight / (camara.orthographicSize * 2);
        Vector2 margen = semitamano * escala + Vector2.one * 12;
        Rect vista = camara.pixelRect;
        pantalla.x = Mathf.Clamp(pantalla.x, vista.xMin + margen.x, vista.xMax - margen.x);
        pantalla.y = Mathf.Clamp(pantalla.y, vista.yMin + margen.y, vista.yMax - margen.y);
        var canvas = GetComponentInParent<Canvas>();
        var camaraUi = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        void Evitar(RectTransform rect)
        {
            if (rect == null || !rect.gameObject.activeInHierarchy) return;
            rect.GetWorldCorners(esquinasObstaculo);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camaraUi, esquinasObstaculo[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(camaraUi, esquinasObstaculo[2]);
            var obstaculo = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            var enemigo = new Rect(pantalla.x - margen.x, pantalla.y - margen.y, margen.x * 2, margen.y * 2);
            if (enemigo.Overlaps(obstaculo)) pantalla.y = Mathf.Min(pantalla.y, obstaculo.yMin - margen.y);
        }
        for (int i = 0; i < 2; i++)
        {
            if (equipoCooperativo != null) Evitar(equipoCooperativo);
            else if (barraJugador != null) Evitar((RectTransform)barraJugador.transform);
            if (barraJefe != null) Evitar((RectTransform)barraJefe.transform);
            if (oleadas != null) Evitar(oleadas.transform.parent as RectTransform);
            if (recompensas != null) Evitar(recompensas.transform.parent as RectTransform);
        }
        return camara.ScreenToWorldPoint(pantalla);
    }

    private void Awake()
    {
        var area = AreaSeguraCombate.Crear(transform, "HUD del combate");
        contenidoArea = area.Contenido;
        area.transform.SetAsFirstSibling();
        TMP_FontAsset fuente = vidas.font;
        barraJugador.Componer(area.Contenido, IdentidadJugadores.Principal, retratoJugador, fuente, vidas);
        barraJefe.Componer(area.Contenido, nombreJefe, retratoJefe, fuente, null);
        if (oleadas == null)
        {
            padre = FindFirstObjectByType<PadrePasta>();
            if (padre != null)
            {
                oleadas = EstiloTorneo.Texto(area.Contenido, "Aviso de Padre Pasta", fuente, 28, 0, 0, 1, 1, EstiloTorneo.Papel);
                padre.AvisoPatron += MostrarPatron;
            }
        }
        PrepararAviso(oleadas, area.Contenido);
        PrepararAviso(recompensas, area.Contenido);
        controles = EstiloTorneo.Texto(area.Contenido, "Controles de combate", fuente, 26, .02f, .01f, .96f, .06f, EstiloTorneo.Papel);
        controles.outlineWidth = .25f;
        controles.outlineColor = EstiloTorneo.Tinta;
        controles.gameObject.AddComponent<IndicacionesControl>().Configurar(
            "A/D: mover · W: salto · S: agacharse · Espacio: dash\nClic: disparar · Clic derecho/Q: parry · Esc: pausa",
            "Stick izq.: mover · {Aceptar}: salto · {Volver}: agacharse · {Dash}: dash\n{Ataque}: disparar · {Parry}: parry · Stick der.: apuntar · {Pausa}: pausa");
        controles.gameObject.SetActive(false);
        area.CambioDeTamano += Distribuir;
        Distribuir(area.Contenido.rect.size);
    }

    private void MostrarPatron(string mensaje) => MostrarIndicador(oleadas, mensaje);
    private void OnDestroy() { if (padre != null) padre.AvisoPatron -= MostrarPatron; }

    private void PrepararAviso(TMP_Text aviso, RectTransform padre)
    {
        if (aviso == null) return;
        string nombre = aviso == oleadas ? "Panel de oleada" : "Panel de recompensa";
        var fondo = PlacaCombate.Crear(padre, nombre, EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 13);
        EstiloTorneo.Imagen(fondo.transform, "Acento", EstiloTorneo.Oro, .018f, .19f, .009f, .62f);
        aviso.rectTransform.SetParent(fondo.transform, false);
        EstiloTorneo.Ubicar(aviso.rectTransform, .055f, .04f, .91f, .92f);
        aviso.alignment = TextAlignmentOptions.MidlineLeft;
        aviso.color = EstiloTorneo.Papel;
        aviso.richText = true;
        aviso.text = "";
        fondo.gameObject.SetActive(false);
        aviso.raycastTarget = false;
        aviso.enableAutoSizing = true;
        aviso.fontSizeMin = 24f;
        aviso.fontSizeMax = 28f;
    }

    internal static void MostrarIndicador(TMP_Text texto, string mensaje)
    {
        if (texto == null) return;
        texto.text = mensaje;
        var fondo = texto.transform.parent;
        if (fondo != null && fondo.TryGetComponent<PlacaCombate>(out _))
            fondo.gameObject.SetActive(!string.IsNullOrEmpty(mensaje));
    }

    private void Distribuir(Vector2 tamano)
    {
        const float margen = 30f;
        float disponible = tamano.x - 2 * margen - 20f;
        if (disponible <= 0) return;
        float anchoJugador = Mathf.Min(476f, disponible * .445f);
        float anchoJefe = Mathf.Min(582f, disponible - anchoJugador);
        if (equipoCooperativo != null)
            EstiloTorneo.Anclar(equipoCooperativo, new Vector2(0, 1),
                new Vector2(margen, -24), new Vector2(anchoJugador, 208));
        else
            EstiloTorneo.Anclar((RectTransform)barraJugador.transform, new Vector2(0, 1),
                new Vector2(margen, -24), new Vector2(anchoJugador, 124));
        EstiloTorneo.Anclar((RectTransform)barraJefe.transform, Vector2.one,
            new Vector2(-margen, -24), new Vector2(anchoJefe, 124));

        // En pantallas estrechas, los avisos de oleada tienen una fila propia.
        float huecoCentral = tamano.x - 2 * (margen + Mathf.Max(anchoJugador, anchoJefe) + 12);
        bool estrecho = huecoCentral < 465;
        float y = estrecho ? (barraJugador2 != null ? -248f : -158f) : -24f;
        YDetalleJefe = estrecho ? y - 192f : -156f;
        float anchoAviso = Mathf.Min(590f, estrecho ? disponible : huecoCentral);
        var arriba = new Vector2(.5f, 1f);
        if (oleadas != null)
            EstiloTorneo.Anclar((RectTransform)oleadas.transform.parent, arriba, new Vector2(0, y), new Vector2(anchoAviso, 96));
        if (recompensas != null)
            EstiloTorneo.Anclar((RectTransform)recompensas.transform.parent, arriba, new Vector2(0, y - 102), new Vector2(anchoAviso, 74));
        DistribucionCambiada?.Invoke();
    }

    internal void ActivarModoCooperativo(Health vidaMateo2)
    {
        if (barraJugador == null || vidaMateo2 == null || barraJugador2 != null) return;
        equipoCooperativo = PlacaCombate.Crear(contenidoArea, "Salud del equipo", EstiloTorneo.Tinta, EstiloTorneo.Acero, 2, 16).rectTransform;
        vidas.rectTransform.SetParent(equipoCooperativo, false);
        var copia = Instantiate(barraJugador.gameObject, equipoCooperativo);
        copia.name = "Barra " + IdentidadJugadores.Cooperativo;
        barraJugador2 = copia.GetComponent<HealthBarUI>();
        barraJugador2.ConfigurarJugador2(vidaMateo2, equipoCooperativo, retratoJugador, vidas.font);
        barraJugador.transform.SetParent(equipoCooperativo, false);
        EstiloTorneo.Ubicar((RectTransform)barraJugador.transform, .0125f, .509615f, .975f, .461538f);
        EstiloTorneo.Ubicar((RectTransform)barraJugador2.transform, .0125f, .028846f, .975f, .461538f);
        var vidasLucas = EstiloTorneo.Texto(equipoCooperativo, "Vidas extra de Lucas", vidas.font, 30, 0, 0, 1, 1, EstiloTorneo.Oro);
        barraJugador.CompactarParaCooperativo(vidas); barraJugador2.CompactarParaCooperativo(vidasLucas);
        MostrarVidasExtra(SesionJuego.VidasExtra);
        Distribuir(contenidoArea.rect.size);
    }

    internal void MostrarVidasExtra(int cantidad)
    {
        if (vidas == null) return;
        if (equipoCooperativo != null)
        {
            barraJugador.MostrarVidasPropias(cantidad);
            barraJugador2.MostrarVidasPropias(SesionJuego.VidasExtraLucas);
        }
        else vidas.text = "Vidas extra: " + cantidad;
    }
}
