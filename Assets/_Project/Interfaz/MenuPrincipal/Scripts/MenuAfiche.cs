using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Presentación exclusiva de MainMenu; no interviene en la lógica de combate.</summary>
public sealed class MenuAfiche : MonoBehaviour
{
    [Header("Composición aprobada · 1672 × 941")]
    [SerializeField] private RectTransform marco;
    [SerializeField] private RectTransform fondo;
    [SerializeField] private RectTransform titulo;
    [SerializeField] private RectTransform[] recortes;
    [SerializeField] private BotonAfiche jugar, salir;
    [SerializeField] private CanvasGroup entradaTitulo, entradaBotones;
    [SerializeField] private LuzAfiche[] lucesParlante;
    [SerializeField] private LuzAfiche luzCamara, luzCalle;
    [Header("Sonido original del menú")]
    [SerializeField] private AudioClip musica, seleccion, confirmar, papel;
    [SerializeField, Range(0, 1)] private float volumenMusica = .24f;
    [SerializeField] private string escenaJugar = "LevelSelect";
    [Header("Prólogo narrativo opcional")]
    [SerializeField] private ComicNarrativo prologo;

    private Vector2[] origenes;
    private CanvasGroup[] entradas;
    private Vector2 origenFondo, origenTitulo, mirada, velocidadMirada;
    private AudioSource pista, efectos;
    private float inicio, ultimoSonido = -1;
    private bool foco = true, cambiando;
    private Material materialTitulo;
    private Button verPrologo;
    public Button VerPrologo => verPrologo;
    public bool EnTransicion => cambiando;
    public BotonAfiche Jugar => jugar;
    public BotonAfiche Salir => salir;

    public void Configurar(RectTransform contenedor, RectTransform pared, RectTransform logo,
        RectTransform[] personajes, BotonAfiche botonJugar, BotonAfiche botonSalir,
        CanvasGroup logoEntrada, CanvasGroup botonesEntrada, LuzAfiche[] parlante,
        LuzAfiche camara, LuzAfiche calle, AudioClip loop, AudioClip hover, AudioClip aceptar, AudioClip rasgar)
    {
        marco = contenedor; fondo = pared; titulo = logo; recortes = personajes;
        jugar = botonJugar; salir = botonSalir; entradaTitulo = logoEntrada; entradaBotones = botonesEntrada;
        lucesParlante = parlante; luzCamara = camara; luzCalle = calle;
        musica = loop; seleccion = hover; confirmar = aceptar; papel = rasgar;
    }

    private void Awake()
    {
        Time.timeScale = 1;
        SesionJuego.Reiniciar();
        inicio = Time.unscaledTime;
        origenes = new Vector2[recortes.Length];
        entradas = new CanvasGroup[recortes.Length];
        for (int i = 0; i < recortes.Length; i++)
        {
            origenes[i] = recortes[i].anchoredPosition;
            entradas[i] = recortes[i].GetComponent<CanvasGroup>();
        }
        origenFondo = fondo.anchoredPosition;
        origenTitulo = titulo.anchoredPosition;
        var imagenTitulo = titulo.GetComponent<RawImage>();
        if (imagenTitulo.material != null)
        {
            materialTitulo = new Material(imagenTitulo.material);
            imagenTitulo.material = materialTitulo;
        }
        pista = gameObject.AddComponent<AudioSource>();
        pista.playOnAwake = false; pista.clip = musica; pista.loop = true;
        pista.volume = 0; pista.spatialBlend = 0;
        efectos = gameObject.AddComponent<AudioSource>();
        efectos.playOnAwake = false; efectos.spatialBlend = 0; efectos.volume = .42f;
        if (musica != null) pista.Play();
        if (papel != null) efectos.PlayOneShot(papel, .18f);
        CrearBotonPrologo();
        jugar.onClick.AddListener(JugarAhora);
        salir.onClick.AddListener(SalirAhora);
        ActualizarComposicion();
    }

