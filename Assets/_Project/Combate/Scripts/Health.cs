using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField] private int vidaMaxima = 100;
    [SerializeField] private bool destruirAlMorir = false;
    [SerializeField] private float tiempoInvulnerable = 0f;

    private float invulnerableHasta;
    private bool muerteNotificada;
    internal bool PermiteReaparicion { get; set; }
    public bool MuerteTemporal { get; private set; }
    internal Func<bool> AplazarMuerte { get; set; }

    public int VidaActual { get; private set; }
    public int VidaMaxima => vidaMaxima;
    public bool Invulnerable { get; set; }
    public bool EsInvulnerable => Invulnerable || Time.time < invulnerableHasta
#if UNITY_EDITOR
        || DepuracionDiddyEditor.Protege(this)
#endif
        ;

    public event Action<int, int> OnVidaCambiada;
    public event Action OnDanioRecibido;
    internal event Action<int> DanioAplicado;
    public event Action OnMuerte;

    private void Awake()
    {
        VidaActual = vidaMaxima;
        if (!CompareTag("Player") && (CompareTag("Boss") || GetComponent<EnemigoMenor>() != null ||
            GetComponent<BossController>() != null || GetComponent<PadrePasta>() != null ||
            gameObject.layer == LayerMask.NameToLayer("Enemy")) && GetComponent<ReaccionDanioEnemigo>() == null)
            gameObject.AddComponent<ReaccionDanioEnemigo>();
    }

    private void Start()
    {
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
    }

    public void RestaurarVida(int vida)
    {
        MuerteTemporal = false;
        VidaActual = Mathf.Clamp(vida, 0, vidaMaxima);
        invulnerableHasta = 0f;
        Invulnerable = false;
        if (VidaActual > 0) muerteNotificada = false;
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
    }

    internal void IniciarEtapa(int nuevaVidaMaxima)
    {
        vidaMaxima = Mathf.Max(1, nuevaVidaMaxima);
        RestaurarVida(vidaMaxima);
    }

    public bool Curar(int cantidad)
    {
        if (cantidad <= 0 || VidaActual <= 0 || VidaActual >= vidaMaxima) return false;

        VidaActual = Mathf.Min(VidaActual + cantidad, vidaMaxima);
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
        return true;
    }

    public bool RecibirDanio(int cantidad)
    {
        if (cantidad <= 0 || VidaActual <= 0 || EsInvulnerable) return false;

        int perdida = Mathf.Min(VidaActual, cantidad);
        VidaActual -= perdida;
        invulnerableHasta = Time.time + tiempoInvulnerable;

        DanioAplicado?.Invoke(perdida);
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
        OnDanioRecibido?.Invoke();

        if (VidaActual == 0 && AplazarMuerte?.Invoke() != true) ConfirmarMuerte();

        return true;
    }

    public void DarInvulnerabilidad(float segundos)
        => invulnerableHasta = Mathf.Max(invulnerableHasta, Time.time + Mathf.Max(0, segundos));

    internal void ConfirmarMuerte()
    {
        if (VidaActual != 0 || muerteNotificada) return;
        muerteNotificada = true;
        int indice = TryGetComponent(out PlayerMovement movimiento) ? movimiento.IndiceJugador : 0;
        MuerteTemporal = PermiteReaparicion && (ConfiguracionCooperativo.EsCooperativo
            ? SesionJuego.VidasExtraDe(indice) > 0 : SesionJuego.VidasExtra > 1);
        OnMuerte?.Invoke();
        if (destruirAlMorir && !MuerteTemporal) Destroy(gameObject);
    }
}
