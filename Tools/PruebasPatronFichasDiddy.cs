using System;

internal static class PruebasPatronFichasDiddy
{
    private static int comprobaciones;
    private static void Exigir(bool condicion,string mensaje)
    {
        if(!condicion)throw new Exception(mensaje);comprobaciones++;
    }
    public static void Main()
    {
        int[][] esperados={new[]{0,1,2},new[]{2,1,0},new[]{0,2,1}};
        for(int secuencia=0;secuencia<30;secuencia++)
        {
            var orden=PatronFichasDiddy.OrdenEscalonado(secuencia);
            Exigir(orden.Length==3,"Tres alturas");
            for(int i=0;i<3;i++)Exigir(orden[i]==esperados[secuencia%3][i],"Secuencia escalonada exacta");
        }
        float gravedad=9.81f*3,salto=10f,aire=9f,alturaMateo=2f,radioFicha=.65f*.35f;
        float saltoSimple=salto*salto/(2*gravedad),saltoDoble=saltoSimple+aire*aire/(2*gravedad);
        Exigir(saltoSimple>.7f+radioFicha,"Salto basico permite superar ficha baja");
        Exigir(saltoSimple+alturaMateo<4f-radioFicha,"Media deja margen al salto basico sobre la baja");
        Exigir(4f>2.2f&&4f<2.2f+alturaMateo,"Media alcanza al jugador inmovil en plataforma baja");
        Exigir(6.35f>4.6f&&6.35f<4.6f+alturaMateo,"Alta alcanza al jugador inmovil en plataforma alta");
        for(float centro=-30;centro<=30;centro+=2)for(int salva=0;salva<3;salva++)
        foreach(float apertura in new[]{35f,42f,50f})foreach(float variacion in new[]{0f,4f,5f})
        {
            var angulos=PatronFichasDiddy.AngulosAbanico(centro,apertura,variacion,salva);
            Exigir(angulos.Length==5,"Cinco fichas simultaneas");
            foreach(float a in angulos)Exigir(a>-90&&a<90,"Todas las direcciones avanzan hacia la arena");
            for(int i=1;i<5;i++)Exigir(angulos[i]>angulos[i-1],"Angulos ordenados y separados");
            if(apertura==50f)
                for(int i=1;i<5;i++)
                {
                    double hueco=6*(Math.Tan(angulos[i]*Math.PI/180)-Math.Tan(angulos[i-1]*Math.PI/180))-2*radioFicha;
                    Exigir(hueco>alturaMateo,"Abanico: hueco completo a seis unidades de la mano");
                }
        }
        float[] centros={1.15f,3.5f,5.8f},apoyos={0,2.2f,4.6f};int cuenta=0;
        foreach(float hueco in new[]{2.8f,3f,3.2f})foreach(float paso in new[]{.5f,.7f,.8f})foreach(float radio in new[]{.55f*.35f,radioFicha,.8f*.35f})
        for(int muro=0;muro<3;muro++)
        {
            float bajo=centros[muro]-hueco*.5f,alto=centros[muro]+hueco*.5f;
            Exigir(apoyos[muro]>=bajo&&apoyos[muro]+alturaMateo<=alto,"Abertura contiene al jugador de pie en apoyo previsto");
            var filas=PatronFichasDiddy.FilasMuro(9.8f,paso,centros[muro],hueco,radio);
            Exigir(filas.Length>0,"Muro tiene fichas");
            foreach(float y in filas)
            {
                Exigir(y-radio>alto||y+radio<bajo,"Ninguna hitbox invade la abertura");
                Exigir(y-radio>0,"Fichas no nacen dentro del suelo");
            }
            if(hueco==3f&&paso==.7f&&radio==radioFicha)cuenta+=filas.Length;
        }
        Exigir(cuenta==29,"Tres muros completos: 29 fichas");
        Exigir(2.2f<saltoDoble&&2.4f<saltoDoble,"Desniveles de plataformas alcanzables");
        Exigir(2.2f+saltoDoble+alturaMateo<7.3f,"Doble salto desde apoyo inferior cabe en hueco superior");
        foreach(float velocidad in new[]{12f,15f,18f})foreach(float solicitado in new[]{1f,1.25f,1.5f})
        {
            float intervalo=PatronFichasDiddy.IntervaloMuros(solicitado,salto,gravedad,8f,4f,velocidad);
            Exigir(intervalo>=solicitado,"Se respeta intervalo solicitado");
            Exigir(intervalo-4/velocidad>=2*salto/gravedad+.249f,"Margen para cambiar apoyo al acercarse al siguiente muro");
        }
        Console.WriteLine("PATRONES_FICHAS_OK: "+comprobaciones+" comprobaciones. Geometria, no fisica ni balance en Play Mode.");
    }
}
