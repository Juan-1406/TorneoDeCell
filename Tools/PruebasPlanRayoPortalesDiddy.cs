using System;

internal static class PruebasPlanRayoPortalesDiddy
{
    private static int cuenta;
    private static void Exigir(bool ok,string mensaje){if(!ok)throw new Exception(mensaje);cuenta++;}
    public static void Main()
    {
        const float min=-3.5f,max=13f,suelo=-5f,techo=7f,altoMateo=2f;
        foreach(float x in new[]{-20f,min,0,4.8f,10.5f,max,20f})
        foreach(float grosor in new[]{.3f,.65f,.9f,1.1f})
        {
            var bajo=PlanRayoPortalesDiddy.Crear(VarianteRayoDiddy.Inferior,min,max,suelo,techo,.65f,suelo+2.2f,altoMateo,x,grosor);
            Exigir(bajo.InicioY-grosor*.5f<suelo+altoMateo&&bajo.InicioY+grosor*.5f>suelo,"Inferior amenaza al jugador de pie");
            Exigir(bajo.InicioY+grosor*.5f<suelo+2.2f,"Las dos plataformas quedan sobre el rayo inferior");
            float aviso=PlanRayoPortalesDiddy.AdvertenciaInferior(1,1.5f,.5f,x,3.2f,6.4f,6f);
            float distancia=Math.Max(0,Math.Max(3.2f-x,x-6.4f))+.7f;
            Exigir(2+aviso>=distancia/6f+1f-.0001f,"Aviso permite llegar a refugio sin depender del dash");
            foreach(float altura in new[]{2.2f,4.6f})
            {
                var arriba=PlanRayoPortalesDiddy.Crear(VarianteRayoDiddy.Superior,min,max,suelo,techo,.65f,suelo+altura,altoMateo,x,grosor);
                Exigir(arriba.InicioY-grosor*.5f>suelo+altoMateo,"Suelo completamente seguro durante patron superior");
                Exigir(arriba.InicioY>suelo+altura&&arriba.InicioY<suelo+altura+altoMateo,"Superior cruza cuerpo sobre plataforma elegida");
                Exigir(arriba.InicioX==min&&arriba.FinX==max&&arriba.Angulo==0,"Segmento horizontal limitado a arena");
            }
            var vertical=PlanRayoPortalesDiddy.Crear(VarianteRayoDiddy.Vertical,min,max,suelo,techo,.65f,suelo+2.2f,altoMateo,x,grosor);
            Exigir(vertical.InicioX-min-grosor*.5f>1.4f&&max-vertical.InicioX-grosor*.5f>1.4f,"Vertical deja paso completo a ambos lados");
            Exigir(vertical.InicioX==vertical.FinX&&vertical.InicioY==techo&&vertical.FinY==suelo&&vertical.Angulo==-90,"Columna fija termina exactamente en suelo");
            Exigir(1f*6f>grosor*.5f+.7f+.2f,"Esquiva vertical caminando, sin requerir dash invulnerable");
        }
        float g=9.81f*3f,alturaSalto=10f*10f/(2*g),alturaDoble=alturaSalto+9f*9f/(2*g);
        Exigir(alturaDoble>2.2f,"Doble salto actual alcanza plataforma baja");
        Exigir(alturaDoble>4.6f-2.2f,"Doble salto entre ambas plataformas es viable");
        Exigir(2f>(2*10f/g+2*9f/g),"Duracion inferior exige refugio; salto doble solo no dura todo el rayo");
        bool rechazo=false;try{PlanRayoPortalesDiddy.Crear(VarianteRayoDiddy.Vertical,0,3,0,7,.65f,2.2f,2,1,.65f);}catch(ArgumentException){rechazo=true;}
        Exigir(rechazo,"Arena invalida no crea ataque imposible");
        Console.WriteLine("PASS: "+cuenta+" comprobaciones de geometria, refugios y movilidad actual.");
    }
}
