using System;
using UnityEngine;

[Serializable]
internal sealed class PuntuacionNivel
{
    internal const int Maximo = 10000;
    [Header("Ponderaciones (máximo total 10.000 puntos)")]
    [SerializeField, Min(0)] private float pesoParry = 40f;
    [SerializeField, Min(0)] private float pesoDanio = 35f;
    [SerializeField, Min(0)] private float pesoTiempo = 25f;
    [SerializeField, Min(1)] private int parrysParaMaximo = 8;
    [SerializeField, Min(1), Tooltip("Daño acumulado a partir del cual esta categoría vale cero.")]
    private int danioParaCero = 6;
    [SerializeField, Min(0), Tooltip("Segundos para obtener todos los puntos de tiempo.")]
    private float tiempoObjetivo = 180f;
    [SerializeField, Min(1), Tooltip("Segundos para perder todos los puntos de tiempo. Debe superar el objetivo.")]
    private float tiempoParaCero = 360f;

    [Header("Clasificación (% del máximo)")]
    [SerializeField, Range(0, 100)] private int minimoS = 90;
    [SerializeField, Range(0, 100)] private int minimoA = 80;
    [SerializeField, Range(0, 100)] private int minimoB = 65;
    [SerializeField, Range(0, 100)] private int minimoC = 50;

    internal ResultadoNivel Calcular(EstadisticasNivel estadisticas)
    {
        float parryValido = ValorValido(pesoParry);
        float danioValido = ValorValido(pesoDanio);
        float tiempoValido = ValorValido(pesoTiempo);
        double suma = (double)parryValido + danioValido + tiempoValido;
        if (suma == 0)
        {
            parryValido = 40;
            danioValido = 35;
            tiempoValido = 25;
            suma = 100;
        }
        int parry = (int)Math.Round((double)Maximo * parryValido / suma, MidpointRounding.AwayFromZero);
        int danio = Mathf.Clamp((int)Math.Round((double)Maximo * danioValido / suma, MidpointRounding.AwayFromZero), 0, Maximo - parry);
        int tiempo = Maximo - parry - danio;
        float objetivo = ValorValido(tiempoObjetivo);
        float limite = Mathf.Max(objetivo + 1f, ValorValido(tiempoParaCero));
        float proporcionParry = Mathf.Clamp01((float)estadisticas.ParrysPerfectos / Mathf.Max(1, parrysParaMaximo));
        float proporcionDanio = 1f - Mathf.Clamp01((float)estadisticas.DanioRecibido / Mathf.Max(1, danioParaCero));
        float segundos = estadisticas.Segundos;
        float proporcionTiempo = float.IsNaN(segundos) || float.IsInfinity(segundos)
            ? 0f : 1f - Mathf.InverseLerp(objetivo, limite, Mathf.Max(0f, segundos));
        return new ResultadoNivel(
            Mathf.RoundToInt(parry * proporcionParry),
            Mathf.RoundToInt(danio * proporcionDanio),
            Mathf.RoundToInt(tiempo * proporcionTiempo));
    }

    private static float ValorValido(float valor) => float.IsNaN(valor) || float.IsInfinity(valor) ? 0f : Mathf.Max(0f, valor);

    internal string Clasificar(int total)
    {
        float porcentaje = 100f * Mathf.Clamp(total, 0, Maximo) / Maximo;
        int s = Mathf.Clamp(minimoS, 0, 100);
        int a = Mathf.Clamp(minimoA, 0, s);
        int b = Mathf.Clamp(minimoB, 0, a);
        int c = Mathf.Clamp(minimoC, 0, b);
        if (porcentaje >= s) return "S";
        if (porcentaje >= a) return "A";
        if (porcentaje >= b) return "B";
        return porcentaje >= c ? "C" : "D";
    }
}

[Serializable]
internal sealed class EstadisticasNivel
{
    [SerializeField] private EstadisticasJugador mateo = new EstadisticasJugador();
    [SerializeField] private EstadisticasJugador lucas = new EstadisticasJugador();
    internal EstadisticasJugador Jugador(int indice) => indice == 1
        ? lucas ??= new EstadisticasJugador() : mateo ??= new EstadisticasJugador();
    [field: SerializeField]
    internal int ParrysPerfectos { get; set; }
    [field: SerializeField]
    internal int DanioRecibido { get; set; }
    [field: SerializeField]
    internal float Segundos { get; set; }
}

[Serializable]
internal sealed class EstadisticasJugador
{
    [field: SerializeField] internal int ParrysPerfectos { get; set; }
    [field: SerializeField] internal int DanioRecibido { get; set; }
    [field: SerializeField] internal int VidasExtraUsadas { get; set; }
}

internal readonly struct ResultadoNivel
{
    internal readonly int Parry;
    internal readonly int Danio;
    internal readonly int Tiempo;
    internal int Total => Parry + Danio + Tiempo;

    internal ResultadoNivel(int parry, int danio, int tiempo)
    {
        Parry = parry;
        Danio = danio;
        Tiempo = tiempo;
    }
}
