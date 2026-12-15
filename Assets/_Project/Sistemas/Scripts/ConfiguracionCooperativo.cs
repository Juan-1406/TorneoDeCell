using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

internal enum LadoJugador
{
    Ninguno = 0,
    Mateo = -1,
    Mateo2 = 1
}

/// <summary>
/// Administra la asignación de dispositivos (Teclado y hasta 2 Mandos) entre Mateo y Mateo 2,
/// incluyendo el color de la barra de luz en mandos PS4 (DualShock).
/// </summary>
internal static class ConfiguracionCooperativo
{
    internal static readonly Color ColorMateo = new Color32(58, 134, 255, 255);    // Azul
    internal static readonly Color ColorMateo2 = new Color32(230, 57, 70, 255);    // Rojo · Lucas
    internal static readonly Color ColorNeutral = new Color32(95, 108, 128, 255);   // Gris

    private static LadoJugador ladoTeclado = LadoJugador.Mateo;
    private static LadoJugador tecladoEnPartida;
    private static bool asignacionConfirmada, cooperativoConfirmado, partidaConDosMandos;
    private static readonly Gamepad[] mandosEnPartida = new Gamepad[2];
    private static readonly Gamepad[] mandosEnSelector = new Gamepad[2];
    internal static bool AsignacionConfirmada => asignacionConfirmada;
    internal static bool TecladoHabilitado => !HayDosMandos && !partidaConDosMandos &&
        (!asignacionConfirmada || tecladoEnPartida != LadoJugador.Ninguno);
    internal static bool UsarAsignacionDeDispositivos => asignacionConfirmada || EsCooperativo || !TecladoHabilitado;
    internal static string AvisoAsignacion { get; private set; } = "";
    internal static LadoJugador LadoTeclado => !TecladoHabilitado ? LadoJugador.Ninguno :
        asignacionConfirmada ? tecladoEnPartida : ladoTeclado;
    private static readonly LadoJugador[] ladosMando = { LadoJugador.Ninguno, LadoJugador.Ninguno };

    internal static System.Collections.Generic.IReadOnlyList<Gamepad> MandosConectados => EntradaJugador.MandosActivos;
    internal static bool HayMandoConectado => MandosConectados.Count >= 1;
    internal static bool HayDosMandos => MandosConectados.Count >= 2;

    internal static bool EsCooperativo => asignacionConfirmada ? cooperativoConfirmado :
        TieneJugadorEn(LadoJugador.Mateo) && TieneJugadorEn(LadoJugador.Mateo2);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void IniciarSesion()
    {
        asignacionConfirmada = cooperativoConfirmado = partidaConDosMandos = false;
        ladoTeclado = LadoJugador.Mateo;
        tecladoEnPartida = LadoJugador.Ninguno;
        AvisoAsignacion = "";
        for (int i = 0; i < 2; i++)
        {
            ladosMando[i] = LadoJugador.Ninguno;
            mandosEnPartida[i] = mandosEnSelector[i] = null;
        }
    }

    internal static void ReiniciarPorDefecto()
    {
        IniciarSesion();
        ladosMando[0] = LadoJugador.Ninguno;
        ladosMando[1] = LadoJugador.Ninguno;
        ActualizarDispositivos();
        EntradaJugador.ActualizarFiltroDispositivos();
    }

    internal static void PrepararParaSelector()
    {
        asignacionConfirmada = cooperativoConfirmado = partidaConDosMandos = false;
        ladoTeclado = LadoJugador.Ninguno;
        AvisoAsignacion = "";
        // Cada apertura pide una elección explícita, incluso tras cancelar o volver de una partida.
        for (int i = 0; i < ladosMando.Length; i++) ladosMando[i] = LadoJugador.Ninguno;
        ActualizarDispositivos();
        EntradaJugador.ActualizarFiltroDispositivos();
    }

    internal static void ConfirmarAsignacion()
    {
        cooperativoConfirmado = EsCooperativo;
        tecladoEnPartida = LadoTeclado;
        mandosEnPartida[0] = MandoAsignadoEnSelector(LadoJugador.Mateo);
        mandosEnPartida[1] = cooperativoConfirmado ? MandoAsignadoEnSelector(LadoJugador.Mateo2) : null;
        partidaConDosMandos = HayDosMandos;
        asignacionConfirmada = true;
        EntradaJugador.ActualizarFiltroDispositivos();
    }

