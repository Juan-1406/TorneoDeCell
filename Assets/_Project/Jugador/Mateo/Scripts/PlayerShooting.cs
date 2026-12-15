using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(100)]
public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private GameObject balaPrefab;
    [SerializeField] private float cadencia = 0.2f;

    internal static bool EntradaDisparoActiva => EntradaJugador.Mantenida("Attack");
    private int IndiceJugador => movimiento != null ? movimiento.IndiceJugador : 0;
    private bool EntradaDisparoPropia => EntradaJugador.MantenidaPara(IndiceJugador, "Attack");

    private PlayerMovement movimiento;
    private MateoSpriteAnimator visual;
    private float siguienteDisparo;
    private float mejoraRestante;
    private float multiplicadorCadencia = 1f;
    public bool SuspenderMejora { get; set; }
    internal bool BloqueadoPorDialogo { get; set; }
    public event System.Action CambioDuracionMejora;
    internal event System.Action<Bullet, Vector3> DisparoCreado;
    private bool entradaPermitida;

    private void ActualizarDuracion(float segundos)
    {
        int anterior = Mathf.CeilToInt(mejoraRestante);
        mejoraRestante = segundos;
        if (Mathf.CeilToInt(segundos) != anterior) CambioDuracionMejora?.Invoke();
    }

    public float SegundosMejora => mejoraRestante;
    public float CadenciaActual => cadencia * (mejoraRestante > 0f ? multiplicadorCadencia : 1f);

    public void LimpiarMejora()
    {
        ActualizarDuracion(0f);
        multiplicadorCadencia = 1f;
    }

    private void OnDisable()
    {
        entradaPermitida = false;
        LimpiarMejora();
    }

    public void MejorarCadenciaTemporal(float multiplicador, float duracion)
    {
        if (multiplicador <= 0f || multiplicador >= 1f || duracion <= 0f) return;

        multiplicadorCadencia = mejoraRestante > 0f
            ? Mathf.Min(multiplicadorCadencia, multiplicador) : multiplicador;
        ActualizarDuracion(Mathf.Max(mejoraRestante, duracion));
        siguienteDisparo = Mathf.Min(siguienteDisparo, Time.time + cadencia * multiplicadorCadencia);
    }

    private void Awake()
    {
        movimiento = GetComponent<PlayerMovement>();
        visual = GetComponent<MateoSpriteAnimator>();
    }

    private void Update()
    {
        entradaPermitida = false;
        if (SesionJuego.EnPausa || Time.timeScale == 0f || BloqueadoPorDialogo || DialogoRenato.ConsumioClic) return;
        if (SesionJuego.SoltarEntradaDeMenu)
        {
            if (EntradaJugador.BotonCombateMantenidoPara(IndiceJugador)) return;
            SesionJuego.SoltarEntradaDeMenu = false;
            return;
        }
        if (!SuspenderMejora && mejoraRestante > 0f) ActualizarDuracion(Mathf.Max(0f, mejoraRestante - Time.deltaTime));
        entradaPermitida = true;
    }

    // La pose y la boca del arma se resuelven primero. Un solo disparo por plazo,
    // sin recuperar disparos atrasados al terminar un dash o una pausa.
    private void LateUpdate()
    {
        if (!entradaPermitida || SesionJuego.EnPausa || Time.timeScale == 0f || BloqueadoPorDialogo || DialogoRenato.ConsumioClic) return;
        if (EntradaDisparoPropia && Time.time >= siguienteDisparo)
        {
            Disparar();
            siguienteDisparo = Time.time + CadenciaActual;
        }
    }

    private void Disparar()
    {
        Vector2 direccion = movimiento != null ? movimiento.DireccionDisparo : Vector2.right;

        float lado = movimiento != null ? movimiento.DireccionMirada : 1f;
        if (visual != null) visual.PrepararDisparo(direccion, lado);
        Vector3 origen = visual != null ? visual.PuntaCanon(direccion, lado) : transform.position;
        GameObject bala = Instantiate(balaPrefab, origen, Quaternion.identity);
        Bullet proyectil = bala.GetComponent<Bullet>();
        proyectil.Disparar(direccion);
        proyectil.GetComponent<VisualProyectilNeon>()?.AplicarIdentidadJugador(IndiceJugador);
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.DisparoJugador, .26f);
        if (visual != null) visual.MostrarDisparo(origen, direccion, lado);
        if (VisualProyectilNeon.AnimaDisparoMateo(gameObject.scene.name)) VisualProyectilNeon.Destello(origen, 0, .25f, IndiceJugador);
        DisparoCreado?.Invoke(proyectil, origen);
    }
}
