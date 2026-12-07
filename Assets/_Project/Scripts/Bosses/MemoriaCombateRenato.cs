using UnityEngine;

// Historial corto de posiciones visibles. No consulta botones ni acciones futuras.
internal sealed class MemoriaCombateRenato
{
    private struct Muestra
    {
        public float tiempo, x, y;
        public bool elevado;
    }

    private readonly Muestra[] muestras = new Muestra[24];
    private int siguiente, cantidad;
    private float proximaMuestra;
    public bool TieneHistoria { get; private set; }
    public bool PermaneceEnZona { get; private set; }
    public bool Zigzag { get; private set; }
    public bool Elevado { get; private set; }
    public float FraccionAire { get; private set; }
    public float VelocidadHorizontal { get; private set; }
    public float VelocidadVertical { get; private set; }

    public void Reiniciar()
    {
        siguiente = cantidad = 0;
        proximaMuestra = 0f;
        TieneHistoria = PermaneceEnZona = Zigzag = Elevado = false;
        FraccionAire = VelocidadHorizontal = VelocidadVertical = 0f;
    }

    public void Observar(Bounds jugador, float suelo, float ventana)
    {
        if (Time.time < proximaMuestra) return;
        proximaMuestra = Time.time + .12f;
        var actual = new Muestra
        {
            tiempo = Time.time, x = jugador.center.x, y = jugador.center.y,
            elevado = jugador.min.y > suelo + .4f
        };
        muestras[siguiente] = actual;
        siguiente = (siguiente + 1) % muestras.Length;
        cantidad = Mathf.Min(cantidad + 1, muestras.Length);

        float minimo = actual.x, maximo = actual.x;
        int usadas = 1, enAire = actual.elevado ? 1 : 0, cambios = 0, sentidoPrevio = 0;
        var reciente = actual;
        var paraVelocidad = actual;
        for (int i = 1; i < cantidad; i++)
        {
            var anterior = muestras[(siguiente - 1 - i + muestras.Length) % muestras.Length];
            if (actual.tiempo - anterior.tiempo > Mathf.Clamp(ventana,.6f,2.5f)) break;
            minimo = Mathf.Min(minimo,anterior.x);
            maximo = Mathf.Max(maximo,anterior.x);
            usadas++;
            if (anterior.elevado) enAire++;
            float desplazamiento = reciente.x - anterior.x;
            // Ignora la oscilación pequeña de reposo y el ruido del contacto con el suelo.
            if (Mathf.Abs(desplazamiento) > .12f)
            {
                int sentido = desplazamiento > 0f ? 1 : -1;
                if (sentidoPrevio != 0 && sentido != sentidoPrevio) cambios++;
                sentidoPrevio = sentido;
            }
            if (actual.tiempo - anterior.tiempo <= .45f) paraVelocidad = anterior;
            reciente = anterior;
        }
        TieneHistoria = actual.tiempo - reciente.tiempo >= .6f;
        PermaneceEnZona = TieneHistoria && maximo-minimo < 1.6f;
        Zigzag = TieneHistoria && cambios >= 2;
        Elevado = actual.elevado;
        FraccionAire = (float)enAire/usadas;
        float dt = actual.tiempo-paraVelocidad.tiempo;
        VelocidadHorizontal = dt > .001f ? Mathf.Clamp((actual.x-paraVelocidad.x)/dt,-9f,9f) : 0f;
        VelocidadVertical = dt > .001f ? Mathf.Clamp((actual.y-paraVelocidad.y)/dt,-12f,12f) : 0f;
    }
}