    internal static void ActualizarDispositivos()
    {
        // Al conectar un segundo mando durante teclado–mando, sustituye al teclado.
        // La asignación queda estable aunque un mando se desconecte temporalmente.
        if (asignacionConfirmada && HayDosMandos && tecladoEnPartida != LadoJugador.Ninguno)
        {
            int jugador = tecladoEnPartida == LadoJugador.Mateo ? 0 : 1;
            foreach (var mando in MandosConectados)
                if (mando != mandosEnPartida[1 - jugador]) { mandosEnPartida[jugador] = mando; break; }
            tecladoEnPartida = LadoJugador.Ninguno;
            partidaConDosMandos = true;
        }
        if (!asignacionConfirmada)
        {
            for (int i = 0; i < 2; i++)
            {
                var mando = i < MandosConectados.Count ? MandosConectados[i] : null;
                if (mandosEnSelector[i] != mando) ladosMando[i] = LadoJugador.Ninguno;
                mandosEnSelector[i] = mando;
            }
            if (!TecladoHabilitado) ladoTeclado = LadoJugador.Ninguno;
            ValidarPresenciaDeMateo();
        }
        ActualizarLucesMandos();
    }

    internal static LadoJugador ObtenerLadoMando(int indiceMando)
    {
        if (indiceMando < 0 || indiceMando >= ladosMando.Length) return LadoJugador.Ninguno;
        if (asignacionConfirmada && indiceMando < MandosConectados.Count)
        {
            var mando = MandosConectados[indiceMando];
            return mando == mandosEnPartida[0] ? LadoJugador.Mateo :
                mando == mandosEnPartida[1] ? LadoJugador.Mateo2 : LadoJugador.Ninguno;
        }
        return ladosMando[indiceMando];
    }

    internal static void MoverTeclado(int delta)
    {
        if (!TecladoHabilitado || asignacionConfirmada) return;
        AvisoAsignacion = "";
        ladoTeclado = SiguienteLado(ladoTeclado, delta, 0);
        ValidarPresenciaDeMateo();
        ActualizarLucesMandos();
    }

    internal static void MoverMando(int indiceMando, int delta)
    {
        if (asignacionConfirmada || indiceMando < 0 || indiceMando >= ladosMando.Length || indiceMando >= MandosConectados.Count) return;
        AvisoAsignacion = "";
        ladosMando[indiceMando] = SiguienteLado(ladosMando[indiceMando], delta, indiceMando + 1);
        ValidarPresenciaDeMateo();
        ActualizarLucesMandos();
    }

    private static LadoJugador SiguienteLado(LadoJugador actual, int delta, int dispositivo)
    {
        var destino = (LadoJugador)Mathf.Clamp((int)actual + delta, -1, 1);
        if (destino == actual || destino == LadoJugador.Ninguno) return destino;
        if (destino == LadoJugador.Mateo2 && !OcupadoPorOtro(LadoJugador.Mateo, dispositivo))
        {
            AvisoAsignacion = $"Elige a {IdentidadJugadores.Principal} con otro dispositivo primero.";
            return actual;
        }
        if (OcupadoPorOtro(destino, dispositivo))
        {
            string nombre = destino == LadoJugador.Mateo ? IdentidadJugadores.Principal : IdentidadJugadores.Cooperativo;
            AvisoAsignacion = $"{nombre} ya tiene un dispositivo asignado.";
            return actual;
        }
        return destino;
    }

    private static bool OcupadoPorOtro(LadoJugador lado, int dispositivo)
    {
        if (dispositivo != 0 && LadoTeclado == lado) return true;
        for (int i = 0; i < Mathf.Min(2, MandosConectados.Count); i++)
            if (dispositivo != i + 1 && ladosMando[i] == lado) return true;
        return false;
    }

    private static Gamepad MandoAsignadoEnSelector(LadoJugador lado)
    {
        for (int i = 0; i < Mathf.Min(2, MandosConectados.Count); i++)
            if (ladosMando[i] == lado) return MandosConectados[i];
        return null;
    }

