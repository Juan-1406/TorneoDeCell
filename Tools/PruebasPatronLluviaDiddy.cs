using System;

// Runs the exact production planning code without starting Unity or mocking physics.
internal static class PruebasPatronLluviaDiddy
{
    private static int comprobaciones;
    private static void Exigir(bool condicion,string descripcion)
    {
        if(!condicion)throw new Exception(descripcion);comprobaciones++;
    }
    private static float Distancia(float x,float min,float max)=>Math.Max(min,Math.Min(max,x))-x;
    public static void Main()
    {
        for(int variante=0;variante<3;variante++)for(int zona=0;zona<3;zona++)
        for(int cantidad=6;cantidad<=9;cantidad++)foreach(float cobertura in new[]{.75f,.78f,.8f})
        {
            var p=PatronLluviaDiddy.Crear((VarianteLluviaDiddy)variante,-3.5f,12.85f,cobertura,cantidad,zona);
            Exigir(p.Impactos.Length==cantidad,"Cantidad de misiles");
            Exigir(Math.Abs((p.SeguroMax-p.SeguroMin)/16.35f-(1-cobertura))<.00001f,"Cobertura y refugio");
            foreach(float x in p.Impactos)
            {
                Exigir(x>=-3.5f&&x<=12.85f,"Impacto dentro de arena");
                Exigir(x<p.SeguroMin||x>p.SeguroMax,"Refugio sin columnas de impacto");
                // The green corridor includes a .7-unit inset on either side.
                float distancia=Math.Abs(Distancia(x,p.SeguroMin+.7f,p.SeguroMax-.7f));
                Exigir(distancia>1.25f,"Refugio verde fuera de explosion .85 + medio cuerpo .4");
            }
            for(int i=1;i<cantidad;i++)Exigir(variante==1?p.Impactos[i]<p.Impactos[i-1]:p.Impactos[i]>p.Impactos[i-1],"Orden del barrido");
            for(float x=-3.5f;x<12.86f;x+=.1f)foreach(float vuelo in new[]{.05f,.3f,.6f})
            {
                float aviso=p.AdvertenciaNecesaria(x,6f,vuelo,.8f,.7f);
                Exigir(aviso>=.8f,"Aviso minimo");
                float distancia=Math.Abs(Distancia(x,p.SeguroMin+.7f,p.SeguroMax-.7f));
                Exigir(distancia<=6f*(aviso+vuelo-.15f)+.0001f,"Refugio alcanzable caminando antes del primer riesgo");
            }
        }
        var c0=PatronLluviaDiddy.Crear(VarianteLluviaDiddy.Zonas,-3.5f,12.85f,.78f,8,0);
        var c1=PatronLluviaDiddy.Crear(VarianteLluviaDiddy.Zonas,-3.5f,12.85f,.78f,8,1);
        var c2=PatronLluviaDiddy.Crear(VarianteLluviaDiddy.Zonas,-3.5f,12.85f,.78f,8,2);
        Exigir(c0.SeguroMin!=c1.SeguroMin&&c1.SeguroMin!=c2.SeguroMin&&c0.SeguroMin!=c2.SeguroMin,"C cambia refugio entre centro e izquierda/derecha");
        for(int v=0;v<2;v++)foreach(float plataforma in new[]{.8f,4.8f})
        {
            var p=PatronLluviaDiddy.Crear((VarianteLluviaDiddy)v,-3.5f,12.85f,.78f,8,0);float cerca=100;
            foreach(float x in p.Impactos)cerca=Math.Min(cerca,Math.Abs(plataforma-x));
            Exigir(cerca<.4f+1.15f*.7f*.5f,"Las plataformas no son refugio permanente por hueco entre misiles");
        }
        Console.WriteLine("PATRONES_LLUVIA_OK: "+comprobaciones+" comprobaciones. Sin ejecutar fisica ni Play Mode.");
    }
}
