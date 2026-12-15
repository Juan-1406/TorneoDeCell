using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Controles:
//   A / D o flechas      -> moverse
//   W o flecha arriba    -> saltar (otra pulsación en el aire = doble salto)
//   S o flecha abajo     -> agacharse (solo en el suelo)
//   Espacio              -> dash
//   Mouse                -> apuntar (se ajusta a 8 direcciones)
//   Shift                -> quedarse quieto mientras se apunta
[DefaultExecutionOrder(-10)]
public class PlayerMovement : MonoBehaviour
{
    [Header("Cooperativo")]
    [SerializeField] private int indiceJugador = 0;
    internal int IndiceJugador
    {
        get => indiceJugador;
        set => indiceJugador = Mathf.Clamp(value, 0, 1);
    }

    [Header("Movimiento")]
    [SerializeField] private float velocidad = 6f;
    [SerializeField, Range(.2f, .8f)] private float velocidadAgachado = .45f;

    [Header("Salto")]
    [SerializeField] private float fuerzaSalto = 10f;
    [Tooltip("Saltos adicionales permitidos en el aire. 1 = doble salto.")]
    [SerializeField, Min(0)] private int saltosAereos = 1;
    [Tooltip("Fuerza del salto en el aire en relación al salto normal.")]
    [SerializeField, Range(0.3f, 1.5f)] private float multiplicadorSaltoAereo = 0.9f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float radioSuelo = 0.2f;
    [SerializeField] private LayerMask capaSuelo;
    [SerializeField, Range(0f, .15f)] private float margenSaltoEnBorde = .08f;
    private float ultimoApoyo = float.NegativeInfinity;

    [Header("Apuntado con mouse")]
    [Tooltip("Distancia mínima del mouse al personaje para cambiar la dirección de apuntado.")]
    [SerializeField, Min(0f)] private float zonaMuertaMouse = 0.35f;

    [Header("Dash")]
    [SerializeField] private float velocidadDash = 18f;
    [SerializeField] private float duracionDash = 0.15f;
    [SerializeField] private float recargaDash = 1f;
    [SerializeField, Tooltip("Se resuelve con el suelo Ground si no se asigna. Limita el dash al área jugable.")]
    private Collider2D limitesDash;
    [SerializeField, Range(.005f, .05f)] private float separacionDash = .015f;

    internal const float AlturaAgachado = .72f;

    private Rigidbody2D rb;
    private BoxCollider2D cuerpo;
    private Vector2 tamanoDePie, centroDePie;
    private Health vida;
    private SpriteRenderer sprite;

    private float inputHorizontal;
    private float direccionMirada = 1f;
    private bool enSuelo;
    private bool haciendoDash;
    private float direccionDash;
    private bool dashDisponible = true;
    private float empujeHasta;
    private float velocidadEmpujeX;
    private int saltosAereosRestantes;
    private Vector2 apuntado = Vector2.right;
    private Camera camara;

