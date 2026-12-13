using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class PresentacionRenato : MonoBehaviour
{
    [System.Serializable]
    public class PoseRenato
    {
        public Sprite sprite;
        public Vector2 origenNasal;
        public Vector2 centroVulnerable;
        public Vector2 tamanoVulnerable;
        public Sprite brazoFrente;
        public bool palmaEnSuelo;
    }
    public enum EstadoVisual { Reposo, Movimiento, Preparacion, Ataque, Recuperacion, CambioFase, Derrota }
    [SerializeField] private Health vida;
    [SerializeField] private BossController controlador;
    [SerializeField] private SeguirCamaraX movimiento;
    [SerializeField] private SpriteRenderer cuerpo;
    [SerializeField] private Animator animador;
    [SerializeField] private Transform orientacion;
    [SerializeField] private Transform reaccion;
    [SerializeField] private Transform puntoDisparo;
    [SerializeField] private SpriteRenderer sombra;
    [SerializeField] private BoxCollider2D hitbox;
    [SerializeField] private PoseRenato[] poses;
    [SerializeField, Min(0.5f)] private float escalaBase = 2f;
    [SerializeField] private bool medioCuerpo;
    [SerializeField] private float bordePrimerPlanoY = -2.376f;
    [SerializeField, Range(.2f, 1f)] private float intensidadAura = .58f;
    [Header("Temporización del manotazo")]
    [SerializeField, Range(.45f, 1.25f)] private float avisoManotazo = .7f;
    [SerializeField, Range(.3f, 1f)] private float recuperacionManotazo = .48f;
    private int versionManotazo;
    private EstadoVisual estado;
    private string animacion = "Reposo";
    private int fase, signo = 1;
    private float escala, objetivoEscala = 1f;
    private SpriteRenderer areaManotazo;
    private SpriteRenderer brazoManotazo;
    private Vector3 posicionOrientacion;
    private bool palmaAlineada;
    private bool muriendo;
    private float derrotaInicio;
    private SegundaFaseRenato segundaFase;
    private SpriteRenderer auraDorada;
    private Texture2D texturaAura;
    private float inicioAura;
    internal const float InstanteDisparoDorado = 0.48f;
    public EstadoVisual Estado => estado;
    public SpriteRenderer Cuerpo => cuerpo;
    public Animator Animador => animador;
    public int Orientacion => signo;
    public Vector2 OrigenDisparo => puntoDisparo.position;
    public float RadioVisual => 2.15f * Mathf.Max(1f, escala);
    public float AlturaVisual => 3.75f * Mathf.Max(1f, escala);
    public bool MedioCuerpo => medioCuerpo;
    public float BordePrimerPlanoY => bordePrimerPlanoY;
    public bool Visible => cuerpo != null && cuerpo.enabled;
    internal bool EnCinematica { get; private set; }
    private Sprite poseCinematica, spriteAntesCinematica;
    private Vector3 origenOrientacionCinematica, escalaOrientacionCinematica;
    private Quaternion rotacionReaccionCinematica;
    private int signoAntesCinematica;
    private float elevacionCinematica;
    private bool cuerpoAntesCinematica, sombraAntesCinematica, animadorAntesCinematica;
    private Vector2 desplazamientoCinematica;
    private float perspectivaCinematica = 1f;
    private Color tonoAntesCinematica, tonoCinematica;
    private Vector3 posicionCuerpoCinematica, escalaCuerpoCinematica;
    private Quaternion rotacionCuerpoCinematica;
    private SpriteMaskInteraction mascaraAntesCinematica;

    internal float PerspectivaActual => perspectivaCinematica;

    internal void IniciarCinematica(float objetivoX)
    {
        if (EnCinematica) return;
        RestaurarApoyoManotazo();
        origenOrientacionCinematica = orientacion.localPosition;
        escalaOrientacionCinematica = orientacion.localScale;
        rotacionReaccionCinematica = reaccion.localRotation;
        spriteAntesCinematica = cuerpo.sprite;
        posicionCuerpoCinematica = cuerpo.transform.localPosition;
        escalaCuerpoCinematica = cuerpo.transform.localScale;
        rotacionCuerpoCinematica = cuerpo.transform.localRotation;
        tonoAntesCinematica = tonoCinematica = cuerpo.color;
        mascaraAntesCinematica = cuerpo.maskInteraction;
        desplazamientoCinematica = Vector2.zero;
        perspectivaCinematica = 1f;
        cuerpoAntesCinematica = cuerpo.enabled;
        sombraAntesCinematica = sombra.enabled;
        animadorAntesCinematica = animador.enabled;
        signoAntesCinematica = signo;
        signo = objetivoX > transform.position.x ? -1 : 1;
        poseCinematica = cuerpo.sprite;
        EnCinematica = true;
        animador.enabled = false;
    }

    internal void PoseCinematica(Sprite pose, float elevacion = 0f)
    {
        if (pose != null) poseCinematica = pose;
        elevacionCinematica = elevacion;
    }

    internal void PerspectivaCinematica(float escala, float desplazamientoX, Color tono)
    {
        perspectivaCinematica = escala;
        desplazamientoCinematica.x = desplazamientoX;
        tonoCinematica = tono;
    }

    internal void MuestrearCinematica(AnimationClip clip, float tiempo)
    {
        if (!EnCinematica || clip == null) return;
        clip.SampleAnimation(cuerpo.gameObject, Mathf.Clamp(tiempo, 0f, clip.length));
        poseCinematica = cuerpo.sprite;
    }

    internal void TerminarCinematica()
    {
        if (!EnCinematica) return;
        EnCinematica = false;
        orientacion.localPosition = origenOrientacionCinematica;
        orientacion.localScale = escalaOrientacionCinematica;
        reaccion.localRotation = rotacionReaccionCinematica;
        cuerpo.sprite = spriteAntesCinematica;
        cuerpo.color = tonoAntesCinematica;
        cuerpo.maskInteraction = mascaraAntesCinematica;
        cuerpo.transform.localPosition = posicionCuerpoCinematica;
        cuerpo.transform.localRotation = rotacionCuerpoCinematica;
        cuerpo.transform.localScale = escalaCuerpoCinematica;
        perspectivaCinematica = 1f;
        desplazamientoCinematica = Vector2.zero;
        signo = signoAntesCinematica;
        animador.speed = 1f;
        Reposo();
        cuerpo.enabled = cuerpoAntesCinematica;
        sombra.enabled = sombraAntesCinematica;
        animador.enabled = animadorAntesCinematica;
    }
    public Vector2 CentroManotazo => new Vector2(transform.position.x,
        medioCuerpo ? bordePrimerPlanoY : movimiento != null ? movimiento.SueloY : transform.position.y);

    private void Awake()
    {
        escala = escalaBase;
        if (vida == null) vida = GetComponent<Health>();
        if (controlador == null) controlador = GetComponent<BossController>();
        segundaFase = GetComponent<SegundaFaseRenato>();
        if (movimiento == null) movimiento = GetComponent<SeguirCamaraX>();
        if (hitbox == null) hitbox = GetComponent<BoxCollider2D>();
        if (sombra != null && sombra.sprite == null)
        {
            var textura = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixeles = new Color[1024];
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float radio = Vector2.Distance(new Vector2(x, y), Vector2.one * 15.5f) / 15f;
                pixeles[y * 32 + x] = new Color(1, 1, 1, Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(radio)));
            }
            textura.SetPixels(pixeles); textura.Apply();
            sombra.sprite = Sprite.Create(textura, new Rect(0, 0, 32, 32), Vector2.one * 0.5f, 32f);
        }
    }
    private void OnEnable()
    {
        vida.OnDanioRecibido += ReaccionarDanio;
        vida.OnMuerte += Morir;
    }
    private void OnDisable()
    {
        if (vida != null) { vida.OnDanioRecibido -= ReaccionarDanio; vida.OnMuerte -= Morir; }
        OcultarAreaManotazo();
        if (brazoManotazo != null) brazoManotazo.enabled = false;
        RestaurarApoyoManotazo();
        ApagarAuraDorada();
        StopAllCoroutines();
    }
    private void Animar(string nombre, EstadoVisual nuevo)
    {
        estado = nuevo; animacion = nombre;
        if (animador != null) { animador.enabled = true; animador.Play(nombre, 0, 0f); }
    }
    public IEnumerator Entrada()
    {
        Animar("Entrada", EstadoVisual.CambioFase);
        yield return new WaitForSeconds(0.85f);
        Reposo();
    }
    public IEnumerator GirarHacia(float x)
    {
        int nuevo = x > transform.position.x ? -1 : 1;
        if (nuevo == signo) yield break;
        Animar("Giro", EstadoVisual.Movimiento);
        yield return new WaitForSeconds(0.12f);
        signo = nuevo;
        yield return new WaitForSeconds(0.16f);
    }
    private float inclinacion;
    internal void AnticiparTraslado(float sentido)
    {
        signo = sentido > 0f ? -1 : 1;
        if (segundaFase != null && segundaFase.CombateTransformado) ReposoDorado();
        else Animar("PrepararExterno", EstadoVisual.Preparacion);
        inclinacion = -4f;
    }
    internal void Deslizar(float sentido)
    {
        if (segundaFase != null && segundaFase.CombateTransformado)
            Animar("RenatoDoradoReposo", EstadoVisual.Movimiento);
        else Traslado();
        inclinacion = 9f;
    }
    internal void Frenar(float sentido)
    {
        inclinacion = -5f;
        if (segundaFase != null && segundaFase.CombateTransformado) ReposoDorado();
        else Recuperar();
    }
    internal void Nivelar() => inclinacion = 0f;
    public void Traslado() { objetivoEscala = 0.96f; Animar("Traslado", EstadoVisual.Movimiento); }
    public void Reposo() { objetivoEscala = 1f; Animar("Reposo", EstadoVisual.Reposo); }
    public float Preparar(BossAttack ataque)
    {
        bool abanico = ataque is AtaqueAbanico;
        objetivoEscala = abanico ? 1.14f : ataque is AtaqueRafaga ? 0.98f : 0.94f;
        Animar(abanico ? "PrepararAbanico" : ataque is AtaqueRafaga ? "PrepararRafaga" : "PrepararExterno",
            EstadoVisual.Preparacion);
        return abanico ? 0.8f : ataque is AtaqueRafaga ? 0.65f : 0.5f;
    }
    public void IniciarAtaque(BossAttack ataque)
    {
        Animar(ataque is AtaqueAbanico ? "DisparoAbanico" : ataque is AtaqueRafaga ? "DisparoRafaga" : "DisparoExterno", EstadoVisual.Ataque);
    }
    public void PulsoDisparo(bool nasal)
    {
        if (muriendo) return;
        if (nasal && estado == EstadoVisual.Ataque)
            animador.Play(animacion, 0, 0f);
        // El retroceso no desplaza la raíz ni altera la dirección del patrón.
        reaccion.localPosition = new Vector3(0.07f * signo, 0.02f, 0f);
    }
    public void Recuperar()
    {
        objetivoEscala = 1f;
        Animar("Recuperacion", EstadoVisual.Recuperacion);
    }
    public IEnumerator ManoAlSuelo(Vector2 centro, float radio, float objetivoX, System.Action impacto)
    {
        const string nombre = "Manotazo";
        // RenatoManotazo_Contacto entra en el segundo 0.70 del clip de 1.15 segundos.
        const float segundoImpacto = 0.70f;
        int estadoManotazo = Animator.StringToHash(nombre);
        int version = ++versionManotazo;
        if (!Mathf.Approximately(objetivoX, centro.x)) signo = objetivoX > centro.x ? -1 : 1;
        Vector3 posicionImpacto = new Vector3(centro.x, centro.y, transform.position.z);
        MostrarAreaManotazo(posicionImpacto, radio);
        Animar(nombre, EstadoVisual.Ataque);
        animador.speed = segundoImpacto / Mathf.Max(.45f, avisoManotazo);
        yield return null;

        bool impactoAplicado = false;
        AnimatorStateInfo cuadro = animador.GetCurrentAnimatorStateInfo(0);
        while (version == versionManotazo && cuadro.shortNameHash == estadoManotazo && !muriendo && isActiveAndEnabled)
        {
            if (!impactoAplicado)
            {
                AjustarAreaManotazo(posicionImpacto, radio);
                float avance = Mathf.Clamp01(cuadro.normalizedTime * cuadro.length / segundoImpacto);
                areaManotazo.color = new Color(1f, Mathf.Lerp(0.65f, 0.28f, avance), 0.14f,
                    Mathf.Lerp(0.72f, 1f, avance));
            }
            if (!impactoAplicado && cuadro.normalizedTime * cuadro.length >= segundoImpacto)
            {
                impactoAplicado = true;
                OcultarAreaManotazo();
                // Polvo, sonido y sacudida se emiten con la hitbox real en BossController.
                impacto();
                if (version != versionManotazo) yield break;
                animador.speed = Mathf.Max(.1f, cuadro.length - segundoImpacto) / Mathf.Max(.3f, recuperacionManotazo);
            }

            if (cuadro.normalizedTime >= 1f) break;
            yield return null;
            cuadro = animador.GetCurrentAnimatorStateInfo(0);
        }

        OcultarAreaManotazo();
        if (version == versionManotazo && !muriendo && isActiveAndEnabled) { animador.speed = 1f; Reposo(); }
    }

    private void MostrarAreaManotazo(Vector3 posicion, float radio)
    {
        if (areaManotazo == null)
        {
            var area = new GameObject("Área del manotazo");
            area.transform.SetParent(transform, false);
            areaManotazo = area.AddComponent<SpriteRenderer>();
            areaManotazo.sprite = FeedbackCombate.Aro;
            areaManotazo.sortingOrder = 24;
            areaManotazo.sortingLayerID = cuerpo.sortingLayerID;
        }
        AjustarAreaManotazo(posicion, radio);
        areaManotazo.color = new Color(1f, 0.65f, 0.14f, 0.72f);
        areaManotazo.enabled = true;
    }

    private void AjustarAreaManotazo(Vector3 posicion, float radio)
    {
        var zona = BossController.ZonaManoEnSuelo(posicion, radio);
        areaManotazo.transform.position = new Vector3(zona.center.x, zona.center.y, posicion.z);
        // El borde queda a 30 píxeles del centro de la textura de 64.
        Vector3 escalaJefe = transform.lossyScale;
        areaManotazo.transform.localScale = new Vector3(
            zona.extents.x * 64f / (30f * Mathf.Abs(escalaJefe.x)),
            zona.extents.y * 64f / (30f * Mathf.Abs(escalaJefe.y)), 1f);
    }

    public void OcultarAreaManotazo()
    {
        if (areaManotazo != null) areaManotazo.enabled = false;
    }
    internal void CancelarManotazo()
    {
        versionManotazo++;
        OcultarAreaManotazo();
        if (animador != null && animacion == "Manotazo") animador.speed = 1f;
    }

    public void EstablecerFase(int indice) { fase = Mathf.Clamp(indice, 0, 2); }
    public IEnumerator CambioFase(int indice)
    {
        EstablecerFase(indice);
        objetivoEscala = 1.08f;
        Animar("CambioFase", EstadoVisual.CambioFase);
        FeedbackCombate.Emitir(puntoDisparo, new Color(1f, 0.4f, 0.2f), 12, 2.5f, 0.08f);
        yield return new WaitForSeconds(0.85f);
        Reposo();
    }
    private void ReaccionarDanio()
    {
        // ReaccionDanioEnemigo aplica el tinte común sin desplazar ni deformar el cuerpo.
    }
    private void Morir()
    {
        if (segundaFase != null && segundaFase.ConservarAbatido) return;
        muriendo = true; derrotaInicio = Time.time;
        if (hitbox != null) hitbox.enabled = false;
        if (movimiento != null) movimiento.enabled = false;
        Animar("Derrota", EstadoVisual.Derrota);
        Destroy(gameObject, 0.7f);
    }
    private void LateUpdate()
    {
        if (EnCinematica)
        {
            // El encuadre magnifica al jefe: su escala no depende del zoom.
            cuerpo.enabled = true;
            sombra.enabled = perspectivaCinematica >= .99f;
            animador.enabled = false;
            cuerpo.sprite = poseCinematica;
            cuerpo.color = tonoCinematica;
            orientacion.localPosition = origenOrientacionCinematica + new Vector3(desplazamientoCinematica.x, elevacionCinematica, 0);
            orientacion.localScale = new Vector3(signo * Mathf.Abs(escalaOrientacionCinematica.x) * perspectivaCinematica,
                escalaOrientacionCinematica.y * perspectivaCinematica, escalaOrientacionCinematica.z);
            return;
        }
        bool visible = muriendo || (segundaFase != null && (segundaFase.DurantePresentacion || segundaFase.CombateTransformado)) ||
            (controlador != null && controlador.enabled && vida.VidaActual > 0);
        cuerpo.enabled = visible;
        sombra.enabled = visible;
        animador.enabled = visible;
        if (!visible)
        {
            if (brazoManotazo != null) brazoManotazo.enabled = false;
            RestaurarApoyoManotazo();
        }
        if (!visible || SesionJuego.EnPausa || Time.timeScale == 0f) return;
        float deseada = escalaBase * (1f + fase * 0.035f) * objetivoEscala;
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            float espacio = cam.transform.position.y + cam.orthographicSize - transform.position.y - 0.65f;
            deseada = Mathf.Min(deseada, espacio / 4.05f);
        }
        escala = Mathf.MoveTowards(escala, deseada, Time.deltaTime * 1.1f);
        orientacion.localScale = new Vector3(signo * escala, escala, 1f);
        float pose = inclinacion + (estado == EstadoVisual.Reposo ? Mathf.Sin(Time.time * 3.2f)*1.15f : 0f);
        reaccion.localRotation = Quaternion.RotateTowards(reaccion.localRotation,
            Quaternion.Euler(0, 0, pose), Time.deltaTime * 95f);
        reaccion.localPosition = Vector3.Lerp(reaccion.localPosition, Vector3.zero, 15f * Time.deltaTime);
        Color tono = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.72f), fase * 0.2f);
        cuerpo.color = tono;
        if (!muriendo && controlador != null && controlador.EscudoActivo)
            cuerpo.color = Color.Lerp(new Color(0.2f, 0.85f, 1f), Color.white, 0.2f + 0.15f * Mathf.Sin(Time.time * 14f));
        if (muriendo)
        {
            Color c = cuerpo.color; c.a = 1f - Mathf.Clamp01((Time.time - derrotaInicio) / 0.7f); cuerpo.color = c;
            sombra.color = new Color(0, 0, 0, c.a * 0.25f);
        }
        if (movimiento != null)
        {
            Vector3 p = sombra.transform.position;
            p.y = movimiento.SueloY - 0.1f; sombra.transform.position = p;
            sombra.transform.localScale = new Vector3(3.3f * escala, 0.18f, 1f);
        }
        ActualizarGeometria();
        if (auraDorada != null && auraDorada.enabled)
        {
            Bounds contorno = cuerpo.bounds;
            float pulso = 1f + .025f * Mathf.Sin(Time.time * 6f);
            auraDorada.transform.position = contorno.center + Vector3.up * 0.16f;
            auraDorada.transform.localScale = new Vector3((contorno.size.x * 1.2f + 0.65f) * pulso / 0.75f,
                (contorno.size.y * 1.15f + 0.7f) * pulso, 1f);
            auraDorada.color = new Color(1f, 1f, 1f,
                Mathf.Lerp(0.2f, intensidadAura, Mathf.Clamp01((Time.time - inicioAura) / 1.4f)));
        }
    }

    internal void Transformarse(float duracion)
    {
        objetivoEscala = 1f;
        if (auraDorada == null) CrearAuraDorada();
        inicioAura = Time.time;
        auraDorada.enabled = true;
        animador.speed = 4.4f / duracion;
        Animar("TransformacionRenato", EstadoVisual.CambioFase);
    }

    internal void ReposoDorado()
    {
        if (auraDorada == null)
        {
            CrearAuraDorada();
            inicioAura = Time.time - 1.4f;
        }
        auraDorada.enabled = true;
        animador.speed = 1f;
        Animar("RenatoDoradoReposo", EstadoVisual.Reposo);
    }

    internal void PrepararDisparoDorado(float xObjetivo)
    {
        if (!Mathf.Approximately(xObjetivo, transform.position.x))
            signo = xObjetivo > transform.position.x ? -1 : 1;
        Animar("RenatoDoradoDisparo", EstadoVisual.Ataque);
    }

    internal void GestoNasal(string clip, float blancoX)
    {
        signo = blancoX > transform.position.x ? -1 : 1;
        Animar(clip, EstadoVisual.Preparacion);
        animador.Update(0f);
    }

    internal IEnumerator EsperarSalida(string clip, float contacto, EfectosRenatoFinal presion, System.Action<float> mostrarCarga = null)
    {
        animador.Update(0f);
        var estadoDorado = animador.GetCurrentAnimatorStateInfo(0);
        float siguienteGota = 0f;
        while (estadoDorado.IsName(clip) && estadoDorado.normalizedTime * estadoDorado.length < contacto)
        {
            mostrarCarga?.Invoke(Mathf.Clamp01(estadoDorado.normalizedTime * estadoDorado.length / contacto));
            if (presion != null && Time.time >= siguienteGota)
            {
                presion.Gota(OrigenDisparo);
                siguienteGota = Time.time + .13f;
            }
            yield return null;
            estadoDorado = animador.GetCurrentAnimatorStateInfo(0);
        }
    }

    internal void PrepararMocoGigante(float xObjetivo)
    {
        if (!Mathf.Approximately(xObjetivo, transform.position.x)) signo = xObjetivo > transform.position.x ? -1 : 1;
        animador.speed = 1f;
        Animar("PrepararGigante", EstadoVisual.Preparacion);
    }
    internal void LanzarMocoGigante() => Animar("LanzarGigante", EstadoVisual.Ataque);
    internal void RepetirLanzamientoDorado()
    {
        Animar("RenatoDoradoDisparo", EstadoVisual.Ataque);
        animador.Play("RenatoDoradoDisparo", 0, .6f);
        animador.Update(0f);
    }

    internal void MostrarAbatido()
    {
        ApagarAuraDorada();
        objetivoEscala = 0.96f;
        animador.speed = 1f;
        Animar("RenatoAbatido", EstadoVisual.Derrota);
    }

    internal void ApagarAuraDorada()
    {
        if (auraDorada != null) auraDorada.enabled = false;
    }

    private void CrearAuraDorada()
    {
        const int ancho = 96, alto = 128;
        texturaAura = new Texture2D(ancho, alto, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixeles = new Color[ancho * alto];
        for (int y = 0; y < alto; y++)
        for (int x = 0; x < ancho; x++)
        {
            var p = new Vector2((x + 0.5f) * 2f / ancho - 1f, (y + 0.5f) * 2f / alto - 1f);
            float angulo = Mathf.Atan2(p.y, p.x);
            float filo = 0.81f + 0.085f * Mathf.Cos(11f * angulo) + 0.065f * Mathf.Cos(17f * angulo + 1f);
            float distancia = p.magnitude - filo;
            float llama = Mathf.Clamp01(1f - Mathf.Abs(distancia + 0.025f) * 8f);
            float relleno = distancia < 0f ? 0.24f : 0f;
            pixeles[y * ancho + x] = new Color(1f, 0.57f + 0.41f * llama, 0.045f + 0.55f * llama,
                Mathf.Max(relleno, llama));
        }
        texturaAura.SetPixels(pixeles);
        texturaAura.Apply();
        var objeto = new GameObject("Aura dorada de René");
        objeto.transform.SetParent(transform, false);
        auraDorada = objeto.AddComponent<SpriteRenderer>();
        auraDorada.sprite = Sprite.Create(texturaAura, new Rect(0, 0, ancho, alto), Vector2.one * 0.5f, alto);
        auraDorada.sharedMaterial = cuerpo.sharedMaterial;
        auraDorada.sortingLayerID = cuerpo.sortingLayerID;
        auraDorada.sortingOrder = cuerpo.sortingOrder - 1;
    }

    private void OnDestroy()
    {
        if (auraDorada != null) Destroy(auraDorada.sprite);
        if (texturaAura != null) Destroy(texturaAura);
    }
    private void FixedUpdate() { if (cuerpo != null && !EnCinematica) ActualizarGeometria(); }
    internal void SincronizarPuntoDisparo()
    {
        animador.Update(0f);
        ActualizarGeometria();
    }
    private void ActualizarGeometria()
    {
        if (poses == null || poses.Length < 9 || cuerpo.sprite == null) return;
        PoseRenato pose = null;
        foreach (var configuracion in poses)
            if (configuracion != null && configuracion.sprite == cuerpo.sprite) { pose = configuracion; break; }
        if (pose == null) return;
        ActualizarBrazoManotazo(pose);
        puntoDisparo.position = cuerpo.transform.TransformPoint(pose.origenNasal);
        // Caja vulnerable del torso, alineada con la pose, independiente de brazos y píxeles vacíos.
        Vector3 c = transform.InverseTransformPoint(cuerpo.transform.TransformPoint(pose.centroVulnerable));
        Vector3 ejeX = transform.InverseTransformVector(cuerpo.transform.TransformVector(Vector3.right * pose.tamanoVulnerable.x));
        Vector3 ejeY = transform.InverseTransformVector(cuerpo.transform.TransformVector(Vector3.up * pose.tamanoVulnerable.y));
        Vector2 tamano = new Vector2(Mathf.Abs(ejeX.x) + Mathf.Abs(ejeY.x), Mathf.Abs(ejeX.y) + Mathf.Abs(ejeY.y));
        // El torso oculto detrás del borde de la cancha no recibe impactos invisibles.
        if (medioCuerpo)
        {
            float inferior = Mathf.Max(c.y - tamano.y * 0.5f, transform.InverseTransformPoint(new Vector3(0f, bordePrimerPlanoY + 0.02f, 0f)).y);
            float superior = c.y + tamano.y * 0.5f;
            tamano.y = Mathf.Max(0.01f, superior - inferior);
            c.y = inferior + tamano.y * 0.5f;
        }
        hitbox.offset = new Vector2(c.x, c.y);
        hitbox.size = tamano;
    }

    private void ActualizarBrazoManotazo(PoseRenato pose)
    {
        if (!pose.palmaEnSuelo || !cuerpo.enabled) RestaurarApoyoManotazo();
        if (pose.brazoFrente == null || !cuerpo.enabled)
        {
            if (brazoManotazo != null) brazoManotazo.enabled = false;
            return;
        }

        if (pose.palmaEnSuelo)
        {
            // El pivote está en la palma. Ajusta el padre para dejar el Modelo bajo control del Animator.
            if (!palmaAlineada) posicionOrientacion = orientacion.localPosition;
            float piso = movimiento != null ? movimiento.SueloY - 0.25f : CentroManotazo.y;
            orientacion.position += Vector3.up * (piso - cuerpo.transform.position.y);
            palmaAlineada = true;
        }

        if (brazoManotazo == null)
        {
            var brazo = new GameObject("Brazos en primer plano");
            brazo.transform.SetParent(cuerpo.transform, false);
            brazoManotazo = brazo.AddComponent<SpriteRenderer>();
            brazoManotazo.sharedMaterial = cuerpo.sharedMaterial;
            brazoManotazo.sortingLayerID = cuerpo.sortingLayerID;
            // Dibuja la mano delante de la cancha, con el torso detrás y el jugador por delante.
            brazoManotazo.sortingOrder = cuerpo.sortingOrder + 2;
        }

        brazoManotazo.sprite = pose.brazoFrente;
        brazoManotazo.color = cuerpo.color;
        brazoManotazo.enabled = true;
    }

    private void RestaurarApoyoManotazo()
    {
        if (!palmaAlineada) return;
        orientacion.localPosition = posicionOrientacion;
        palmaAlineada = false;
    }
}

