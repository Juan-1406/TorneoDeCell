using UnityEngine;
using UnityEngine.UI;

// Montaje y presentación; el daño y los avisos pertenecen al director del jefe.
public sealed partial class PresentacionPadrePredicador : MonoBehaviour
{
    private PadrePasta jefe;
    private SpriteRenderer montaje, tarde, escenario;
    private SpriteRenderer[] paginas;
    private GameObject cine;
    private CanvasGroup cineGrupo;
    private Image bandaArriba, bandaAbajo, velo;
    private CartelEntradaPredicador cartel;
    private RecursosPadrePredicador recursos;
    private SpriteRenderer[] carros, cuerdas;
    private bool seguir;
    private SpriteRenderer cajaEco, baseEco;
    private LineRenderer columnaEco;
    internal Transform Notas { get; private set; }
    internal float Avance { get; private set; }
    internal Bounds LimitesCabina => montaje.bounds;

    internal void Configurar(PadrePasta padre, RecursosPadrePredicador arte, Material material)
    {
        jefe = padre;
        recursos = arte;
        Notas = new GameObject("Notas de la procesión").transform; Notas.SetParent(transform, false);
        montaje = Imagen("Púlpito ambulante con dos cables", arte.cabina, 9, material);
        montaje.transform.localScale = Vector3.one * (3.8f / arte.cabina.bounds.size.x);
        carros = new[] { Imagen("Carro izquierdo", arte.carroIzquierdo, 11, material), Imagen("Carro derecho", arte.carroDerecho, 11, material) };
        cuerdas = new[] { Imagen("Suspensión izquierda", arte.cuerda, 8, material), Imagen("Suspensión derecha", arte.cuerda, 8, material) };
        foreach (var c in carros) c.transform.localScale = Vector3.one * (.65f / c.sprite.bounds.size.x);
        CrearMecanica(material);
        AjustarMontaje(EntradaLateral(), false);
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.name == "Playa chilena y muelle" && sr.gameObject.scene == gameObject.scene) { escenario = sr; break; }
        if (escenario != null)
        {
            tarde = Imagen("Atardecer entrando", arte.atardecer, escenario.sortingOrder + 1, escenario.sharedMaterial);
            tarde.transform.SetPositionAndRotation(escenario.transform.position, escenario.transform.rotation);
            tarde.transform.localScale = escenario.transform.lossyScale;
            tarde.color = new Color(1, 1, 1, 0);
        }
        var riel = new GameObject("Riel de la procesión").AddComponent<LineRenderer>();
        riel.transform.SetParent(transform, false); riel.sharedMaterial = material;
        riel.positionCount = 2; riel.SetPosition(0, new Vector3(-9.45f, 3.65f)); riel.SetPosition(1, new Vector3(9.55f, 3.65f));
        riel.widthMultiplier = .13f; riel.startColor = riel.endColor = new Color(.24f, .23f, .29f); riel.sortingOrder = 9;
        paginas = new SpriteRenderer[14];
        for (int i = 0; i < paginas.Length; i++)
        { paginas[i] = Imagen("Página de transición", FeedbackCombate.Punto, 35, material); paginas[i].enabled = false; }
        CrearCine();
        var parlantes = Resources.Load<RecursosPadrePastaVisuales>("PadrePastaVisuales");
        // El riel llega a la columna derecha del fondo y a este apoyo izquierdo.
        for (int lado = -1; lado <= 1; lado += 2)
            Acero("Columna izquierda de la procesión", new[] { new Vector3(-9.45f + lado * .12f, -4.15f), new Vector3(-9.45f + lado * .12f, 3.65f) }, .075f, material);
        for (float y = -4f; y < 3.4f; y += .65f)
            Acero("Arriostramiento del riel", new[] { new Vector3(-9.57f, y), new Vector3(-9.33f, y + .32f), new Vector3(-9.57f, y + .64f) }, .035f, material);
        var pieRiel = Imagen("Pie apoyado del riel", parlantes.lateral[4], 8, material);
        pieRiel.transform.position = new Vector3(-9.45f, -4.15f);
        pieRiel.transform.localScale = new Vector3(1.2f, .5f, 1);
        cajaEco = Imagen("Caja del eco anterior", parlantes.lateral[0], 10, material);
        cajaEco.transform.localScale = Vector3.one * 1.2f;
        baseEco = Imagen("Patas del eco sobre el muelle", parlantes.lateral[4], 8, material);
        baseEco.transform.localScale = new Vector3(1.2f, .5f, 1);
        columnaEco = new GameObject("Columna del eco").AddComponent<LineRenderer>();
        columnaEco.transform.SetParent(transform, false); columnaEco.sharedMaterial = material;
        columnaEco.positionCount = 2; columnaEco.widthMultiplier = .09f;
        columnaEco.startColor = columnaEco.endColor = new Color(.18f, .16f, .23f); columnaEco.sortingOrder = 7;
        OcultarEco();
    }

    private SpriteRenderer Imagen(string nombre, Sprite sprite, int orden, Material material)
    {
        var sr = new GameObject(nombre).AddComponent<SpriteRenderer>(); sr.transform.SetParent(transform, false);
        sr.sprite = sprite; sr.sharedMaterial = material; sr.sortingOrder = orden; return sr;
    }

    private void Acero(string nombre, Vector3[] puntos, float ancho, Material material)
    {
        var l = new GameObject(nombre).AddComponent<LineRenderer>(); l.transform.SetParent(transform, false);
        l.sharedMaterial = material; l.positionCount = puntos.Length; l.SetPositions(puntos);
        l.widthMultiplier = ancho; l.startColor = l.endColor = new Color(.45f, .46f, .54f); l.sortingOrder = 8;
    }

    private void CrearCine()
    {
        var hud = FindFirstObjectByType<HudCombate>();
        if (hud == null) return;
        var canvas = hud.GetComponentInParent<Canvas>();
        cine = EstiloTorneo.Caja(canvas.transform, "Transición Padre Predicador").gameObject;
        cineGrupo = cine.AddComponent<CanvasGroup>(); cineGrupo.blocksRaycasts = cineGrupo.interactable = false;
        velo = EstiloTorneo.Imagen(cine.transform, "Velo", new Color(.05f, .03f, .1f, .14f), 0, 0, 1, 1);
        bandaArriba = EstiloTorneo.Imagen(cine.transform, "Banda superior", EstiloTorneo.Tinta, 0, .92f, 1, .08f);
        bandaAbajo = EstiloTorneo.Imagen(cine.transform, "Banda inferior", EstiloTorneo.Tinta, 0, 0, 1, .08f);
        cartel = CartelEntradaPredicador.Crear(cine.transform, recursos.retrato);
    }

    internal void Transicion(float progreso)
    {
        Avance = progreso;
        float entrada = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .7f, progreso));
        AjustarMontaje(Mathf.Lerp(EntradaLateral(), PadrePasta.ParadaDerechaPredicador - .12f, entrada), false);
        if (tarde != null) tarde.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, progreso));
        for (int i = 0; i < paginas.Length; i++)
        {
            float p = Mathf.Repeat(progreso * 2f + i / 14f, 1f);
            var sr = paginas[i]; sr.enabled = progreso > .12f && progreso < .8f;
            sr.transform.position = new Vector3(6.6f + Mathf.Sin(p * 7 + i) * (1 + p), -3.3f + p * 7.5f);
            sr.transform.localScale = new Vector3(.13f + p * .1f, .19f, 1);
            sr.transform.rotation = Quaternion.Euler(0, 0, p * 300 + i * 31);
            sr.color = new Color(1, .94f, .77f, Mathf.Sin(p * Mathf.PI) * .85f);
        }
        if (cine == null) return;
        cineGrupo.alpha = Mathf.Clamp01(progreso / .1f) * (1 - Mathf.InverseLerp(.83f, 1, progreso));
        float banda = Mathf.SmoothStep(0, 1, Mathf.Clamp01(progreso / .15f));
        bandaArriba.rectTransform.localScale = bandaAbajo.rectTransform.localScale = new Vector3(1, banda, 1);
        cartel.Mostrar(progreso);
        velo.color = new Color(.05f, .03f, .1f, .16f + .22f * Mathf.Sin(progreso * Mathf.PI));
    }

    internal void TerminarTransicion()
    {
        seguir = true; Avance = 1;
        foreach (var p in paginas) p.enabled = false;
        if (escenario != null && tarde != null) { escenario.sprite = tarde.sprite; tarde.enabled = false; }
        if (cine != null) { cine.SetActive(false); Destroy(cine); }
    }

    internal void PrepararEco(Vector2 origen, Vector2 rumbo, float suelo)
    {
        cajaEco.enabled = baseEco.enabled = columnaEco.enabled = true;
        cajaEco.transform.position = origen; cajaEco.flipX = rumbo.x > 0;
        baseEco.transform.position = new Vector3(origen.x, suelo);
        columnaEco.SetPosition(0, new Vector3(origen.x, suelo + .12f)); columnaEco.SetPosition(1, origen);
    }
    internal void OcultarEco()
    { if (cajaEco != null) cajaEco.enabled = baseEco.enabled = columnaEco.enabled = false; }

    private void LateUpdate()
    {
        if (seguir && jefe != null)
        {
            AjustarMontaje(jefe.transform.position.x - .12f, jefe.GetComponent<SpriteRenderer>().flipX);
        }
        AnimarMecanica();
    }
    private float EntradaLateral() => Camera.main != null ? Camera.main.transform.position.x + Camera.main.orthographicSize * Camera.main.aspect + 3f : 13f;
    private void AjustarMontaje(float x, bool reflejado)
    {
        montaje.transform.position = new Vector3(x, .5f); montaje.flipX = reflejado;
        for (int i = 0; i < 2; i++)
        {
            float dx = i == 0 ? (reflejado ? -1.31f : -1.2f) : (reflejado ? 1.2f : 1.31f);
            carros[i].transform.position = new Vector3(x + dx, 3.65f);
            cuerdas[i].transform.position = new Vector3(x + dx, 1.94f);
            cuerdas[i].transform.localScale = new Vector3(.085f / recursos.cuerda.bounds.size.x, 1.43f / recursos.cuerda.bounds.size.y, 1);
        }
    }
    private void OnDestroy() { if (cine != null) Destroy(cine); }
}