    private void Start()
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.firstSelectedGameObject = jugar.gameObject;
            EventSystem.current.SetSelectedGameObject(jugar.gameObject);
        }
    }

    private void LateUpdate() => ActualizarComposicion();

    // También se usa al verificar otras relaciones de aspecto en el editor.
    public void ActualizarComposicion()
    {
        if (marco == null || !Application.isPlaying || origenes == null) return;
        var area = (RectTransform)marco.parent;
        float escala = Mathf.Min(area.rect.width / 1672f, area.rect.height / 941f);
        marco.localScale = Vector3.one * escala;
        float t = Time.unscaledTime - inicio;
        Vector2 objetivo = Vector2.zero;
        if (foco && Mouse.current != null && Screen.width > 0 && Screen.height > 0)
        {
            Vector2 p = Mouse.current.position.ReadValue();
            objetivo = new Vector2(Mathf.Clamp(p.x / Screen.width * 2 - 1, -1, 1),
                Mathf.Clamp(p.y / Screen.height * 2 - 1, -1, 1));
        }
        mirada = Vector2.SmoothDamp(mirada, objetivo, ref velocidadMirada, .18f, 100, Time.unscaledDeltaTime);
        fondo.anchoredPosition = origenFondo + mirada * 1.3f;
        for (int i = 0; i < recortes.Length; i++)
        {
            float entrada = Suave((t - .045f - i * .085f) / .50f);
            float fase = i * 1.73f;
            float x = Mathf.Sin(t * .48f + fase) * .8f;
            float y = Mathf.Sin(t * .79f + fase) * 1.25f;
            Vector2 paralaje = mirada * (2.4f + i * .42f);
            recortes[i].anchoredPosition = origenes[i] + new Vector2(x, y) + paralaje +
                new Vector2((i % 2 == 0 ? 14 : -14) * (1 - entrada), -19 * (1 - entrada));
            recortes[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .53f + fase) * .085f);
            entradas[i].alpha = entrada;
        }
        float entradaLogo = Suave((t - .08f) / .55f);
        entradaTitulo.alpha = entradaLogo;
        titulo.anchoredPosition = origenTitulo + new Vector2(0, (1 - entradaLogo) * 12);
        titulo.localScale = Vector3.one * Mathf.Lerp(.96f, 1, entradaLogo);
        float botones = Suave(t / .42f);
        entradaBotones.alpha = botones;
        jugar.Entrada(botones); salir.Entrada(botones);
        if (materialTitulo != null) materialTitulo.SetFloat("_Reloj", t);

        float pulso = Mathf.Exp(-Mathf.Repeat(t, 60f / 110f) * 9f);
        for (int i = 0; i < lucesParlante.Length; i++)
        {
            lucesParlante[i].color = new Color(.15f, .58f, 1f, .25f + pulso * .28f);
            lucesParlante[i].transform.localScale = Vector3.one * (1 + pulso * .12f);
        }
        if (luzCamara != null)
            luzCamara.color = new Color(1, .72f, .25f, .20f + .04f * Mathf.Sin(t * .8f));
        if (luzCalle != null)
            luzCalle.color = new Color(1, .60f, .19f, .28f + .025f * Mathf.Sin(t * .67f) + .015f * Mathf.Sin(t * 1.91f));
        if (pista != null)
        {
            float volumen = cambiando ? 0 : volumenMusica * (foco ? 1 : .25f) * Suave(t / 1.2f);
            pista.volume = Mathf.MoveTowards(pista.volume, volumen, Time.unscaledDeltaTime * .7f);
        }
    }

    private ComicNarrativo ObtenerPrologo()
    {
        if (prologo == null) prologo = Resources.Load<ComicNarrativo>("PrologoTorneoCell");
        return prologo;
    }

    // Forma parte del menú de producción, tanto en el Editor como en el juego compilado.
    private void CrearBotonPrologo()
    {
        var padre = entradaBotones != null ? entradaBotones.transform : marco;
        var imagen = EstiloTorneo.Imagen(padre, "Ver prólogo", EstiloTorneo.Azul, .082f, .055f, .25f, .055f);
        imagen.raycastTarget = true;
        var borde = imagen.gameObject.AddComponent<Outline>();
        borde.effectColor = EstiloTorneo.Oro; borde.effectDistance = new Vector2(2, -2);
        verPrologo = imagen.gameObject.AddComponent<Button>();
        verPrologo.targetGraphic = imagen;
        var colores = verPrologo.colors;
        colores.normalColor = Color.white; colores.highlightedColor = new Color(1.4f,1.4f,1.4f);
        colores.selectedColor = new Color(1.3f,1.3f,1.3f); colores.pressedColor = new Color(.7f,.7f,.7f);
        verPrologo.colors = colores;
        EstiloTorneo.Texto(imagen.transform, "VER PRÓLOGO", TMP_Settings.defaultFontAsset, 28,
            .02f, .05f, .96f, .90f, EstiloTorneo.Papel);
        verPrologo.onClick.AddListener(VerPrologoAhora);
        var eventos = imagen.gameObject.AddComponent<EventTrigger>();
        var cancelar = new EventTrigger.Entry { eventID = EventTriggerType.Cancel };
        cancelar.callback.AddListener(_ => SeleccionarSalir()); eventos.triggers.Add(cancelar);
        var entrar = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entrar.callback.AddListener(_ => {
            if (verPrologo.IsInteractable() && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(verPrologo.gameObject);
        }); eventos.triggers.Add(entrar);
        var seleccionar = new EventTrigger.Entry { eventID = EventTriggerType.Select };
        seleccionar.callback.AddListener(_ => SonarSeleccion()); eventos.triggers.Add(seleccionar);
        jugar.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = verPrologo, selectOnDown = salir };
        salir.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = jugar, selectOnDown = verPrologo };
        verPrologo.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = salir, selectOnDown = jugar };
        Interactuar(true);
    }
    private void Interactuar(bool valor)
    {
        jugar.interactable = salir.interactable = valor;
        var comic = ObtenerPrologo();
        if (verPrologo != null) verPrologo.interactable = valor && comic != null && comic.Valido;
    }
    public void VerPrologoAhora()
    {
        if (cambiando) return;
        var comic = ObtenerPrologo();
        if (comic == null || !comic.Valido) return;
        cambiando = true; Interactuar(false);
        if (confirmar != null) efectos.PlayOneShot(confirmar, .65f);
        StartCoroutine(RepetirPrologo(comic));
    }
    private IEnumerator RepetirPrologo(ComicNarrativo comic)
    {
        yield return new WaitForSecondsRealtime(.14f);
        var lector = ReproductorComic.Crear(transform);
        yield return lector.Reproducir(comic, false);
        cambiando = false; Interactuar(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(verPrologo.gameObject);
    }

    public void SonarSeleccion()
    {
        if (cambiando || Time.unscaledTime - inicio < .4f || Time.unscaledTime - ultimoSonido < .07f) return;
        ultimoSonido = Time.unscaledTime;
        if (efectos != null && seleccion != null) efectos.PlayOneShot(seleccion, .38f);
    }

    public void SeleccionarSalir()
    {
        if (!cambiando && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(salir.gameObject);
    }

    public void JugarAhora()
    {
        if (!Bloquear(jugar)) return;
        StartCoroutine(EntrarAlTorneo());
    }
    public void SalirAhora()
    {
        if (!Bloquear(salir)) return;
        StartCoroutine(Cerrar());
    }
    private bool Bloquear(BotonAfiche elegido)
    {
        if (cambiando) return false;
        cambiando = true;
        elegido.ConfirmarVisual();
        Interactuar(false);
        if (confirmar != null) efectos.PlayOneShot(confirmar, .65f);
        return true;
    }
    #if UNITY_EDITOR
    [ContextMenu("Prólogo/Reproducir de prueba sin cambiar el guardado")]
    public void ProbarPrologo()
    {
        if (!Application.isPlaying || !Bloquear(jugar)) return;
        StartCoroutine(EntrarAlTorneo(true));
    }
    #endif
    private IEnumerator EntrarAlTorneo(bool prueba = false)
    {
        yield return new WaitForSecondsRealtime(.14f);
        var comic = ObtenerPrologo();
        if (comic != null && (prueba || comic.DebeReproducir) && comic.Valido)
        {
            var lector = ReproductorComic.Crear(transform);
            yield return lector.Reproducir(comic, !prueba);
        }
        if (papel != null) efectos.PlayOneShot(papel, .5f);
        TransicionPapelAfiche.Cargar(escenaJugar);
    }
    private IEnumerator Cerrar()
    {
        yield return new WaitForSecondsRealtime(.26f);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
    private static float Suave(float x) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(x));
    private void OnApplicationFocus(bool valor) => foco = valor;
    private void OnDestroy()
    {
        if (jugar != null) jugar.onClick.RemoveListener(JugarAhora);
        if (salir != null) salir.onClick.RemoveListener(SalirAhora);
        if (verPrologo != null) verPrologo.onClick.RemoveListener(VerPrologoAhora);
        if (materialTitulo != null)
        {
            if (Application.isPlaying) Destroy(materialTitulo);
            else DestroyImmediate(materialTitulo);
        }
    }
}
