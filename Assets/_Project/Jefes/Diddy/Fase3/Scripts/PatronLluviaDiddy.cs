using System;

public enum VarianteLluviaDiddy { IzquierdaADerecha, DerechaAIzquierda, Zonas }

// Pure geometry shared by the existing attack and its tests; no projectile/controller.
public sealed class PatronLluviaDiddy
{
    public VarianteLluviaDiddy Variante { get; private set; }
    public float SeguroMin { get; private set; }
    public float SeguroMax { get; private set; }
    public float[] Impactos { get; private set; }
    public static PatronLluviaDiddy Crear(VarianteLluviaDiddy variante,float izquierda,float derecha,float cobertura,int cantidad,int zona)
    {
        if(derecha-izquierda<4f)throw new ArgumentException("Arena demasiado estrecha para la lluvia.");
        cantidad=Math.Max(6,Math.Min(9,cantidad));cobertura=Math.Max(.75f,Math.Min(.8f,cobertura));
        float ancho=derecha-izquierda,seguro=ancho*(1-cobertura),bombardeado=ancho-seguro;
        float fraccion=variante==VarianteLluviaDiddy.IzquierdaADerecha?1:variante==VarianteLluviaDiddy.DerechaAIzquierda?0:
            zona%3==0?.5f:zona%3==1?0:1;
        var plan=new PatronLluviaDiddy { Variante=variante,SeguroMin=izquierda+bombardeado*fraccion };
        plan.SeguroMax=plan.SeguroMin+seguro;plan.Impactos=new float[cantidad];
        float tramoIzquierdo=plan.SeguroMin-izquierda;
        float tramoDerecho=Math.Max(0,derecha-plan.SeguroMax);
        int cantidadIzquierda=(int)Math.Round(cantidad*tramoIzquierdo/bombardeado);
        if(tramoIzquierdo<.001f)cantidadIzquierda=0;
        else if(tramoDerecho<.001f)cantidadIzquierda=cantidad;
        else cantidadIzquierda=Math.Max(1,Math.Min(cantidad-1,cantidadIzquierda));
        int cantidadDerecha=cantidad-cantidadIzquierda;
        for(int i=0;i<cantidad;i++)
        {
            plan.Impactos[i]=i<cantidadIzquierda?izquierda+(i+.5f)*tramoIzquierdo/cantidadIzquierda:
                plan.SeguroMax+(i-cantidadIzquierda+.5f)*tramoDerecho/cantidadDerecha;
        }
        if(variante==VarianteLluviaDiddy.DerechaAIzquierda)Array.Reverse(plan.Impactos);
        return plan;
    }
    public float AdvertenciaNecesaria(float jugadorX,float rapidez,float vueloHastaJugador,float baseAviso,float margenSeguro)
    {
        float margen=Math.Min(margenSeguro,(SeguroMax-SeguroMin)*.45f);
        float destino=Math.Max(SeguroMin+margen,Math.Min(SeguroMax-margen,jugadorX));
        return Math.Max(baseAviso,Math.Abs(destino-jugadorX)/Math.Max(1f,rapidez)+.15f-Math.Max(0,vueloHastaJugador));
    }
}
