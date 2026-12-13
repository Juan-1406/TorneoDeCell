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

    internal static LadoJugador LadoTeclado { get; private set; } = LadoJugador.Mateo;
    private static readonly LadoJugador[] ladosMando = { LadoJugador.Ninguno, LadoJugador.Ninguno };

    internal static System.Collections.Generic.IReadOnlyList<Gamepad> MandosConectados => EntradaJugador.MandosActivos;
    internal static bool HayMandoConectado => MandosConectados.Count >= 1;
    internal static bool HayDosMandos => MandosConectados.Count >= 2;

    internal static bool EsCooperativo =>
        TieneJugadorEn(LadoJugador.Mateo) && TieneJugadorEn(LadoJugador.Mateo2);

    internal static void ReiniciarPorDefecto()
    {
        LadoTeclado = LadoJugador.Mateo;
        ladosMando[0] = LadoJugador.Ninguno;
        ladosMando[1] = LadoJugador.Ninguno;
        ActualizarLucesMandos();
    }

    internal static void PrepararParaSelector()
    {
        LadoTeclado = LadoJugador.Mateo;
        if (MandosConectados.Count < 2) ladosMando[1] = LadoJugador.Ninguno;
        if (MandosConectados.Count < 1) ladosMando[0] = LadoJugador.Ninguno;
        ActualizarLucesMandos();
    }

    internal static LadoJugador ObtenerLadoMando(int indiceMando)
    {
        if (indiceMando < 0 || indiceMando >= ladosMando.Length) return LadoJugador.Ninguno;
        return ladosMando[indiceMando];
    }

    internal static void MoverTeclado(int delta)
    {
        LadoTeclado = SiguienteLado(LadoTeclado, delta, LadoJugador.Mateo, LadoJugador.Mateo2);
    }

    internal static void MoverMando(int indiceMando, int delta)
    {
        if (indiceMando < 0 || indiceMando >= ladosMando.Length || indiceMando >= MandosConectados.Count) return;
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
        if (!EsCooperativo) return !EntradaJugador.UsaMando;
        LadoJugador lado = indiceJugador == 0 ? LadoJugador.Mateo : LadoJugador.Mateo2;
        return LadoTeclado == lado;
    }

    internal static Gamepad MandoDe(int indiceJugador)
    {
        if (!EsCooperativo) return EntradaJugador.MandoActivo;
        LadoJugador lado = indiceJugador == 0 ? LadoJugador.Mateo : LadoJugador.Mateo2;
        for (int i = 0; i < Mathf.Min(ladosMando.Length, MandosConectados.Count); i++)
            if (ladosMando[i] == lado) return MandosConectados[i];
        return null;
    }

    internal static bool UsaMandoJugador(int indiceJugador)
    {
        if (!EsCooperativo) return EntradaJugador.UsaMando && EntradaJugador.MandoActivo != null;
        return MandoDe(indiceJugador) != null && !UsaTeclado(indiceJugador);
    }

    internal static void ActualizarLucesMandos()
    {
        for (int i = 0; i < MandosConectados.Count; i++)
        {
            if (!(MandosConectados[i] is DualShockGamepad ds)) continue;
            LadoJugador lado = i < ladosMando.Length ? ladosMando[i] : LadoJugador.Ninguno;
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
