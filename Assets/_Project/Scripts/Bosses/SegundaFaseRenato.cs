using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SegundaFaseRenato : MonoBehaviour
{
    private enum Etapa { Primera, Transformacion, Segunda, Despedida, Victoria, Interrumpida }
    internal const string InstruccionFaseDorada = "Devuelve los mocos gigantes con parry.";

    private static readonly string[] Despedida =
    {
        "¿En serio perdí?",
        "Ni con todo ese poder pude ganarte…",
        "Está bien, ganaste. Déjame tomar aire."
    };

    [Header("Transformación")]
    [SerializeField, Min(3f)] private float duracionTransformacion = 4.4f;
    [SerializeField] private Sprite retratoDorado;
    [SerializeField] private Sprite retratoAbatido;
    [Header("Fase 2")]
    [SerializeField, Min(1)] private int vidaTransformado = 375;
    [SerializeField] private Bullet proyectil;
    [SerializeField, Min(0.85f)] private float intervaloDisparo = 2.6f;
    [SerializeField, Min(1f)] private float rapidezProyectil = 7f;
    [SerializeField, Min(1)] private int danioDevuelto = 75;
    [SerializeField, Min(1)] private int danioEnemigos = 12;
    [SerializeField, Min(0.25f)] private float radioExplosion = 2.2f;
    [SerializeField, Min(0)] private int maximoRefuerzos = 2;
    [SerializeField, Min(0.2f)] private float intervaloRefuerzos = 5f;
    [Header("Patrones de la segunda barra")]
    [SerializeField, Min(.5f)] private float descansoEntrePatrones = 1f;
    [SerializeField, Min(1f)] private float rapidezRafaga = 8f;
    [SerializeField, Min(1)] private int danioDevueltoRafaga = 25;
    [SerializeField, Range(12f, 40f)] private float aperturaTriple = 26f;
    [SerializeField, Min(.22f)] private float intervaloTriple = .28f;
    [SerializeField, Range(1.5f,3f)] private float intervaloGigantes=1.8f;
    [SerializeField, Range(.15f,.6f)] private float duracionTraslado=.25f;
    [SerializeField, Range(.35f,1f)] private float avisoGigante=.5f;
    private AtaqueMocoGiganteRenato gigante;
    private EfectosRenatoFinal efectos;
    private AtaqueExterno trasladoRafaga;
    public string PatronActual { get; private set; }
    public int PatronesCompletados { get; private set; }

    private Etapa etapa;
    private DirectorOleadas director;
    private Health jugador;
    private BossController controlador;
    private PresentacionRenato presentacion;
    private Collider2D hitbox;
    private TMP_FontAsset fuente;
    private DialogoRenato dialogo;
    private PlayerShooting disparo;
    private PlayerParry parry;
    private PlayerMovement movimiento;
    private Rigidbody2D cuerpoJugador;
    private PauseManager pausa;
    private bool bloqueado, parryPrevio, movimientoPrevio, simulacionPrevia, pausaPrevia, disparoPrevio;
    private bool rearmarDisparo;
    private Vector3 inicioJugador, inicioRenato;

    internal Health Vida { get; private set; }
    internal bool FueraDePrimeraFase => etapa != Etapa.Primera;
    internal bool CombateTransformado => etapa == Etapa.Segunda;
    internal Sprite RetratoEnSegundaFase => CombateTransformado ? retratoDorado : null;
    internal bool DurantePresentacion => etapa == Etapa.Transformacion || etapa == Etapa.Despedida || etapa == Etapa.Victoria;
    internal bool ConservarAbatido => etapa == Etapa.Victoria;

    internal void Vincular(DirectorOleadas directorOleadas, Health objetivo, TMP_FontAsset fuenteUI)
    {
        if (director != null || objetivo == null) return;
        if (proyectil == null || retratoDorado == null || retratoAbatido == null)
        {
            Debug.LogError("La segunda fase de Renato necesita proyectil y ambos retratos.", this);
            return;
        }

        director = directorOleadas;
        jugador = objetivo;
        fuente = fuenteUI;
        Vida = GetComponent<Health>();
        controlador = GetComponent<BossController>();
        presentacion = GetComponent<PresentacionRenato>();
        gigante = GetComponent<AtaqueMocoGiganteRenato>();
        efectos = GetComponent<EfectosRenatoFinal>();
        trasladoRafaga = GetComponentInChildren<AtaqueExterno>();
        hitbox = GetComponent<Collider2D>();
        disparo = jugador.GetComponent<PlayerShooting>();
        parry = jugador.GetComponent<PlayerParry>();
        movimiento = jugador.GetComponent<PlayerMovement>();
        cuerpoJugador = jugador.GetComponent<Rigidbody2D>();
        inicioJugador = jugador.transform.position;
        inicioRenato = transform.position;
        Vida.AplazarMuerte = AplazarDerrota;
        jugador.OnMuerte += Interrumpir;
    }

    private void OnDisable()
    {
        if (Vida != null && Vida.AplazarMuerte == AplazarDerrota) Vida.AplazarMuerte = null;
        if (jugador != null) jugador.OnMuerte -= Interrumpir;
        StopAllCoroutines();
        CancelarAtaques();
        dialogo?.Destruir();
    }

    private bool AplazarDerrota()
    {
        if (etapa == Etapa.Primera)
        {
            SesionJuego.ActivarPuntoControlRenato(gameObject.scene.name);
            etapa = Etapa.Transformacion;
            controlador.DetenerCombate();
            director.LimpiarProyectiles();
            hitbox.enabled = false;
            BloquearJugador();
            StartCoroutine(Transformar());
        }
        else if (etapa == Etapa.Segunda)
        {
            etapa = Etapa.Despedida;
            StopAllCoroutines();
            CancelarAtaques();
            director.CerrarCombateRenato();
            hitbox.enabled = false;
            BloquearJugador();
            StartCoroutine(Despedirse());
        }
        return true;
    }

    private IEnumerator Transformar()
    {
        dialogo ??= new DialogoRenato(this, fuente);
        director.OcultarObjetivo();
        dialogo.Abrir(retratoDorado, false, "¡La pelea sigue!", InstruccionFaseDorada);
        presentacion.Transformarse(duracionTransformacion);
        efectos?.Transicion();
        float lectura = Mathf.Min(3.4f, duracionTransformacion);
        yield return new WaitForSeconds(lectura);
        dialogo.Cerrar();
        yield return new WaitForSeconds(duracionTransformacion - lectura);
        IniciarSegundaFase();
        DevolverControl();
        yield return CombatirTransformado();
    }

    internal bool RestaurarPuntoControl()
    {
        if (director == null || !SesionJuego.TienePuntoControlRenato(gameObject.scene.name)) return false;
        IniciarSegundaFase();
        StartCoroutine(CombatirTransformado());
        return true;
    }

    private void IniciarSegundaFase()
    {
        etapa = Etapa.Segunda;
        controlador.DetenerCombate();
        // La recarga elimina enemigos, proyectiles, recogibles y efectos del intento anterior.
        // La primera entrada usa las mismas posiciones de escena que los reintentos.
        director.LimpiarProyectiles();
        transform.position = inicioRenato;
        jugador.transform.position = inicioJugador;
        if (cuerpoJugador != null)
        {
            cuerpoJugador.position = inicioJugador;
            cuerpoJugador.linearVelocity = Vector2.zero;
            cuerpoJugador.angularVelocity = 0f;
        }
        Vida.IniciarEtapa(vidaTransformado);
        Vida.Invulnerable = true;
        hitbox.enabled = true;
        director.ObjetivoFaseDorada();
        presentacion.ReposoDorado();
<<<<<<< HEAD
        efectos?.SegundaFase();
        DevolverControl();
=======
>>>>>>> 708642cf1bcf7661c7d7159c92a54bd3da63eeb1
        director.IniciarRefuerzosRenato(maximoRefuerzos, intervaloRefuerzos);
    }

    private IEnumerator CombatirTransformado()
    {
        yield return new WaitForSeconds(.85f);
        var mover=GetComponent<SeguirCamaraX>();
        while(CombateTransformado && jugador!=null && jugador.VidaActual>0) {
            PatronActual="Traslado y gigante de parry";
            float inicio=Time.time;
            Vector2 destino=mover.AcotarZonaArco(new Vector2(transform.position.x>=0?-8f:8f,mover.PlanoPosteriorY));
            yield return mover.TrasladoRapido(destino,Vector2.Distance(transform.position,destino)/duracionTraslado);
            presentacion.PrepararDisparoDorado(jugador.transform.position.x);
            yield return new WaitForSeconds(avisoGigante);
            if(!CombateTransformado || jugador.VidaActual<=0)yield break;
            presentacion.SincronizarPuntoDisparo();
            var bala=Instantiate(proyectil,presentacion.OrigenDisparo,Quaternion.identity);
            bala.DispararEnergia(this,(Vector2)jugador.GetComponent<Collider2D>().bounds.center-presentacion.OrigenDisparo,rapidezProyectil,danioDevuelto,danioEnemigos,0f);
            bala.GetComponent<ProyectilRenato>().ConfigurarGigante();
            efectos?.Lanzar(presentacion.OrigenDisparo,jugador.transform.position-presentacion.transform.position);
            PatronesCompletados++;presentacion.ReposoDorado();
            yield return new WaitForSeconds(Mathf.Max(.25f,intervaloGigantes-(Time.time-inicio)));
        }
    }

    private IEnumerator EsperarProyectiles()
    {
        float limite = Time.time + 6.2f;
        while (Time.time < limite && CombateTransformado && HayMocosEnVuelo()) yield return null;
    }
    private bool HayMocosEnVuelo()
    {
        foreach (var bala in Bullet.Activas)
            if (bala != null && bala.gameObject.scene == gameObject.scene && bala.EsProyectilRenato) return true;
        return false;
    }
    internal void ConfigurarMocoRafaga(Bullet bala, Vector2 rumbo) =>
        bala.DispararEnergia(this, rumbo, rapidezRafaga, danioDevueltoRafaga, danioEnemigos, radioExplosion * .5f);
    private void CancelarAtaques()
    {
        gigante?.Cancelar(); trasladoRafaga?.Cancelar();
        controlador?.DetenerCombate();
        GetComponent<SeguirCamaraX>()?.CancelarTrasladoRapido();
        PatronActual = null;
    }

    private IEnumerator Despedirse()
    {
        presentacion.MostrarAbatido();
        efectos?.Victoria();
        dialogo ??= new DialogoRenato(this, fuente);
        dialogo.Abrir(retratoAbatido, true, Despedida[0], "Haz clic o confirma  ·  1/3");
        yield return new WaitForSecondsRealtime(1.2f);
        int pagina = 0;
        while (pagina < Despedida.Length)
        {
            yield return null;
            if (!dialogo.ClicDentro()) continue;
            pagina++;
            if (pagina < Despedida.Length)
                dialogo.Mostrar(Despedida[pagina], pagina == Despedida.Length - 1
                    ? "Confirma para ver resultados  ·  3/3" : $"Clic o confirmar  ·  {pagina + 1}/3");
        }
        dialogo.Cerrar();
        etapa = Etapa.Victoria;
        Vida.ConfirmarMuerte();
    }

    internal void RecibirEnergiaDevuelta(int cantidad)
    {
        if (!CombateTransformado) return;
        Vida.Invulnerable = false;
        try { Vida.RecibirDanio(cantidad); }
        finally { Vida.Invulnerable = true; }
    }

    internal bool FueraDeArena(Vector2 punto) => director.FueraDeArena(punto);

    private void Interrumpir()
    {
        if (!FueraDePrimeraFase) return;
        etapa = Etapa.Interrumpida;
        StopAllCoroutines();
        CancelarAtaques();
        director.CerrarCombateRenato();
        dialogo?.Cerrar();
        presentacion.ApagarAuraDorada();
    }

    private void BloquearJugador()
    {
        if (bloqueado) return;
        bloqueado = true;
        pausa = FindFirstObjectByType<PauseManager>();
        if (pausa != null) { pausaPrevia = pausa.enabled; pausa.enabled = false; }
        if (movimiento != null) { movimientoPrevio = movimiento.enabled; movimiento.enabled = false; }
        if (parry != null) { parryPrevio = parry.enabled; parry.enabled = false; }
        if (disparo != null) { disparoPrevio = disparo.BloqueadoPorDialogo; disparo.BloqueadoPorDialogo = true; }
        if (cuerpoJugador != null) { simulacionPrevia = cuerpoJugador.simulated; cuerpoJugador.simulated = false; }
    }

    internal bool EnDialogo => bloqueado;

    private void DevolverControl()
    {
        bloqueado = false;
        if (pausa != null) pausa.enabled = pausaPrevia;
        if (movimiento != null) movimiento.enabled = movimientoPrevio;
        if (parry != null) parry.enabled = parryPrevio;
        if (cuerpoJugador != null) cuerpoJugador.simulated = simulacionPrevia;
        rearmarDisparo = disparo != null;
    }

    private void Update()
    {
        // Una pulsación de disparo mantenida durante el diálogo debe soltarse para rearmar.
        if (!rearmarDisparo || PlayerShooting.EntradaDisparoActiva) return;
        rearmarDisparo = false;
        if (disparo != null && !bloqueado) disparo.BloqueadoPorDialogo = disparoPrevio;
    }
}
