using System;

public enum VarianteRayoDiddy { Inferior, Superior, Vertical }

// Immutable, sampled once during preparation. Only the existing boss applies damage.
public sealed class PlanRayoPortalesDiddy
{
    public readonly float InicioX, InicioY, FinX, FinY, Grosor;
    public float Largo => Math.Abs(FinX-InicioX)+Math.Abs(FinY-InicioY);
    public float Angulo => FinY<InicioY?-90f:0f;
    private PlanRayoPortalesDiddy(float x,float y,float finX,float finY,float grosor)
    { InicioX=x;InicioY=y;FinX=finX;FinY=finY;Grosor=grosor; }

    public static PlanRayoPortalesDiddy Crear(VarianteRayoDiddy variante,float minX,float maxX,
        float suelo,float techo,float alturaBaja,float alturaPlataforma,float altoJugador,float objetivoX,float grosor)
    {
        if(maxX-minX<5f||techo-suelo<4f)throw new ArgumentException("Arena insuficiente para un rayo con refugios.");
        grosor=Math.Max(.3f,Math.Min(1.1f,grosor));
        if(variante==VarianteRayoDiddy.Vertical)
        {
            // Leave at least a whole player width plus reaction room on either side.
            float margen=Math.Max(2f,grosor*.5f+1.2f);
            float x=Math.Max(minX+margen,Math.Min(maxX-margen,objetivoX));
            return new PlanRayoPortalesDiddy(x,techo,x,suelo,grosor);
        }
        float y=variante==VarianteRayoDiddy.Inferior?suelo+alturaBaja:alturaPlataforma+altoJugador*.5f;
        return new PlanRayoPortalesDiddy(minX,y,maxX,y,grosor);
    }

    public static float AdvertenciaInferior(float solicitada,float carga,float apertura,float xJugador,
        float minPlataforma,float maxPlataforma,float velocidad)
    {
        // Travel to the lower platform, then take off/double-jump. The earlier
        // core glow and portal opening also provide reaction time.
        float distancia=Math.Max(0,Math.Max(minPlataforma-xJugador,xJugador-maxPlataforma))+.7f;
        return Math.Max(solicitada,distancia/Math.Max(1,velocidad)+1f-carga-apertura);
    }
}
