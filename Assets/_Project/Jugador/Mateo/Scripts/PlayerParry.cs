using System;
using System.Collections;
using UnityEngine;

[DefaultExecutionOrder(-5)]
public class PlayerParry : MonoBehaviour
{
    [SerializeField] private GameObject escudo;
    [SerializeField] private float ventanaParry = 0.2f;
    [SerializeField] private float recargaParry = 0.6f;
    [SerializeField, Min(0f)] private float ventanaPerfecta = 0.1f;
    public event Action ParryPerfecto;
    public event Action<Vector2, bool> BloqueoConfirmado;
    internal event Action<Bullet> ProyectilDevuelto;
    private float inicioParry;
    private bool premioNotificado;

    private bool parryActivo;
    internal bool EscudoActivo => parryActivo;
    private float siguienteParry;
    private VisualParryMateo visual;
    private bool esperandoSoltarMenu;

    private PlayerMovement movimientoCache;
    private int IndiceJugador => movimientoCache != null ? movimientoCache.IndiceJugador : 0;
    private bool BotonParryMantenido => EntradaJugador.MantenidaPara(IndiceJugador, "Parry");

    private void OnEnable() => esperandoSoltarMenu = BotonParryMantenido;

    internal void IgnorarClicDeMenu() => esperandoSoltarMenu = true;

    private void Awake()
    {
        movimientoCache = GetComponent<PlayerMovement>();
        if (escudo != null) escudo.SetActive(false);
        visual = GetComponent<VisualParryMateo>();
        if (visual == null) visual = gameObject.AddComponent<VisualParryMateo>();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        parryActivo = false;
        if (escudo != null) escudo.SetActive(false);
        if (visual != null) visual.Limpiar();
        GetComponent<AnimacionAccionesMateo>()?.CancelarDefensa();
    }

    private void Update()
    {
        if (SesionJuego.EnPausa || Time.timeScale == 0f)
        {
            esperandoSoltarMenu = true;
            return;
        }
        if (esperandoSoltarMenu)
        {
            esperandoSoltarMenu = BotonParryMantenido;
            if (esperandoSoltarMenu) return;
        }
        // Ignora las entradas que cerraron el menú, tanto con ratón como con mando.
        if (EntradaJugador.PulsadaPara(IndiceJugador, "Parry") && Time.time >= siguienteParry)
        {
            StartCoroutine(Parry());
        }
    }

    private IEnumerator Parry()
    {
        parryActivo = true;
        inicioParry = Time.time;
        premioNotificado = false;
        siguienteParry = Time.time + recargaParry;
        if (escudo != null) escudo.SetActive(true);
        // El intento es visible aunque no haya proyectiles. El premio exige un bloqueo confirmado.
        BancoAudioTorneo.Reproducir(BancoAudioTorneo.ParryIntento, .32f);
        visual.Intentar(ventanaParry);
        GetComponent<MateoSpriteAnimator>()?.IntentarParry(ventanaParry);
        if (escudo != null)
            foreach (SpriteRenderer imagen in escudo.GetComponentsInChildren<SpriteRenderer>(true)) imagen.enabled = false;

        yield return new WaitForSeconds(ventanaParry);

        if (escudo != null) escudo.SetActive(false);
        parryActivo = false;
    }

    public bool IntentarParry(Bullet bala)
    {
        Vector2 contacto = bala != null && bala.TryGetComponent(out Collider2D colision)
            ? colision.ClosestPoint(transform.position) : (Vector2)transform.position;
        return IntentarParryEn(bala, contacto);
    }

    internal bool IntentarParryEn(Bullet bala, Vector2 contacto)
    {
        if (!isActiveAndEnabled || !parryActivo || SesionJuego.EnPausa || Time.timeScale == 0f ||
            bala == null || !bala.EsReflejable) return false;

        Vector2 direccion = Vector2.zero;
        if (bala.EsProyectilRenato)
        {
            if (ConfiguracionCooperativo.UsaMandoJugador(IndiceJugador) && TryGetComponent(out PlayerMovement movimiento))
                direccion = movimiento.DireccionParry;
            else if (ConfiguracionCooperativo.UsaTeclado(IndiceJugador) && Camera.main != null)
                direccion = (Vector2)Camera.main.ScreenToWorldPoint(EntradaJugador.Puntero) - (Vector2)bala.transform.position;
        }
        bool perfecto = Time.time - inicioParry <= Mathf.Min(ventanaPerfecta, ventanaParry);
        BancoAudioTorneo.Reproducir(perfecto ? BancoAudioTorneo.ParryPerfecto : BancoAudioTorneo.ParryExito, .48f, .98f, 1.02f);
        bala.Reflejar(direccion);
        bala.NotificarParry(perfecto);
        if (perfecto && bala.TryGetComponent(out ProyectilRenato moco)) moco.PausaPerfecta();
        BloqueoConfirmado?.Invoke(contacto, perfecto);
        visual.Mostrar(contacto, perfecto);
        GetComponent<MateoSpriteAnimator>()?.ConfirmarParry(perfecto);
        ProyectilDevuelto?.Invoke(bala);
        if (!premioNotificado && perfecto)
        {
            premioNotificado = true;
            ParryPerfecto?.Invoke();
        }
        return true;
    }
}