    public float DireccionMirada => direccionMirada;
    internal bool ApuntadoFijo { get; private set; }
    internal bool HaciendoDash => haciendoDash;
    internal bool Agachado { get; private set; }
    internal bool EnSueloVisual => enSuelo && rb.linearVelocity.y - velocidadApoyo.y >= -.05f && rb.linearVelocity.y - velocidadApoyo.y <= .2f;
    internal ParlanteFlotante PlataformaActual { get; private set; }
    private Vector2 velocidadApoyo;
    // La animación lee los pasos sobre el apoyo; el Rigidbody conserva el transporte real.
    internal Vector2 VelocidadVisual => PlataformaActual != null && !haciendoDash && Time.time >= empujeHasta
        ? rb.linearVelocity - velocidadApoyo : rb.linearVelocity;
    internal float InstanteSalto { get; private set; } = float.NegativeInfinity;
    internal float InstanteDobleSalto { get; private set; } = float.NegativeInfinity;
    public Vector2 DireccionDisparo { get; private set; } = Vector2.right;
    internal float SentidoDash => direccionDash;
    internal float DuracionDash => duracionDash;
    internal float InicioDash { get; private set; } = float.NegativeInfinity;
    private float gravedadAntesDash;
    private bool invulnerableAntesDash;
    private CollisionDetectionMode2D deteccionAntesDash;
    private ContactFilter2D filtroDash;
    private readonly RaycastHit2D[] contactosDash = new RaycastHit2D[16];
    internal Vector2 DireccionParry => apuntado;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        cuerpo = GetComponent<BoxCollider2D>();
        if (cuerpo != null)
        {
            tamanoDePie = cuerpo.size;
            centroDePie = cuerpo.offset;
        }
        vida = GetComponent<Health>();
        sprite = GetComponent<SpriteRenderer>();
        saltosAereosRestantes = saltosAereos;
        filtroDash.SetLayerMask(Physics2D.GetLayerCollisionMask(gameObject.layer));
        filtroDash.useTriggers = false;
    }

    private void Start()
    {
        if (limitesDash == null && GameObject.Find("Ground") is GameObject suelo)
            limitesDash = suelo.GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (SesionJuego.EnPausa || Time.timeScale == 0f) return;
        bool ocupado = haciendoDash || Time.time < empujeHasta;
        bool abajo = !SesionJuego.SoltarEntradaDeMenu && EntradaJugador.MantenidaPara(indiceJugador, "Crouch");
        CambiarPostura(!ocupado && EnSueloVisual && abajo);
        float horizontal = EntradaJugador.MovimientoPara(indiceJugador).x;
        ApuntadoFijo = EntradaJugador.MantenidaPara(indiceJugador, "AimLock");
        inputHorizontal = ApuntadoFijo ? 0f : horizontal;

        ActualizarApuntado();

        if (ocupado) return;

        if (!SesionJuego.SoltarEntradaDeMenu && EntradaJugador.PulsadaPara(indiceJugador, "Jump")) Saltar();

        // Espacio / Círculo inicia el dash. Se ignora justo después de pulsar un botón del menú de pausa.
        if (!SesionJuego.SoltarEntradaDeMenu && EntradaJugador.PulsadaPara(indiceJugador, "Dash") && dashDisponible)
        {
            // El dash sigue la tecla de movimiento pulsada; sin tecla, va hacia donde mira el personaje.
            direccionDash = horizontal != 0f ? Mathf.Sign(horizontal) : direccionMirada;
            StartCoroutine(Dash());
        }
    }

    // Convierte la posición del mouse en una de las 8 direcciones (cada 45 grados).
    private void ActualizarApuntado()
    {
        if (!ConfiguracionCooperativo.UsarAsignacionDeDispositivos)
        {
            bool tecladoActivo = Keyboard.current != null && Keyboard.current.anyKey.isPressed;
            bool ratonActivo = Mouse.current != null &&
                (Mouse.current.leftButton.isPressed || Mouse.current.rightButton.isPressed ||
                 Mouse.current.delta.ReadValue().sqrMagnitude > .5f);
            if (tecladoActivo || ratonActivo) EntradaJugador.ForzarModoTeclado();
        }

        if (ConfiguracionCooperativo.UsaMandoJugador(indiceJugador))
        {
            Vector2 mirada = EntradaJugador.MiradaPara(indiceJugador);
            if (mirada.sqrMagnitude >= .04f) apuntado = AjustarDireccion(mirada);
            else if (!ApuntadoFijo && Mathf.Abs(inputHorizontal) > .15f)
                apuntado = Vector2.right * Mathf.Sign(inputHorizontal);
        }
        else if (ConfiguracionCooperativo.UsaTeclado(indiceJugador))
        {
            if (camara == null) camara = Camera.main;
            if (camara == null) return;
            Vector2 pantalla = Mouse.current != null ? Mouse.current.position.ReadValue() : EntradaJugador.Puntero;
            Vector3 mundo = camara.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y, Mathf.Abs(camara.transform.position.z)));
            Vector2 centro = sprite != null ? (Vector2)sprite.bounds.center : (Vector2)transform.position;
            Vector2 delta = (Vector2)mundo - centro;
            if (delta.sqrMagnitude >= zonaMuertaMouse * zonaMuertaMouse)
            {
                apuntado = AjustarDireccion(delta);
            }
        }

        // El personaje mira hacia el lado del mouse; apuntando recto arriba o abajo conserva su lado.
        if (apuntado.x != 0f) direccionMirada = Mathf.Sign(apuntado.x);

        // Agachado solo dispara de frente.
        DireccionDisparo = Agachado ? new Vector2(direccionMirada, 0f) : apuntado;
    }

    private static Vector2 AjustarDireccion(Vector2 direccion)
    {
        float angulo = Mathf.Round(Mathf.Atan2(direccion.y, direccion.x) * Mathf.Rad2Deg / 45f) * 45f * Mathf.Deg2Rad;
        return new Vector2(Mathf.Round(Mathf.Cos(angulo)), Mathf.Round(Mathf.Sin(angulo)));
    }

    internal float AlturaVulnerableDePie => tamanoDePie.y * Mathf.Abs(transform.lossyScale.y);
    internal float AlturaVulnerableAgachado => AlturaVulnerableDePie * AlturaAgachado;
    internal float AlturaPies => cuerpo.bounds.min.y;

    private void Saltar()
    {
        float fuerza;
        bool esDobleSalto = false;
        if (enSuelo || Time.time - ultimoApoyo <= margenSaltoEnBorde)
        {
            fuerza = fuerzaSalto;
            enSuelo = false;
            ultimoApoyo = float.NegativeInfinity;
        }
        else if (saltosAereosRestantes > 0)
        {
            saltosAereosRestantes--;
            fuerza = fuerzaSalto * multiplicadorSaltoAereo;
            esDobleSalto = true;
            if (saltosAereosRestantes == saltosAereos - 1) InstanteDobleSalto = Time.time;
        }
        else return;

        BancoAudioTorneo.Reproducir(esDobleSalto ? BancoAudioTorneo.DobleSalto : BancoAudioTorneo.Salto, .34f);
        CambiarPostura(false);
        PlataformaActual = null;
        velocidadApoyo = Vector2.zero;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, fuerza);
        InstanteSalto = Time.time;
    }

    private void FixedUpdate()
    {
        Collider2D suelo = Physics2D.OverlapCircle(groundCheck.position, radioSuelo, capaSuelo);
        ParlanteFlotante apoyo = suelo != null ? suelo.GetComponent<ParlanteFlotante>() : null;
        Vector2 transporte = apoyo != null ? apoyo.Velocidad : Vector2.zero;
        bool continuaApoyo = apoyo != null && PlataformaActual == apoyo;
        enSuelo = suelo != null;
        if (enSuelo && suelo.usedByEffector && apoyo != null)
            enSuelo = groundCheck.position.y >= suelo.bounds.max.y - .07f;

        // Al tocar el suelo (sin estar subiendo) se recupera el doble salto.
        enSuelo = enSuelo && (continuaApoyo || rb.linearVelocity.y - transporte.y <= (apoyo != null ? .25f : .05f));
        PlataformaActual = enSuelo ? apoyo : null;
        velocidadApoyo = enSuelo ? transporte : Vector2.zero;
        if (enSuelo)
        {
            ultimoApoyo = Time.time;
            saltosAereosRestantes = saltosAereos;
        }

        if (haciendoDash)
        {
            AplicarPasoDash();
            return;
        }

        if (Time.time < empujeHasta)
        {
            rb.linearVelocity = new Vector2(velocidadEmpujeX, rb.linearVelocity.y);
            return;
        }

        rb.linearVelocity = new Vector2(inputHorizontal * velocidad * (Agachado ? velocidadAgachado : 1f) + velocidadApoyo.x,
            PlataformaActual != null ? velocidadApoyo.y : rb.linearVelocity.y);
    }

    public void RecibirEmpuje(Vector2 impulso)
    {
        if (impulso == Vector2.zero) return;
        CambiarPostura(false);
        rb.linearVelocity = impulso;
        velocidadEmpujeX = impulso.x;
        empujeHasta = Time.time + 0.22f;
    }

    private IEnumerator Dash()
    {
        if (!isActiveAndEnabled || haciendoDash || !dashDisponible) yield break;
        dashDisponible = false;
        haciendoDash = true;
        if (Mathf.Abs(direccionDash) < .1f) direccionDash = direccionMirada;
        InicioDash = Time.time;
        CambiarPostura(false);
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.Dash, .38f);

        gravedadAntesDash = rb.gravityScale;
        invulnerableAntesDash = vida.Invulnerable;
        deteccionAntesDash = rb.collisionDetectionMode;
        rb.gravityScale = 0f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        vida.Invulnerable = true;

        yield return new WaitForSeconds(duracionDash);

        TerminarDash();

        yield return new WaitForSeconds(recargaDash);
        dashDisponible = true;
    }

    private void AplicarPasoDash()
    {
        Vector2 rumbo = Vector2.right * direccionDash;
        float distancia = velocidadDash * Time.fixedDeltaTime;
        int cantidad = cuerpo.Cast(rumbo, filtroDash, contactosDash, distancia + separacionDash);
        for (int i = 0; i < cantidad; i++)
        {
            var contacto = contactosDash[i];
            if (Vector2.Dot(contacto.normal, rumbo) >= -.1f) continue;
            // Las plataformas de un sentido conservan su paso lateral y desde abajo.
            if (contacto.collider.usedByEffector && contacto.collider.TryGetComponent(out PlatformEffector2D plataforma) && plataforma.useOneWay) continue;
            distancia = Mathf.Min(distancia, Mathf.Max(0f, contacto.distance - separacionDash));
        }
        if (limitesDash != null)
        {
            Bounds terreno = limitesDash.bounds, caja = cuerpo.bounds;
            float disponible = direccionDash > 0f ? terreno.max.x - caja.max.x : caja.min.x - terreno.min.x;
            distancia = Mathf.Min(distancia, Mathf.Max(0f, disponible - separacionDash));
        }
        rb.linearVelocity = rumbo * (distancia / Time.fixedDeltaTime);
    }

    private void TerminarDash()
    {
        if (!haciendoDash) return;
        haciendoDash = false;
        rb.gravityScale = gravedadAntesDash;
        rb.collisionDetectionMode = deteccionAntesDash;
        vida.Invulnerable = invulnerableAntesDash;
        rb.linearVelocity = new Vector2(inputHorizontal * velocidad, 0f);
    }

    private void CambiarPostura(bool agachado)
    {
        if (cuerpo == null || agachado == Agachado) return;

        Agachado = agachado;
        if (agachado) BancoAudioTorneo.Reproducir(BancoAudioTorneo.Agachar, .26f);
        float altura = agachado ? tamanoDePie.y * AlturaAgachado : tamanoDePie.y;
        cuerpo.size = new Vector2(tamanoDePie.x, altura);
        // Baja el centro junto con la parte superior para conservar el contacto de los pies.
        cuerpo.offset = centroDePie + Vector2.up * ((altura - tamanoDePie.y) * .5f);
    }

    private void OnDisable()
    {
        PlataformaActual = null;
        velocidadApoyo = Vector2.zero;
        ultimoApoyo = float.NegativeInfinity;
        enSuelo = false;
        StopAllCoroutines();
        TerminarDash();
        dashDisponible = true;
        CambiarPostura(false);
    }

    internal void RestaurarTrasReaparicion()
    {
        empujeHasta = 0f;
        velocidadEmpujeX = inputHorizontal = 0f;
        saltosAereosRestantes = saltosAereos;
        InstanteSalto = InstanteDobleSalto = float.NegativeInfinity;
        ApuntadoFijo = false;
    }

    internal void OrientarEntrada(float lado)
    {
        direccionMirada = lado < 0 ? -1 : 1;
        apuntado = DireccionDisparo = Vector2.right * direccionMirada;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, radioSuelo);
    }
}
