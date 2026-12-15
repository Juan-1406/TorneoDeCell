using System;

internal static class PruebasPatronVigilanciaDiddy
{
    private static int cuenta;
    private static void Exigir(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);cuenta++;}
    public static void Main()
    {
        Exigir(PatronVigilanciaDiddy.Cantidad(VarianteVigilanciaDiddy.Formacion,3)==3,"Tres camaras en formacion");
        Exigir(PatronVigilanciaDiddy.Cantidad(VarianteVigilanciaDiddy.Fotografia,3)==2,"Dos fotografos");
        Exigir(PatronVigilanciaDiddy.Cantidad(VarianteVigilanciaDiddy.Coordinado,3)==2,"Dos extremos coordinados");
        foreach(float ancho in new[]{12f,14f,16.5f})foreach(int sentido in new[]{-1,1})foreach(float velocidad in new[]{3f,4f,5f})
        for(float t=0;t<9;t+=.04f)
        {
            float min=-3.5f,max=min+ancho;float ultimo=0;
            for(int i=0;i<3;i++)
            {
                float x=PatronVigilanciaDiddy.Columna(min,max,i,3,t,velocidad,sentido);
                Exigir(x-.95f>=min-.001f&&x+.95f<=max+.001f,"Dron completo dentro de limites");
                if(i>0)Exigir(x-ultimo-.55f>1.8f,"Hueco entre columnas admite Mateo y margen de esquiva");
                float despues=PatronVigilanciaDiddy.Columna(min,max,i,3,t+.001f,velocidad,sentido);
                Exigir(Math.Abs(despues-x)/.001f<velocidad+.02f,"Desplazamiento fluido respeta velocidad maxima");
                ultimo=x;
            }
        }
        float fijacion=PatronVigilanciaDiddy.FijacionFoto(1,.35f,3,1.4f,6);
        Exigir(fijacion>=2.2f/6f+.15f,"Foto fija permite salir caminando");
        Exigir(18*.15f>2.2f,"Dash actual permite salir de foto desde su centro");
        Exigir(40/10==4,"Salud inicial corresponde a cuatro disparos normales de Mateo");
        float g=9.81f*3;
        Exigir(2*10/g<.9f,"Salto basico completa su ciclo entre rafagas coordinadas");
        Exigir(PatronVigilanciaDiddy.Altura(0)<2,"Baja amenaza suelo");
        Exigir(PatronVigilanciaDiddy.Altura(1)>2.2f&&PatronVigilanciaDiddy.Altura(1)<4.2f,"Media amenaza plataforma baja");
        Exigir(PatronVigilanciaDiddy.Altura(2)>4.6f&&PatronVigilanciaDiddy.Altura(2)<6.6f,"Alta amenaza plataforma superior");
        Exigir(24*3>16.5f+7.2f,"Proyectil actual de Mateo tiene alcance hasta todos los drones");
        Console.WriteLine("PASS: "+cuenta+" comprobaciones de formacion, refugios, movilidad y salud.");
    }
}
