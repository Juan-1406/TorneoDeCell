using System;
using System.Collections.Generic;

public enum VarianteFichasDiddy { Escalonada, Abanico, Muros }

// Geometry only. The existing Bullet/ProyectilRobotDiddy implement movement and damage.
public static class PatronFichasDiddy
{
    public static int[] OrdenEscalonado(int secuencia)
    {
        switch(secuencia%3)
        {
            case 1:return new[]{2,1,0};
            case 2:return new[]{0,2,1};
            default:return new[]{0,1,2};
        }
    }
    public static float[] AngulosAbanico(float centro,float semiapertura,float variacion,int salva)
    {
        centro=Math.Max(-20f,Math.Min(20f,centro));
        semiapertura=Math.Max(35f,Math.Min(50f,semiapertura));
        variacion=Math.Max(0,Math.Min(5f,variacion));
        var angulos=new float[5];
        for(int i=0;i<5;i++)angulos[i]=centro-semiapertura+i*semiapertura*.5f+(salva-1)*variacion;
        return angulos;
    }
    public static float[] FilasMuro(float alto,float paso,float centroHueco,float altoHueco,float radioFicha)
    {
        alto=Math.Max(8f,alto);paso=Math.Max(.5f,Math.Min(.8f,paso));
        altoHueco=Math.Max(2.8f,altoHueco);var filas=new List<float>();
        for(float y=Math.Max(paso*.5f,radioFicha+.03f);y<alto;y+=paso)
            if(Math.Abs(y-centroHueco)>altoHueco*.5f+radioFicha)filas.Add(y);
        return filas.ToArray();
    }
    public static float IntervaloMuros(float solicitado,float salto,float gravedad,float velocidadHorizontal,float distanciaEntreApoyos,float rapidezMuro)
    {
        // Allow a full jump cycle, horizontal repositioning, earlier arrival when
        // approaching the robot and a small reaction margin between opening heights.
        float saltoCompleto=2*salto/Math.Max(1,gravedad);
        float reposicion=Math.Abs(distanciaEntreApoyos)/Math.Max(1,velocidadHorizontal);
        return Math.Max(solicitado,Math.Max(saltoCompleto,reposicion)+Math.Abs(distanciaEntreApoyos)/Math.Max(1,rapidezMuro)+.25f);
    }
}