    private static void ValidarPresenciaDeMateo()
    {
        if (TieneJugadorEn(LadoJugador.Mateo)) return;
        bool habiaLucas = ladoTeclado == LadoJugador.Mateo2;
        if (habiaLucas) ladoTeclado = LadoJugador.Ninguno;
        for (int i = 0; i < ladosMando.Length; i++)
            if (ladosMando[i] == LadoJugador.Mateo2) { ladosMando[i] = LadoJugador.Ninguno; habiaLucas = true; }
        if (habiaLucas) AvisoAsignacion = $"{IdentidadJugadores.Cooperativo} volvió al centro: elige a {IdentidadJugadores.Principal} primero.";
    }

    internal static bool TieneJugadorEn(LadoJugador lado)
    {
        if (lado == LadoJugador.Ninguno) return false;
        if (LadoTeclado == lado) return true;
        for (int i = 0; i < Mathf.Min(ladosMando.Length, MandosConectados.Count); i++)
            if (ladosMando[i] == lado) return true;
        return false;
    }

    internal static bool UsaTeclado(int indiceJugador)
    {
        if (!TecladoHabilitado) return false;
        if (asignacionConfirmada)
            return tecladoEnPartida == (indiceJugador == 0 ? LadoJugador.Mateo : LadoJugador.Mateo2);
        if (!EsCooperativo) return !EntradaJugador.UsaMando;
        LadoJugador lado = indiceJugador == 0 ? LadoJugador.Mateo : LadoJugador.Mateo2;
        return LadoTeclado == lado;
    }

    internal static Gamepad MandoDe(int indiceJugador)
    {
        if (asignacionConfirmada)
        {
            var mando = mandosEnPartida[Mathf.Clamp(indiceJugador, 0, 1)];
            return mando != null && mando.added && mando.enabled ? mando : null;
        }
        if (!EsCooperativo && TecladoHabilitado) return EntradaJugador.MandoActivo;
        LadoJugador lado = indiceJugador == 0 ? LadoJugador.Mateo : LadoJugador.Mateo2;
        for (int i = 0; i < Mathf.Min(ladosMando.Length, MandosConectados.Count); i++)
            if (ladosMando[i] == lado) return MandosConectados[i];
        return !EsCooperativo && indiceJugador == 0 && MandosConectados.Count > 0 ? MandosConectados[0] : null;
    }

    internal static bool UsaMandoJugador(int indiceJugador)
    {
        if (!UsarAsignacionDeDispositivos) return EntradaJugador.UsaMando && EntradaJugador.MandoActivo != null;
        return MandoDe(indiceJugador) != null && !UsaTeclado(indiceJugador);
    }

    internal static void ActualizarLucesMandos()
    {
        for (int i = 0; i < MandosConectados.Count; i++)
        {
            if (!(MandosConectados[i] is DualShockGamepad ds)) continue;
            LadoJugador lado = ObtenerLadoMando(i);
            Color luz = lado == LadoJugador.Mateo ? ColorMateo
                : lado == LadoJugador.Mateo2 ? ColorMateo2
                : new Color(0.22f, 0.24f, 0.28f, 1f);
            ds.SetLightBarColor(luz);
        }
    }

    internal static Transform ObtenerObjetivoActivo(Transform actual)
    {
        if (actual != null && actual.gameObject.activeInHierarchy &&
            (!actual.TryGetComponent(out Health h) || h.VidaActual > 0))
            return actual;
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (go != null && go.activeInHierarchy && (!go.TryGetComponent(out Health vh) || vh.VidaActual > 0))
                return go.transform;
        }
        return actual;
    }

    internal static Health ObtenerSaludActiva(Health actual)
    {
        if (actual != null && actual.gameObject.activeInHierarchy && actual.VidaActual > 0) return actual;
        Transform t = ObtenerObjetivoActivo(actual != null ? actual.transform : null);
        return t != null && t.TryGetComponent(out Health h) ? h : actual;
    }

    internal static bool HayOtroJugadorVivo(Health excluido)
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
        {
            if (go != null && go.activeInHierarchy && go.TryGetComponent(out Health vh) &&
                vh != excluido && vh.VidaActual > 0)
                return true;
        }
        return false;
    }

    internal static bool HayOtroJugadorReapareciendo(Health excluido)
    {
        foreach (var salud in Object.FindObjectsByType<Health>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (salud != excluido && salud.CompareTag("Player") && salud.VidaActual == 0 && salud.MuerteTemporal &&
                (excluido == null || salud.gameObject.scene == excluido.gameObject.scene)) return true;
        return false;
    }
}
