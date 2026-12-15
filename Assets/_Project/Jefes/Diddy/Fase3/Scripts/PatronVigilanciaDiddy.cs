using System;

public enum VarianteVigilanciaDiddy { Formacion, Fotografia, Coordinado }

public static class PatronVigilanciaDiddy
{
    public static int Cantidad(VarianteVigilanciaDiddy variante,int maximo)=>Math.Min(variante==VarianteVigilanciaDiddy.Formacion?3:2,Math.Max(2,maximo));
    public static float Altura(int salva)=>salva%3==0?.7f:salva%3==1?3.4f:5.8f;
    public static float Columna(float min,float max,int indice,int cantidad,float tiempo,float rapidez,int sentido)
    {
        float paso=Math.Min(3.8f,(max-min-2f)/Math.Max(1,cantidad));
        float margen=Math.Max(0,(max-min-paso*(cantidad-1))*.5f-1f);
        float desplazamiento=margen>.01f?(float)Math.Sin(tiempo*rapidez/margen)*margen*sentido:0;
        return (min+max)*.5f+(indice-(cantidad-1)*.5f)*paso+desplazamiento;
    }
    public static float FijacionFoto(float total,float seguimiento,float ancho,float anchoJugador,float velocidad)
        =>Math.Max(Math.Max(.6f,total-seguimiento),(ancho+anchoJugador)*.5f/Math.Max(1,velocidad)+.15f);
}
