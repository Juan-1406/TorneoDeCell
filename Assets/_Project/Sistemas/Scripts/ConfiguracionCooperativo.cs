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
    internal static readonly Color ColorMateo = new Color32(230, 57, 70, 255);      // Rojo
    internal static readonly Color ColorMateo2 = new Color32(58, 134, 255, 255);    // Azul
    internal static readonly Color ColorNeutral = new Color32(95, 108, 128, 255);   // Gris

    private static LadoJugador ladoTeclado = LadoJugador.Mateo;
    private static LadoJugador tecladoEnPartida;
    private static bool asignacionConfirmada, cooperativoConfirmado, partidaConDosMandos;
    private static readonly Gamepad[] mandosEnPartida = new Gamepad[2];
    private static readonly Gamepad[] mandosEnSelector = new Gamepad[2];
    internal static bool TecladoHabilitado => !HayDosMandos && !partidaConDosMandos;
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
        // Cada apertura pide una elección explícita, incluso tras cancelar o volver de una partida.
        for (int i = 0; i < ladosMando.Length; i++) ladosMando[i] = LadoJugador.Ninguno;
        ActualizarDispositivos();
        EntradaJugador.ActualizarFiltroDispositivos();
    }

    internal static void ConfirmarAsignacion()
    {
        cooperativoConfirmado = EsCooperativo;
        tecladoEnPartida = LadoTeclado;
        mandosEnPartida[0] = MandoDe(0);
        mandosEnPartida[1] = cooperativoConfirmado ? MandoDe(1) : null;
        partidaConDosMandos = HayDosMandos;
        asignacionConfirmada = true;
        EntradaJugador.ActualizarFiltroDispositivos();
    }

    internal static void ActualizarDispositivos()
    {
        // Al conectar un segundo mando durante teclado–mando, sustituye al teclado.
        // La asignación queda estable aunque un mando se desconecte temporalmente.
        if (asignacionConfirmada && cooperativoConfirmado && HayDosMandos && tecladoEnPartida != LadoJugador.Ninguno)
        {
            int jugador = tecladoEnPartida == LadoJugador.Mateo ? 0 : 1;
            foreach (var mando in MandosConectados)
                if (mando != mandosEnPartida[1 - jugador]) { mandosEnPartida[jugador] = mando; break; }
            tecladoEnPartida = LadoJugador.Ninguno;
            partidaConDosMandos = true;
        }
        if (!asignacionConfirmada)
            for (int i = 0; i < 2; i++)
            {
                var mando = i < MandosConectados.Count ? MandosConectados[i] : null;
                if (mandosEnSelector[i] != mando) ladosMando[i] = LadoJugador.Ninguno;
                mandosEnSelector[i] = mando;
            }
        ActualizarLucesMandos();
    }

    internal static LadoJugador ObtenerLadoMando(int indiceMando)
    {
        if (indiceMando < 0 || indiceMando >= ladosMando.Length) return LadoJugador.Ninguno;
        if (asignacionConfirmada && cooperativoConfirmado && indiceMando < MandosConectados.Count)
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
        ladoTeclado = SiguienteLado(ladoTeclado, delta, LadoJugador.Mateo, LadoJugador.Mateo2);
    }

    internal static void MoverMando(int indiceMando, int delta)
    {
        if (asignacionConfirmada || indiceMando < 0 || indiceMando >= ladosMando.Length || indiceMando >= MandosConectados.Count) return;
        ladosMando[indiceMando] = SiguienteLado(ladosMando[indiceMando], delta, LadoJugador.Mateo, LadoJugador.Mateo2);
        ActualizarLucesMandos();
    }

    private static LadoJugador SiguienteLado(LadoJugador actual, int delta, LadoJugador min, LadoJugador max)
    {
        int siguiente = Mathf.Clamp((int)actual + delta, (int)min, (int)max);
        return (LadoJugador)siguiente;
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
        if (!EsCooperativo) return !EntradaJugador.UsaMando;
        LadoJugador lado = indiceJugador == 0 ? LadoJugador.Mateo : LadoJugador.Mateo2;
        return LadoTeclado == lado;
    }

    internal static Gamepad MandoDe(int indiceJugador)
    {
        if (asignacionConfirmada && cooperativoConfirmado)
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
        if (!EsCooperativo && TecladoHabilitado) return EntradaJugador.UsaMando && EntradaJugador.MandoActivo != null;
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
}
