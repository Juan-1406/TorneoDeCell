public static class SesionJuego
{
    private static readonly System.Collections.Generic.HashSet<string> cinematicas = new System.Collections.Generic.HashSet<string>();
    public static bool EnReaparicion { get; internal set; }
    // El identificador es estable y unico dentro de cada escena.
    public static bool CinematicaVista(string escena, string id) => cinematicas.Contains(escena + ":" + id);
    public static void RegistrarCinematica(string escena, string id) => cinematicas.Add(escena + ":" + id);
    public const int VidasIniciales = 3;
    public static int VidasExtra = VidasIniciales;
    public static int VidasExtraLucas = VidasIniciales;
    internal static int VidasExtraDe(int jugador) => jugador == 1 ? VidasExtraLucas : VidasExtra;
    internal static bool GastarVidaExtra(int jugador)
    {
        if (VidasExtraDe(jugador) <= 0) return false;
        if (jugador == 1) VidasExtraLucas--; else VidasExtra--;
        return true;
    }
    internal static bool ConcederVidaExtra(int jugador)
    {
        if (VidasExtraDe(jugador) >= VidasIniciales) return false;
        if (jugador == 1) VidasExtraLucas++; else VidasExtra++;
        return true;
    }
    public static bool EnPausa;
    internal static bool SoltarEntradaDeMenu;
    internal static string EscenaRepeticion { get; private set; }
    internal static void HabilitarRepeticion(string escena) => EscenaRepeticion = escena;

    private static string escenaJefePendiente;
    private static int vidaJefePendiente = -1;
    private static int etapaJefePendiente = 1;
    // Sólo vive en esta partida; nunca se escribe en el progreso permanente.
    private static string escenaPuntoControlRenato;
    internal static bool TienePuntoControlRenato(string escena) => escenaPuntoControlRenato == escena;
    internal static void ActivarPuntoControlRenato(string escena) => escenaPuntoControlRenato = escena;
    internal static void LimpiarPuntoControlRenato() => escenaPuntoControlRenato = null;
    private static string escenaOleadasPendiente;
    private static int siguienteOleada;
    private static string escenaEstadisticasPendientes;
    private static EstadisticasNivel estadisticasPendientes;

    internal static void GuardarEstadisticas(string escena, EstadisticasNivel estadisticas)
    {
        escenaEstadisticasPendientes = escena;
        estadisticasPendientes = estadisticas;
    }

    internal static EstadisticasNivel RestaurarEstadisticas(string escena)
    {
        EstadisticasNivel guardadas = escenaEstadisticasPendientes == escena ? estadisticasPendientes : null;
        GuardarEstadisticas(null, null);
        return guardadas ?? new EstadisticasNivel();
    }

    public static int ProgresoOleadas(string escena)
    {
        return escenaOleadasPendiente == escena ? siguienteOleada : 0;
    }

    public static void GuardarProgresoOleadas(string escena, int oleadaSiguiente)
    {
        escenaOleadasPendiente = escena;
        siguienteOleada = oleadaSiguiente;
    }

    public static void LimpiarProgresoOleadas()
    {
        escenaOleadasPendiente = null;
        siguienteOleada = 0;
    }

    public static void GuardarVidaJefe(string escena, int vida, int etapa = 1)
    {
        escenaJefePendiente = escena;
        vidaJefePendiente = vida;
        etapaJefePendiente = etapa;
    }

    public static bool IntentarRestaurarVidaJefe(string escena, out int vida)
        => IntentarRestaurarVidaJefe(escena, out vida, out _);

    internal static bool IntentarRestaurarVidaJefe(string escena, out int vida, out int etapa)
    {
        etapa = etapaJefePendiente;
        if (vidaJefePendiente >= 0 && escenaJefePendiente == escena)
        {
            vida = vidaJefePendiente;
            LimpiarVidaJefe();
            return true;
        }

        vida = 0;
        return false;
    }

    private static void LimpiarVidaJefe()
    {
        escenaJefePendiente = null;
        vidaJefePendiente = -1;
        etapaJefePendiente = 1;
    }

    public static void Reiniciar()
    {
        cinematicas.Clear();
        EscenaRepeticion = null;
        ReiniciarIntento();
    }

    internal static void ReiniciarIntento()
    {
        EnReaparicion = false;
        SoltarEntradaDeMenu = false;
        VidasExtra = VidasIniciales;
        VidasExtraLucas = VidasIniciales;
        EnPausa = false;
        LimpiarVidaJefe();
        LimpiarPuntoControlRenato();
        LimpiarProgresoOleadas();
        GuardarEstadisticas(null, null);
    }
}
